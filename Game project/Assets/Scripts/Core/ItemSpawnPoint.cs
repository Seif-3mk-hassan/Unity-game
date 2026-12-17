using UnityEngine;

namespace LastLight.Core
{
    /// <summary>
    /// Placed by Member 1 on every marker under ItemPoints; read by Member 5's LevelItemSpawner.
    /// </summary>
    public class ItemSpawnPoint : MonoBehaviour
    {
        [Tooltip("Identifier for the room containing this point (used to enforce max 2 batteries per room).")]
        public string roomId = "Room_01";

        [Tooltip("True if this marker is within 25 meters of PlayerStart.")]
        public bool isWithin25mOfStart = false;

        [Tooltip("True if this marker is inside a culprit spawn room (Key Clues never spawn here).")]
        public bool isInCulpritSpawnRoom = false;

        private void OnDrawGizmos()
        {
            Gizmos.color = isInCulpritSpawnRoom
                ? Color.red
                : (isWithin25mOfStart ? Color.green : Color.yellow);
            Gizmos.DrawWireSphere(transform.position, 0.25f);
        }
    }
}
