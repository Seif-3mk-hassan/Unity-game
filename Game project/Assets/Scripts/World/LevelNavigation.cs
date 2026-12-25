using System.Collections.Generic;
using LastLight.Core;
using UnityEngine;
using UnityEngine.AI;

public class LevelNavigation : MonoBehaviour
{
    public NavMeshData bakedData;
    [SerializeField] private bool rebuildAtRuntime = true;
    [SerializeField] private Vector3 boundsCenter = new Vector3(0f, 1f, 0f);
    [SerializeField] private Vector3 boundsSize = new Vector3(54f, 6f, 54f);

    private NavMeshDataInstance instance;
    private NavMeshData runtimeData;

    private void OnEnable()
    {
        if (rebuildAtRuntime)
        {
            int mask = LayerMask.GetMask(GameLayers.DefaultLayer, GameLayers.WallLayer);
            List<NavMeshBuildSource> sources = new List<NavMeshBuildSource>();
            Bounds bounds = new Bounds(boundsCenter, boundsSize);
            NavMeshBuilder.CollectSources(
                bounds,
                mask,
                NavMeshCollectGeometry.PhysicsColliders,
                0,
                new List<NavMeshBuildMarkup>(),
                sources);

            NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
            runtimeData = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
            if (runtimeData != null)
            {
                instance = NavMesh.AddNavMeshData(runtimeData);
                return;
            }
        }

        if (bakedData != null)
        {
            instance = NavMesh.AddNavMeshData(bakedData);
        }
    }

    private void OnDisable()
    {
        if (instance.valid)
        {
            instance.Remove();
        }
    }
}
