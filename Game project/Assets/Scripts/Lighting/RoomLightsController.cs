using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastLight.Lighting
{

    public class RoomLightsController : MonoBehaviour
    {
        [Header("Room lights")]
        [Tooltip("Leave empty to auto-find a scene object with the name below.")]
        [SerializeField] private Transform roomLightsRoot;
        [SerializeField] private string roomLightsName = "RoomLights";

        [Header("Dark environment")]
        [SerializeField] private bool applyDarkEnvironment = true;
        [SerializeField] private Color ambientColor = new Color(0.02f, 0.02f, 0.03f);

        private readonly List<Light> lights = new List<Light>();
        private readonly List<bool> startedEnabled = new List<bool>();

        public bool AreLightsOn { get; private set; } = true;

        private void Awake()
        {
            CacheLights();

            if (applyDarkEnvironment)
            {
                ApplyDarkEnvironment();
            }
        }

        public void CacheLights()
        {
            lights.Clear();
            startedEnabled.Clear();

            if (roomLightsRoot == null)
            {
                GameObject found = GameObject.Find(roomLightsName);
                if (found != null)
                {
                    roomLightsRoot = found.transform;
                }
            }

            if (roomLightsRoot == null)
            {
                Debug.LogWarning($"[RoomLightsController] No object named '{roomLightsName}' found in the scene. Blackout will not turn any lights off.");
                return;
            }

            roomLightsRoot.GetComponentsInChildren(true, lights);

            foreach (Light l in lights)
            {
                startedEnabled.Add(l.enabled);
            }
        }

        public void SetLights(bool on)
        {
            AreLightsOn = on;

            for (int i = 0; i < lights.Count; i++)
            {
                if (lights[i] != null)
                {
                    lights[i].enabled = on && startedEnabled[i];
                }
            }
        }

        private void ApplyDarkEnvironment()
        {
            RenderSettings.skybox = null;
            RenderSettings.sun = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ambientColor;
            RenderSettings.reflectionIntensity = 0f;
        }
    }
}
