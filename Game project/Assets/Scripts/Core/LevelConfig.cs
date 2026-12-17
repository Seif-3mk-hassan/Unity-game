using UnityEngine;

namespace LastLight.Core
{
    /// <summary>
    /// Placed once per level scene by Member 1 to supply tuned v1.1 parameters and case story text.
    /// </summary>
    public class LevelConfig : MonoBehaviour
    {
        public static LevelConfig Active { get; private set; }

        [Header("Level Identity")]
        [Range(1, 3)]
        public int levelNumber = 1;
        public string nextSceneName = "Level02";
        public bool isFinalLevel = false;

        [Header("v1.1 Balance Rules (L1: 3/3/1.8, L2: 4/4/2.0, L3: 5/5/2.2)")]
        public int requiredKeyClues = 3;
        public int decoyClueCount = 3;
        public int placedBatteryCount = 6;
        public float culpritBaseSpeed = 1.8f;

        [Header("Case Report (Shown by Member 6 on Level Complete)")]
        public string caseTitle = "Case 01";
        [TextArea(3, 8)]
        public string caseReportText = "Describe what happened and who is responsible.";

        private void Awake()
        {
            Active = this;
        }

        private void OnDestroy()
        {
            if (Active == this)
            {
                Active = null;
            }
        }
    }
}
