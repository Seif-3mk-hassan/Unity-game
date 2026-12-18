using LastLight.Core;
using UnityEngine;

namespace LastLight.Culprit
{
    // Based on Lab 2 (CharacterController), Lab 3 (Waypoints, Vector3.Distance, LayerMask),
    // Lab 4 (Tags & OnTriggerEnter), and Lab 6 (Animator isWalking / isRunning).
    // Wanders even when lights are ON; moves faster when lights are OUT.
    public class CulpritAI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform playerTransform;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private Transform[] patrolPoints;
        [SerializeField] private LayerMask wallLayer;

        [Header("Lights ON vs Lights OUT Speeds")]
        [SerializeField] private float lightPatrolSpeed = 1.5f;
        [SerializeField] private float darkPatrolSpeed = 2.2f;
        [SerializeField] private float baseSpeed = 1.8f;
        [SerializeField] private float maxLightRunSpeed = 2.5f;
        [SerializeField] private float darkRunBonus = 0.9f;
        [SerializeField] private float speedPerMinute = 0.2f;
        [SerializeField] private float maxDarkRunSpeed = 3.4f;

        [Header("Vision & 4-Second Lose Sight Rule")]
        [SerializeField] private float sightRange = 18f;
        [SerializeField] private float fieldOfView = 140f;
        [SerializeField] private float closeSenseRange = 2.5f;
        [SerializeField] private float loseSightDuration = 4.0f;
        [SerializeField] private float eyeHeight = 1.5f;
        [SerializeField] private float playerChestHeight = 1.1f;

        [Header("Spawn & Catch Settings")]
        [SerializeField] private float minSpawnDistance = 30f;
        [SerializeField] private float catchDistance = 1.0f;
        [SerializeField] private int fallbackElapsedMinutes = 0;

        [Header("Animation (Lab 6)")]
        [SerializeField] private Animator animator;

        [HideInInspector] public bool isHunting = false;
        [HideInInspector] public bool isChasingPlayer = false;
        [HideInInspector] public bool canSeePlayer = false;
        [HideInInspector] public bool hasCaughtPlayer = false;
        [HideInInspector] public float lostSightTimer = 0f;
        [HideInInspector] public float currentDistanceToPlayer = 999f;
        [HideInInspector] public float currentSpeed = 0f;

        private CharacterController controller;
        private int currentPatrolIndex = 0;
        private float waypointStuckTimer = 0f;
        private Vector3 lastSeenPosition;
        private Vector3 lastProgressPosition;

        void Start()
        {
            controller = GetComponent<CharacterController>();

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            if (wallLayer.value == 0)
            {
                wallLayer = GameLayers.WallMask;
            }

            if (playerTransform == null)
            {
                GameObject playerObj = GameObject.FindGameObjectWithTag(GameLayers.PlayerTag);
                if (playerObj != null)
                {
                    playerTransform = playerObj.transform;
                }
            }

            if (spawnPoints == null || spawnPoints.Length == 0)
            {
                FindSpawnPointsInScene();
            }

            if (patrolPoints == null || patrolPoints.Length == 0)
            {
                FindPatrolPointsInScene();
            }

            if (LevelConfig.Active != null)
            {
                baseSpeed = LevelConfig.Active.culpritBaseSpeed;
            }

            isHunting = GameServices.Clock != null && GameServices.Clock.IsBlackout;
            isChasingPlayer = false;
            canSeePlayer = false;
            hasCaughtPlayer = false;
            lostSightTimer = 0f;
            currentSpeed = 0f;

            MoveToFairSpawn();
            lastProgressPosition = transform.position;
            UpdateAnimator(false, false);
        }

        void OnEnable()
        {
            GameEvents.OnBlackoutStarted += HandleBlackoutStarted;
            GameEvents.OnLightsRestored += HandleLightsRestored;
        }

        void OnDisable()
        {
            GameEvents.OnBlackoutStarted -= HandleBlackoutStarted;
            GameEvents.OnLightsRestored -= HandleLightsRestored;
        }

        void Update()
        {
            if (playerTransform == null)
            {
                GameObject playerObj = GameObject.FindGameObjectWithTag(GameLayers.PlayerTag);
                if (playerObj != null)
                {
                    playerTransform = playerObj.transform;
                }
                else
                {
                    return;
                }
            }

            currentDistanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);

            if (!GameSessionState.IsGameplayActive || hasCaughtPlayer)
            {
                canSeePlayer = false;
                currentSpeed = 0f;
                UpdateAnimator(false, false);
                return;
            }

            if (GameServices.Clock != null)
            {
                isHunting = GameServices.Clock.IsBlackout;
            }

            canSeePlayer = CheckLineOfSight();

