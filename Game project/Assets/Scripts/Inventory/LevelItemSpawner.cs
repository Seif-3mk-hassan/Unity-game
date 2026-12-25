using LastLight.Core;
using System;
using System.Collections.Generic;
using UnityEngine;

public class LevelItemSpawner : MonoBehaviour
{
    public ItemSpawnPoint[] points;
    public WorldItem batteryPrefab;
    public WorldItem keyCluePrefab;
    public WorldItem decoyCluePrefab;
    [Range(3, 5)] public int keyCount = 3;
    [Range(3, 5)] public int decoyCount = 3;
    public bool useFixedSeed;
    public int seed = 1;
    public CaseDefinition caseFile;

    [Header("Dynamic Random Respawn")]
    [SerializeField] private bool respawnCollectedBatteries = true;
    [SerializeField] private bool respawnCollectedDecoys = true;
    [SerializeField] private float batteryRespawnDelay = 18f;
    [SerializeField] private float decoyRespawnDelay = 28f;
    [SerializeField] private int targetActiveBatteries = 6;

    private readonly List<WorldItem> spawned = new List<WorldItem>();
    private WorldItem[] pointItems;
    private ItemType[] pointItemTypes;
    private bool[] pointHasActiveSpawn;
    private SpawnPlanner.Point[] cachedPointData;
    private List<int> ringOrder;
    private readonly Queue<float> pendingBatteryRespawns = new Queue<float>();
    private readonly Queue<float> pendingDecoyRespawns = new Queue<float>();
    private int decoyRespawnSerial = 100;
    private int batteryRespawnSerial = 100;
    private int lastCollectedPointIndex = -1;
    private float nextPollTime;

    private void Start()
    {
        SpawnItems();
    }

    private void OnEnable()
    {
        GameEvents.OnBlackoutStarted += HandleBlackoutRespawnBoost;
    }

    private void OnDisable()
    {
        GameEvents.OnBlackoutStarted -= HandleBlackoutRespawnBoost;
    }

    private void Update()
    {
        if (!GameplayGate.IsGameplayActive || pointItems == null || Time.time < nextPollTime)
        {
            return;
        }

        nextPollTime = Time.time + 1.0f;
        PollAndProcessRespawns();
    }

    public bool SpawnItems()
    {
        if (batteryPrefab == null || keyCluePrefab == null || decoyCluePrefab == null || points == null)
        {
            Debug.LogError("Spawner: assign all three prefabs and the item markers.", this);
            return false;
        }

        SpawnPlanner.Point[] data = new SpawnPlanner.Point[points.Length];
        HashSet<ItemSpawnPoint> uniquePoints = new HashSet<ItemSpawnPoint>();
        if (caseFile != null && !caseFile.HasEnoughClues(keyCount, decoyCount))
        {
            Debug.LogError("Spawner: the case file needs enough complete, unique clue entries.", this);
            return false;
        }

        for (int i = 0; i < points.Length; i++)
        {
            if (points[i] == null) { Debug.LogError("Spawner: missing marker.", this); return false; }
            if (!uniquePoints.Add(points[i])) { Debug.LogError("Spawner: a marker is listed twice.", this); return false; }
            Vector3 p = points[i].transform.position;
            data[i] = new SpawnPlanner.Point
            {
                roomId = points[i].roomId,
                nearStart = points[i].isWithin25mOfStart,
                culpritRoom = points[i].isInCulpritSpawnRoom,
                x = p.x,
                z = p.z,
                hasPosition = true
            };
        }

        int chosenSeed = useFixedSeed ? seed : Guid.NewGuid().GetHashCode();
        if (!SpawnPlanner.TryPlan(data, keyCount, decoyCount, chosenSeed, out var plan, out string error))
        {
            Debug.LogError("Spawner: " + error, this);
            return false;
        }

        foreach (WorldItem item in spawned)
        {
            if (item != null)
            {
                item.gameObject.SetActive(false);
                Destroy(item.gameObject);
            }
        }

        spawned.Clear();
        pendingBatteryRespawns.Clear();
        pendingDecoyRespawns.Clear();

        cachedPointData = data;
        ringOrder = SpawnPlanner.BuildRingOrder(data);
        pointItems = new WorldItem[points.Length];
        pointItemTypes = new ItemType[points.Length];
        pointHasActiveSpawn = new bool[points.Length];
        lastCollectedPointIndex = -1;

        int keyNumber = 0;
        int decoyNumber = 0;
        foreach (SpawnPlanner.Placement placement in plan)
        {
            int number = placement.type == ItemType.KeyClue ? ++keyNumber :
                placement.type == ItemType.DecoyClue ? ++decoyNumber : placement.pointIndex + 1;
            WorldItem item = SpawnSingleAtPoint(placement.pointIndex, placement.type, number);
            spawned.Add(item);
        }

        Debug.Log("Placed " + plan.Count + " items (alternating types). Random seed: " + chosenSeed, this);
        return true;
    }

