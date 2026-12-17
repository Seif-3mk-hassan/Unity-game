using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastLight.Lighting
{
    /// <summary>
    /// M3 - Turns every realtime Light under M1's "RoomLights" parent on/off.
    /// Never touches the Player's Flashlight or VisibilityRing because they are not under RoomLights.
    /// Also forces a dark environment (no skybox daylight / ambient glow) so a blackout is truly dark.
    /// </summary>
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

        /// <summary>Re-scan the RoomLights children (call if lights are added at runtime).</summary>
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

        /// <summary>true = lights on (only the ones that were enabled at start), false = all off.</summary>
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