            if (canSeePlayer)
            {
                isChasingPlayer = true;
                lostSightTimer = 0f;
                lastSeenPosition = playerTransform.position;
            }
            else if (isChasingPlayer)
            {
                lostSightTimer += Time.deltaTime;
                if (lostSightTimer >= loseSightDuration)
                {
                    isChasingPlayer = false;
                    lostSightTimer = 0f;
                    AdvancePatrolPoint();
                }
            }

            if (isChasingPlayer)
            {
                RunTowardTarget();
            }
            else
            {
                WalkPatrolRoute();
            }

            if (currentDistanceToPlayer <= catchDistance && HasClearCatchPath())
            {
                CatchPlayer();
            }
        }

        void OnTriggerEnter(Collider other)
        {
            if (!hasCaughtPlayer && GameSessionState.IsGameplayActive && other.gameObject.CompareTag(GameLayers.PlayerTag))
            {
                if (HasClearCatchPath())
                {
                    CatchPlayer();
                }
            }
        }

        public void SetFallbackElapsedMinutes(int minutes)
        {
            if (minutes < 0)
            {
                minutes = 0;
            }
            fallbackElapsedMinutes = minutes;
        }

        void RunTowardTarget()
        {
            int elapsedMinutes = fallbackElapsedMinutes;
            if (GameServices.Clock != null)
            {
                elapsedMinutes = GameServices.Clock.ElapsedMinutes;
            }

            if (isHunting)
            {
                currentSpeed = Mathf.Min(baseSpeed + darkRunBonus + speedPerMinute * elapsedMinutes, maxDarkRunSpeed);
            }
            else
            {
                currentSpeed = Mathf.Min(baseSpeed + speedPerMinute * elapsedMinutes, maxLightRunSpeed);
            }

            Vector3 targetPos = canSeePlayer ? playerTransform.position : lastSeenPosition;
            Vector3 moveDirection = targetPos - transform.position;
            moveDirection.y = 0f;

            if (moveDirection.magnitude > 0.35f)
            {
                MoveAndFace(moveDirection.normalized, currentSpeed);
                UpdateAnimator(false, true);
            }
            else
            {
                currentSpeed = 0f;
                UpdateAnimator(false, false);
            }
        }

        void WalkPatrolRoute()
        {
            Transform[] route = (patrolPoints != null && patrolPoints.Length > 0) ? patrolPoints : spawnPoints;
            if (route == null || route.Length == 0)
            {
                currentSpeed = 0f;
                UpdateAnimator(false, false);
                return;
            }

            if (currentPatrolIndex >= route.Length || route[currentPatrolIndex] == null)
            {
                currentPatrolIndex = 0;
            }

            Transform targetPoint = route[currentPatrolIndex];
            if (targetPoint == null)
            {
                currentSpeed = 0f;
                UpdateAnimator(false, false);
                return;
            }

            Vector3 moveDirection = targetPoint.position - transform.position;
            moveDirection.y = 0f;

            if (moveDirection.magnitude <= 1.0f)
            {
                AdvancePatrolPoint();
                waypointStuckTimer = 0f;
                lastProgressPosition = transform.position;
                return;
            }

            float activeWalkSpeed = isHunting ? darkPatrolSpeed : lightPatrolSpeed;

            if (Vector3.Distance(transform.position, lastProgressPosition) < 0.05f * activeWalkSpeed * Time.deltaTime)
            {
                waypointStuckTimer += Time.deltaTime;
                if (waypointStuckTimer >= 1.5f)
                {
                    AdvancePatrolPoint();
                    waypointStuckTimer = 0f;
                }
            }
            else
            {
                waypointStuckTimer = 0f;
            }
            lastProgressPosition = transform.position;

            currentSpeed = activeWalkSpeed;
            MoveAndFace(moveDirection.normalized, currentSpeed);
            UpdateAnimator(true, false);
        }

        void MoveAndFace(Vector3 normalizedDirection, float speed)
        {
            Quaternion targetRotation = Quaternion.LookRotation(normalizedDirection, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * 8f);

            if (controller != null)
            {
                Vector3 motion = normalizedDirection * speed;
                motion.y = -2f;
                controller.Move(motion * Time.deltaTime);
            }
            else
            {
                transform.position += normalizedDirection * (speed * Time.deltaTime);
            }
        }

        bool CheckLineOfSight()
        {
            if (playerTransform == null || currentDistanceToPlayer > sightRange)
            {
                return false;
            }

            Vector3 eyePos = transform.position + Vector3.up * eyeHeight;
            Vector3 targetPos = playerTransform.position + Vector3.up * playerChestHeight;
            Vector3 flatDir = targetPos - eyePos;
            flatDir.y = 0f;

            if (currentDistanceToPlayer > closeSenseRange && flatDir.sqrMagnitude > 0.001f)
            {
                float angle = Vector3.Angle(transform.forward, flatDir.normalized);
                if (angle > fieldOfView * 0.5f)
                {
                    return false;
                }
            }

            return !Physics.Linecast(eyePos, targetPos, wallLayer, QueryTriggerInteraction.Ignore);
        }

        bool HasClearCatchPath()
        {
            if (playerTransform == null)
            {
                return false;
            }

            Vector3 eyePos = transform.position + Vector3.up * eyeHeight;
            Vector3 targetPos = playerTransform.position + Vector3.up * playerChestHeight;
            return !Physics.Linecast(eyePos, targetPos, wallLayer, QueryTriggerInteraction.Ignore);
        }

        void AdvancePatrolPoint()
        {
            Transform[] route = (patrolPoints != null && patrolPoints.Length > 0) ? patrolPoints : spawnPoints;
            if (route == null || route.Length == 0)
            {
                return;
            }

            if (route.Length == 1)
            {
                currentPatrolIndex = 0;
                return;
            }

            int nextIndex = Random.Range(0, route.Length);
            if (nextIndex == currentPatrolIndex)
            {
                nextIndex = (currentPatrolIndex + 1) % route.Length;
            }
            currentPatrolIndex = nextIndex;
        }

        void HandleBlackoutStarted()
        {
            if (hasCaughtPlayer || !GameSessionState.IsGameplayActive)
            {
                return;
            }

            isHunting = true;
            waypointStuckTimer = 0f;
            lastProgressPosition = transform.position;
        }

        void HandleLightsRestored()
        {
            if (hasCaughtPlayer)
            {
                return;
            }

            isHunting = false;
            isChasingPlayer = false;
            canSeePlayer = false;
            lostSightTimer = 0f;
            MoveToFairSpawn();
            lastProgressPosition = transform.position;
        }

        void CatchPlayer()
        {
            if (hasCaughtPlayer)
            {
                return;
            }

            hasCaughtPlayer = true;
            isHunting = false;
            isChasingPlayer = false;
            canSeePlayer = false;
            currentSpeed = 0f;
            UpdateAnimator(false, false);
            GameEvents.RaisePlayerCaught();
        }

        void MoveToFairSpawn()
        {
            if (spawnPoints == null || spawnPoints.Length == 0)
            {
                return;
            }

            Transform chosenSpawn = spawnPoints[0];

            if (playerTransform != null)
            {
                Transform[] validSpawns = new Transform[spawnPoints.Length];
                int validCount = 0;
                float farthestDistance = -1f;
                Transform farthestSpawn = spawnPoints[0];

                for (int i = 0; i < spawnPoints.Length; i++)
                {
                    if (spawnPoints[i] == null)
                    {
                        continue;
                    }

                    float dist = Vector3.Distance(spawnPoints[i].position, playerTransform.position);
                    if (dist > farthestDistance)
                    {
                        farthestDistance = dist;
                        farthestSpawn = spawnPoints[i];
                    }

                    if (dist >= minSpawnDistance)
                    {
                        validSpawns[validCount] = spawnPoints[i];
                        validCount++;
                    }
                }

                if (validCount > 0)
                {
                    chosenSpawn = validSpawns[Random.Range(0, validCount)];
                }
                else
                {
                    chosenSpawn = farthestSpawn;
                    Debug.LogWarning("CulpritAI: No spawn point >= 30m found; using farthest spawn.");
                }
            }

            if (chosenSpawn != null)
            {
                if (controller != null)
                {
                    controller.enabled = false;
                    transform.position = chosenSpawn.position;
                    controller.enabled = true;
                }
                else
                {
                    transform.position = chosenSpawn.position;
                }

                if (playerTransform != null)
                {
                    Vector3 lookDir = playerTransform.position - transform.position;
                    lookDir.y = 0f;
                    if (lookDir.sqrMagnitude > 0.01f)
                    {
                        transform.rotation = Quaternion.LookRotation(lookDir, Vector3.up);
                    }
                }
            }
        }

        void FindSpawnPointsInScene()
        {
            GameObject spawnsRoot = GameObject.Find("CulpritSpawns");
            if (spawnsRoot == null)
            {
                return;
            }

            int count = spawnsRoot.transform.childCount;
            if (count == 0)
            {
                return;
            }

            spawnPoints = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                spawnPoints[i] = spawnsRoot.transform.GetChild(i);
            }
        }

        void FindPatrolPointsInScene()
        {
            GameObject patrolRoot = GameObject.Find("PatrolPoints");
            if (patrolRoot == null)
            {
                return;
            }

            int count = patrolRoot.transform.childCount;
            if (count == 0)
            {
                return;
            }

            patrolPoints = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                patrolPoints[i] = patrolRoot.transform.GetChild(i);
            }
        }

        void UpdateAnimator(bool isWalking, bool isRunning)
        {
            if (animator == null || animator.runtimeAnimatorController == null)
            {
                return;
            }

            animator.SetBool("isWalking", isWalking);
            animator.SetBool("isRunning", isRunning);
        }
    }
}