    private WorldItem SpawnSingleAtPoint(int pointIndex, ItemType type, int serialNumber)
    {
        WorldItem prefab = type == ItemType.Battery ? batteryPrefab :
            type == ItemType.KeyClue ? keyCluePrefab : decoyCluePrefab;

        WorldItem item = Instantiate(prefab, points[pointIndex].transform.position, Quaternion.identity, transform);

        string title = type == ItemType.Battery ? "Battery" : "Evidence " + serialNumber;
        string detail = type == ItemType.Battery ? "Restores room lights during a blackout." :
            type == ItemType.KeyClue ? "Useful evidence. Replace this sample with the team's case detail." :
            "Unrelated evidence. This does not help the case.";
        string id = gameObject.scene.name + "-" + type + "-" + serialNumber;

        if (caseFile != null && type != ItemType.Battery)
        {
            if (type == ItemType.KeyClue && serialNumber - 1 < caseFile.keyClues.Length)
            {
                ClueDefinition clue = caseFile.keyClues[serialNumber - 1];
                id = clue.id; title = clue.title; detail = clue.detail;
            }
            else if (type == ItemType.DecoyClue && caseFile.decoyClues != null && caseFile.decoyClues.Length > 0)
            {
                ClueDefinition clue = caseFile.decoyClues[(serialNumber - 1) % caseFile.decoyClues.Length];
                id = clue.id + "-r" + serialNumber; title = clue.title; detail = clue.detail;
            }
        }

        item.SetData(new ItemData(type, id, title, detail));
        pointItems[pointIndex] = item;
        pointItemTypes[pointIndex] = type;
        pointHasActiveSpawn[pointIndex] = true;
        return item;
    }

    private void PollAndProcessRespawns()
    {
        int activeBatteries = 0;
        int activeDecoys = 0;

        for (int i = 0; i < pointItems.Length; i++)
        {
            if (!pointHasActiveSpawn[i])
            {
                continue;
            }

            WorldItem item = pointItems[i];
            if (item == null || item.IsCollected)
            {
                ItemType missingType = pointItemTypes[i];
                pointHasActiveSpawn[i] = false;
                pointItems[i] = null;
                lastCollectedPointIndex = i;

                if (missingType == ItemType.Battery && respawnCollectedBatteries)
                {
                    pendingBatteryRespawns.Enqueue(Time.time + batteryRespawnDelay);
                }
                else if (missingType == ItemType.DecoyClue && respawnCollectedDecoys)
                {
                    pendingDecoyRespawns.Enqueue(Time.time + decoyRespawnDelay);
                }
                continue;
            }

            if (pointItemTypes[i] == ItemType.Battery) activeBatteries++;
            else if (pointItemTypes[i] == ItemType.DecoyClue) activeDecoys++;
        }

        while (pendingBatteryRespawns.Count > 0 && Time.time >= pendingBatteryRespawns.Peek())
        {
            pendingBatteryRespawns.Dequeue();
            if (activeBatteries < targetActiveBatteries && TryRespawnItemRandomly(ItemType.Battery, ++batteryRespawnSerial))
            {
                activeBatteries++;
            }
        }

        while (pendingDecoyRespawns.Count > 0 && Time.time >= pendingDecoyRespawns.Peek())
        {
            pendingDecoyRespawns.Dequeue();
            if (activeDecoys < decoyCount && TryRespawnItemRandomly(ItemType.DecoyClue, ++decoyRespawnSerial))
            {
                activeDecoys++;
            }
        }
    }

