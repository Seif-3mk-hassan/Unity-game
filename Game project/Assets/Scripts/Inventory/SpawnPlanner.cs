using LastLight.Core;
using System;
using System.Collections.Generic;

public static class SpawnPlanner
{
    public class Point
    {
        public string roomId;
        public bool nearStart;
        public bool culpritRoom;
        public float x;
        public float z;
        public bool hasPosition;
    }

    public class Placement
    {
        public int pointIndex;
        public ItemType type;
        public Placement(int index, ItemType itemType) { pointIndex = index; type = itemType; }
    }

    public static List<int> BuildRingOrder(Point[] points)
    {
        List<int> ring = new List<int>(points.Length);
        for (int i = 0; i < points.Length; i++)
        {
            ring.Add(i);
        }

        bool allHavePos = points.Length > 0;
        for (int i = 0; i < points.Length; i++)
        {
            if (points[i] == null || !points[i].hasPosition)
            {
                allHavePos = false;
                break;
            }
        }

        if (allHavePos)
        {
            ring.Sort((a, b) =>
            {
                double angA = Math.Atan2(points[a].x, points[a].z);
                double angB = Math.Atan2(points[b].x, points[b].z);
                int cmp = angA.CompareTo(angB);
                if (cmp != 0) return cmp;
                double dA = points[a].x * points[a].x + points[a].z * points[a].z;
                double dB = points[b].x * points[b].x + points[b].z * points[b].z;
                return dA.CompareTo(dB);
            });
        }

        return ring;
    }

    public static bool TryPlan(Point[] points, int keys, int decoys, int seed,
        out List<Placement> plan, out string error)
    {
        plan = new List<Placement>();
        error = "";
        if (points == null || keys < 1 || decoys < 0 || points.Length < 6 + keys + decoys)
        {
            error = "Not enough item markers for all batteries and clues.";
            return false;
        }
        foreach (Point point in points)
        {
            if (point == null || string.IsNullOrWhiteSpace(point.roomId))
            {
                error = "Every marker needs a roomId.";
                return false;
            }
        }

        List<int> ringOrder = BuildRingOrder(points);
        int n = ringOrder.Count;
        int[] safeSuffix = new int[n + 1];
        bool[] nearSuffix = new bool[n + 1];
        for (int i = n - 1; i >= 0; i--)
        {
            Point p = points[ringOrder[i]];
            safeSuffix[i] = safeSuffix[i + 1] + (p.culpritRoom ? 0 : 1);
            nearSuffix[i] = nearSuffix[i + 1] || p.nearStart;
        }

        Random random = new Random(seed);
        Dictionary<string, int> batteriesPerRoom = new Dictionary<string, int>();
        List<Placement> chosen = new List<Placement>(6 + keys + decoys);

        if (PlaceAlternating(points, ringOrder, safeSuffix, nearSuffix, random,
            batteriesPerRoom, chosen, 0, 6, keys, decoys, false, null, null))
        {
            plan.AddRange(chosen);
            return true;
        }

        plan.Clear();
        error = "Could not place items with no consecutive same-type neighbors under current marker constraints.";
        return false;
    }

    private static bool PlaceAlternating(
        Point[] points,
        List<int> ringOrder,
        int[] safeSuffix,
        bool[] nearSuffix,
        Random random,
        Dictionary<string, int> batteriesPerRoom,
        List<Placement> chosen,
        int idx,
        int remB,
        int remK,
        int remD,
        bool hasNearBattery,
        ItemType? lastType,
        ItemType? firstType)
    {
        int remItems = remB + remK + remD;
        if (remItems == 0)
        {
            return hasNearBattery && (chosen.Count <= 1 || lastType != firstType);
        }

        int remSlots = ringOrder.Count - idx;
        if (remSlots < remItems) return false;
        if (safeSuffix[idx] < remK) return false;
        if (!hasNearBattery && !nearSuffix[idx]) return false;

        if (remB > remK + remD + (lastType == ItemType.Battery ? 0 : 1)) return false;
        if (remK > remB + remD + (lastType == ItemType.KeyClue ? 0 : 1)) return false;
        if (remD > remB + remK + (lastType == ItemType.DecoyClue ? 0 : 1)) return false;

        int pointIndex = ringOrder[idx];
        Point point = points[pointIndex];

        List<ItemType?> options = new List<ItemType?>(4);
        batteriesPerRoom.TryGetValue(point.roomId, out int roomBatteries);

        if (remB > 0 && roomBatteries < 2 && lastType != ItemType.Battery &&
            !(remItems == 1 && firstType == ItemType.Battery))
        {
            options.Add(ItemType.Battery);
        }

        if (remK > 0 && !point.culpritRoom && lastType != ItemType.KeyClue &&
            !(remItems == 1 && firstType == ItemType.KeyClue))
        {
            options.Add(ItemType.KeyClue);
        }

        if (remD > 0 && lastType != ItemType.DecoyClue &&
            !(remItems == 1 && firstType == ItemType.DecoyClue))
        {
            options.Add(ItemType.DecoyClue);
        }

        for (int i = options.Count - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            ItemType? tmp = options[i];
            options[i] = options[j];
            options[j] = tmp;
        }

        if (remSlots > remItems)
        {
            int emptyInsertPos = random.Next(options.Count + 1);
            options.Insert(emptyInsertPos, null);
        }

        for (int i = 0; i < options.Count; i++)
        {
            ItemType? choice = options[i];
            if (!choice.HasValue)
            {
                if (PlaceAlternating(points, ringOrder, safeSuffix, nearSuffix, random,
                    batteriesPerRoom, chosen, idx + 1, remB, remK, remD, hasNearBattery, lastType, firstType))
                {
                    return true;
                }
                continue;
            }

            ItemType type = choice.Value;
            ItemType nextFirst = firstType ?? type;
            if (type == ItemType.Battery)
            {
                batteriesPerRoom[point.roomId] = roomBatteries + 1;
            }

            chosen.Add(new Placement(pointIndex, type));
            bool solved = PlaceAlternating(
                points,
                ringOrder,
                safeSuffix,
                nearSuffix,
                random,
                batteriesPerRoom,
                chosen,
                idx + 1,
                remB - (type == ItemType.Battery ? 1 : 0),
                remK - (type == ItemType.KeyClue ? 1 : 0),
                remD - (type == ItemType.DecoyClue ? 1 : 0),
                hasNearBattery || (type == ItemType.Battery && point.nearStart),
                type,
                nextFirst);

            if (solved)
            {
                return true;
            }

            chosen.RemoveAt(chosen.Count - 1);
            if (type == ItemType.Battery)
            {
                batteriesPerRoom[point.roomId] = roomBatteries;
            }
        }

        return false;
    }
}