    private void HandleBlackoutRespawnBoost()
    {
        if (pointItems == null || pointHasActiveSpawn == null || !respawnCollectedBatteries)
        {
            return;
        }

        int activeBatteries = 0;
        for (int i = 0; i < pointItems.Length; i++)
        {
            if (pointHasActiveSpawn[i] && pointItems[i] != null && !pointItems[i].IsCollected && pointItemTypes[i] == ItemType.Battery)
            {
                activeBatteries++;
            }
        }

        if (activeBatteries < Mathf.Max(3, targetActiveBatteries - 2))
        {
            TryRespawnItemRandomly(ItemType.Battery, ++batteryRespawnSerial);
        }
    }

    private bool TryRespawnItemRandomly(ItemType type, int serialNumber)
    {
        if (ringOrder == null || cachedPointData == null || pointHasActiveSpawn == null)
        {
            return false;
        }

        List<int> validCandidates = new List<int>();
        for (int r = 0; r < ringOrder.Count; r++)
        {
            int pIdx = ringOrder[r];
            if (pointHasActiveSpawn[pIdx] && pointItems[pIdx] != null && !pointItems[pIdx].IsCollected)
            {
                continue;
            }

            if (type == ItemType.KeyClue && cachedPointData[pIdx].culpritRoom)
            {
                continue;
            }

            if (type == ItemType.Battery && CountActiveBatteriesInRoom(cachedPointData[pIdx].roomId) >= 2)
            {
                continue;
            }

            if (!HasSameTypeNeighborInRing(r, type))
            {
                validCandidates.Add(pIdx);
            }
        }

        if (validCandidates.Count == 0)
        {
            return false;
        }

        if (validCandidates.Count > 1 && lastCollectedPointIndex >= 0)
        {
            validCandidates.Remove(lastCollectedPointIndex);
        }

        int chosenIdx = validCandidates[UnityEngine.Random.Range(0, validCandidates.Count)];
        WorldItem spawnedItem = SpawnSingleAtPoint(chosenIdx, type, serialNumber);
        spawned.Add(spawnedItem);
        return true;
    }

    private int CountActiveBatteriesInRoom(string roomId)
    {
        int count = 0;
        for (int i = 0; i < points.Length; i++)
        {
            if (pointHasActiveSpawn[i] && pointItems[i] != null && !pointItems[i].IsCollected &&
                pointItemTypes[i] == ItemType.Battery && cachedPointData[i].roomId == roomId)
            {
                count++;
            }
        }
        return count;
    }

    private bool HasSameTypeNeighborInRing(int ringPos, ItemType candidateType)
    {
        int n = ringOrder.Count;

        for (int step = 1; step < n; step++)
        {
            int idx = ringOrder[(ringPos - step + n) % n];
            if (pointHasActiveSpawn[idx] && pointItems[idx] != null && !pointItems[idx].IsCollected)
            {
                if (pointItemTypes[idx] == candidateType)
                {
                    return true;
                }
                break;
            }
        }

        for (int step = 1; step < n; step++)
        {
            int idx = ringOrder[(ringPos + step) % n];
            if (pointHasActiveSpawn[idx] && pointItems[idx] != null && !pointItems[idx].IsCollected)
            {
                if (pointItemTypes[idx] == candidateType)
                {
                    return true;
                }
                break;
            }
        }

        return false;
    }
}
