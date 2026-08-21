using System.IO;
using UnityEditor;
using UnityEngine;

namespace SiegeSketch.Editor
{
    public static class SiegeSketchPatchSquadLocomotionV51
    {
        private const string TargetPath =
            "Assets/SiegeSketch/Runtime/Squad/SquadController.cs";

        [MenuItem("Siege Sketch/Repair/012 - Patch Squad Locomotion V5.1")]
        public static void Patch()
        {
            if (!File.Exists(TargetPath))
            {
                Debug.LogError(
                    "[Siege Sketch] SquadController.cs not found at: " +
                    TargetPath);
                return;
            }

            string code = @"using System.Collections.Generic;
using SiegeSketch.Runtime.Core;
using SiegeSketch.Runtime.Gameplay;
using SiegeSketch.Runtime.Path;
using UnityEngine;

namespace SiegeSketch.Runtime.Squad
{
    /// <summary>
    /// P0-B squad locomotion V5.1.
    ///
    /// Stable rigid formation driven by ONE centered formation anchor.
    /// Every soldier keeps a fixed slot. The squad never moves backward
    /// because of obstacle probing and never rebuilds formation after deaths.
    /// </summary>
    public sealed class SquadController : MonoBehaviour
    {
        [Header(""References"")]
        [SerializeField] private RaidSessionManager sessionManager;
        [SerializeField] private RaidPathDrawer pathDrawer;

        [Header(""Squad"")]
        [SerializeField] private List<Transform> soldiers = new List<Transform>();
        [SerializeField, Min(0.1f)] private float moveSpeed = 3.5f;
        [SerializeField, Min(0.1f)] private float formationSpacing = 0.48f;
        [SerializeField, Min(2)] private int formationColumns = 5;

        [Header(""Formation Anchor"")]
        [SerializeField, Min(0.05f)] private float tangentSmoothingDistance = 0.90f;
        [SerializeField, Min(0.1f)] private float anchorRotationSharpness = 7.0f;

        [Header(""Obstacle Blocking"")]
        [SerializeField, Min(0.1f)] private float obstacleLookAheadDistance = 1.25f;
        [SerializeField, Min(0.03f)] private float obstacleProbeStep = 0.12f;
        [SerializeField, Min(0.03f)] private float obstacleProbeRadius = 0.24f;
        [SerializeField, Min(0f)] private float obstacleStopDistance = 0.38f;
        [SerializeField, Min(0f)] private float obstacleProbeHeight = 0.42f;
        [SerializeField] private LayerMask obstacleMask = ~0;

        private readonly List<Vector3> activePath = new List<Vector3>();
        private readonly List<float> cumulativeDistances = new List<float>();
        private readonly List<FormationSlot> formationSlots = new List<FormationSlot>();

        private readonly List<Vector3> initialSoldierLocalPositions = new List<Vector3>();
        private readonly List<Quaternion> initialSoldierLocalRotations = new List<Quaternion>();

        private bool raidRunning;
        private float formationCenterDistance;
        private float totalPathLength;

        private float formationFrontExtent;
        private float formationRearExtent;

        private DestructibleWall blockingWall;

        private Vector3 initialRootPosition;
        private Quaternion initialRootRotation;
        private bool initialStateCaptured;

        public int SoldierCount => soldiers.Count;
        public bool RaidRunning => raidRunning;

        // Kept for compatibility with existing debug/tools.
        public float SquadFrontDistance =>
            formationCenterDistance + formationFrontExtent;

        public float TotalPathLength => totalPathLength;
        public bool IsBlocked => blockingWall != null && !blockingWall.IsDestroyed;
        public DestructibleWall BlockingWall => IsBlocked ? blockingWall : null;

        private struct FormationSlot
        {
            public Vector3 localPosition;
            public Quaternion localRotation;

            public FormationSlot(
                Vector3 localPosition,
                Quaternion localRotation)
            {
                this.localPosition = localPosition;
                this.localRotation = localRotation;
            }
        }

        private void Awake()
        {
            if (soldiers.Count == 0)
            {
                CollectSoldiersFromChildren();
            }

            CaptureInitialState();
            BuildCenteredFormationSlotsFromCurrentLayout();
        }

        private void OnEnable()
        {
            if (sessionManager == null)
            {
                return;
            }

            sessionManager.RaidStarted += HandleRaidStarted;
            sessionManager.RaidReset += HandleRaidReset;
            sessionManager.RaidFinished += HandleRaidFinished;
        }

        private void OnDisable()
        {
            if (sessionManager == null)
            {
                return;
            }

            sessionManager.RaidStarted -= HandleRaidStarted;
            sessionManager.RaidReset -= HandleRaidReset;
            sessionManager.RaidFinished -= HandleRaidFinished;
        }

        private void Update()
        {
            if (!raidRunning ||
                activePath.Count < 2 ||
                totalPathLength <= 0f)
            {
                return;
            }

            if (sessionManager != null &&
                sessionManager.CurrentState != RaidSessionManager.RaidState.Raid)
            {
                raidRunning = false;
                blockingWall = null;
                return;
            }

            if (TryFindWallAhead(
                    out DestructibleWall wall,
                    out float wallPathDistance))
            {
                blockingWall = wall;

                float desiredCenterStop =
                    wallPathDistance
                    - obstacleStopDistance
                    - formationFrontExtent;

                // Critical stability rule:
                // obstacle sampling is allowed to stop forward motion,
                // but it is NEVER allowed to pull the formation backward.
                if (desiredCenterStop > formationCenterDistance)
                {
                    formationCenterDistance =
                        Mathf.MoveTowards(
                            formationCenterDistance,
                            desiredCenterStop,
                            moveSpeed * Time.deltaTime);
                }

                UpdateFormationAnchor(false);
                return;
            }

            blockingWall = null;

            float maxCenterDistance =
                Mathf.Max(
                    -formationFrontExtent,
                    totalPathLength - formationFrontExtent);

            formationCenterDistance =
                Mathf.MoveTowards(
                    formationCenterDistance,
                    maxCenterDistance,
                    moveSpeed * Time.deltaTime);

            UpdateFormationAnchor(false);

            if (formationCenterDistance >= maxCenterDistance)
            {
                raidRunning = false;
            }
        }

        public void CollectSoldiersFromChildren()
        {
            soldiers.Clear();

            for (int i = 0; i < transform.childCount; i++)
            {
                Transform child = transform.GetChild(i);

                if (child.GetComponent<SoldierAgent>() != null)
                {
                    soldiers.Add(child);
                }
            }
        }

        private void CaptureInitialState()
        {
            initialRootPosition = transform.position;
            initialRootRotation = transform.rotation;

            initialSoldierLocalPositions.Clear();
            initialSoldierLocalRotations.Clear();

            for (int i = 0; i < soldiers.Count; i++)
            {
                Transform soldier = soldiers[i];

                if (soldier == null)
                {
                    initialSoldierLocalPositions.Add(Vector3.zero);
                    initialSoldierLocalRotations.Add(Quaternion.identity);
                    continue;
                }

                initialSoldierLocalPositions.Add(soldier.localPosition);
                initialSoldierLocalRotations.Add(soldier.localRotation);
            }

            initialStateCaptured = true;
        }

        /// <summary>
        /// Builds slots from the layout that already exists in the scene.
        /// This means the V5.1 patch does not invent a new grid at raid start,
        /// avoiding the small ""formation snap"" caused by re-layout.
        /// </summary>
        private void BuildCenteredFormationSlotsFromCurrentLayout()
        {
            formationSlots.Clear();
            formationFrontExtent = 0f;
            formationRearExtent = 0f;

            if (soldiers.Count == 0)
            {
                return;
            }

            float minZ = float.PositiveInfinity;
            float maxZ = float.NegativeInfinity;

            for (int i = 0; i < soldiers.Count; i++)
            {
                Transform soldier = soldiers[i];

                if (soldier == null)
                {
                    continue;
                }

                float z = soldier.localPosition.z;
                minZ = Mathf.Min(minZ, z);
                maxZ = Mathf.Max(maxZ, z);
            }

            if (float.IsInfinity(minZ) || float.IsInfinity(maxZ))
            {
                return;
            }

            float centerZ = (minZ + maxZ) * 0.5f;

            for (int i = 0; i < soldiers.Count; i++)
            {
                Transform soldier = soldiers[i];

                if (soldier == null)
                {
                    formationSlots.Add(
                        new FormationSlot(
                            Vector3.zero,
                            Quaternion.identity));
                    continue;
                }

                Vector3 slotPosition = soldier.localPosition;
                slotPosition.z -= centerZ;

                formationFrontExtent =
                    Mathf.Max(
                        formationFrontExtent,
                        slotPosition.z);

                formationRearExtent =
                    Mathf.Max(
                        formationRearExtent,
                        -slotPosition.z);

                formationSlots.Add(
                    new FormationSlot(
                        slotPosition,
                        soldier.localRotation));
            }
        }

        private void HandleRaidStarted()
        {
            if (pathDrawer == null ||
                !pathDrawer.PathData.HasPath)
            {
                Debug.LogWarning(
                    ""[Siege Sketch] Squad cannot start: no valid raid path."",
                    this);
                return;
            }

            CopyActivePath();

            if (activePath.Count < 2)
            {
                Debug.LogWarning(
                    ""[Siege Sketch] Squad cannot start: path needs at least two points."",
                    this);
                return;
            }

            BuildDistanceTable();

            // Front row starts on the first point of the player's path.
            formationCenterDistance = -formationFrontExtent;

            blockingWall = null;
            raidRunning = true;

            ApplyFixedFormationSlots();
            UpdateFormationAnchor(true);
        }

        private void HandleRaidReset()
        {
            raidRunning = false;
            formationCenterDistance = 0f;
            totalPathLength = 0f;
            blockingWall = null;

            activePath.Clear();
            cumulativeDistances.Clear();

            RestoreInitialState();
        }

        private void HandleRaidFinished(bool victory)
        {
            raidRunning = false;
            blockingWall = null;
        }

        private void RestoreInitialState()
        {
            if (!initialStateCaptured)
            {
                return;
            }

            transform.position = initialRootPosition;
            transform.rotation = initialRootRotation;

            int count =
                Mathf.Min(
                    soldiers.Count,
                    initialSoldierLocalPositions.Count);

            for (int i = 0; i < count; i++)
            {
                Transform soldier = soldiers[i];

                if (soldier == null)
                {
                    continue;
                }

                SoldierAgent agent =
                    soldier.GetComponent<SoldierAgent>();

                if (agent != null)
                {
                    agent.ResetCombat();
                }

                soldier.localPosition =
                    initialSoldierLocalPositions[i];

                soldier.localRotation =
                    initialSoldierLocalRotations[i];
            }

            BuildCenteredFormationSlotsFromCurrentLayout();
        }

        private void ApplyFixedFormationSlots()
        {
            int count =
                Mathf.Min(
                    soldiers.Count,
                    formationSlots.Count);

            for (int i = 0; i < count; i++)
            {
                Transform soldier = soldiers[i];

                if (soldier == null)
                {
                    continue;
                }

                FormationSlot slot = formationSlots[i];

                soldier.localPosition = slot.localPosition;
                soldier.localRotation = slot.localRotation;
            }
        }

        private void CopyActivePath()
        {
            activePath.Clear();

            for (int i = 0; i < pathDrawer.PathData.Count; i++)
            {
                activePath.Add(pathDrawer.PathData[i]);
            }
        }

        private void BuildDistanceTable()
        {
            cumulativeDistances.Clear();
            cumulativeDistances.Add(0f);

            totalPathLength = 0f;

            for (int i = 1; i < activePath.Count; i++)
            {
                totalPathLength +=
                    Vector3.Distance(
                        activePath[i - 1],
                        activePath[i]);

                cumulativeDistances.Add(totalPathLength);
            }
        }

        private bool TryFindWallAhead(
            out DestructibleWall foundWall,
            out float wallPathDistance)
        {
            foundWall = null;
            wallPathDistance = 0f;

            float frontDistance =
                formationCenterDistance + formationFrontExtent;

            float startDistance =
                Mathf.Max(0f, frontDistance);

            float endDistance =
                Mathf.Min(
                    totalPathLength,
                    startDistance + obstacleLookAheadDistance);

            for (float distance = startDistance;
                 distance <= endDistance;
                 distance += obstacleProbeStep)
            {
                SamplePathPosition(
                    distance,
                    out Vector3 pathPoint);

                Vector3 probePosition =
                    pathPoint
                    + Vector3.up * obstacleProbeHeight;

                Collider[] hits =
                    Physics.OverlapSphere(
                        probePosition,
                        obstacleProbeRadius,
                        obstacleMask,
                        QueryTriggerInteraction.Ignore);

                for (int i = 0; i < hits.Length; i++)
                {
                    DestructibleWall wall =
                        hits[i]
                            .GetComponentInParent<DestructibleWall>();

                    if (wall == null || wall.IsDestroyed)
                    {
                        continue;
                    }

                    foundWall = wall;
                    wallPathDistance = distance;
                    return true;
                }
            }

            return false;
        }

        private void UpdateFormationAnchor(bool snapRotation)
        {
            SamplePathPosition(
                formationCenterDistance,
                out Vector3 centerPosition);

            Vector3 tangent =
                SampleSmoothedTangent(
                    formationCenterDistance);

            transform.position = centerPosition;

            tangent.y = 0f;

            if (tangent.sqrMagnitude < 0.0001f)
            {
                return;
            }

            Quaternion targetRotation =
                Quaternion.LookRotation(
                    tangent.normalized,
                    Vector3.up);

            if (snapRotation)
            {
                transform.rotation = targetRotation;
                return;
            }

            float rotationT =
                1f -
                Mathf.Exp(
                    -anchorRotationSharpness
                    * Time.deltaTime);

            transform.rotation =
                Quaternion.Slerp(
                    transform.rotation,
                    targetRotation,
                    rotationT);
        }

        private Vector3 SampleSmoothedTangent(float distance)
        {
            float halfWindow =
                tangentSmoothingDistance;

            SamplePathPosition(
                distance - halfWindow,
                out Vector3 before);

            SamplePathPosition(
                distance + halfWindow,
                out Vector3 after);

            Vector3 tangent = after - before;
            tangent.y = 0f;

            if (tangent.sqrMagnitude < 0.0001f)
            {
                tangent = SampleRawTangent(distance);
            }

            return tangent.normalized;
        }

        private Vector3 SampleRawTangent(float distance)
        {
            if (activePath.Count < 2)
            {
                return Vector3.forward;
            }

            if (distance <= 0f)
            {
                return FlattenedDirection(
                    activePath[1] - activePath[0]);
            }

            if (distance >= totalPathLength)
            {
                return FlattenedDirection(
                    activePath[activePath.Count - 1]
                    - activePath[activePath.Count - 2]);
            }

            int segmentIndex =
                FindSegmentIndex(distance);

            return FlattenedDirection(
                activePath[segmentIndex + 1]
                - activePath[segmentIndex]);
        }

        private void SamplePathPosition(
            float distance,
            out Vector3 position)
        {
            Vector3 firstDirection =
                FlattenedDirection(
                    activePath[1] - activePath[0]);

            if (distance <= 0f)
            {
                position =
                    activePath[0]
                    + firstDirection * distance;
                return;
            }

            if (distance >= totalPathLength)
            {
                position =
                    activePath[activePath.Count - 1];
                return;
            }

            int segmentIndex =
                FindSegmentIndex(distance);

            float segmentStartDistance =
                cumulativeDistances[segmentIndex];

            float segmentEndDistance =
                cumulativeDistances[segmentIndex + 1];

            float segmentLength =
                segmentEndDistance - segmentStartDistance;

            float t =
                segmentLength > Mathf.Epsilon
                    ? (distance - segmentStartDistance)
                      / segmentLength
                    : 0f;

            position =
                Vector3.LerpUnclamped(
                    activePath[segmentIndex],
                    activePath[segmentIndex + 1],
                    t);
        }

        private int FindSegmentIndex(float distance)
        {
            for (int i = 0;
                 i < cumulativeDistances.Count - 1;
                 i++)
            {
                if (distance <= cumulativeDistances[i + 1])
                {
                    return i;
                }
            }

            return cumulativeDistances.Count - 2;
        }

        private static Vector3 FlattenedDirection(Vector3 direction)
        {
            direction.y = 0f;

            if (direction.sqrMagnitude < 0.0001f)
            {
                return Vector3.forward;
            }

            return direction.normalized;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (activePath.Count == 0)
            {
                return;
            }

            for (int i = 0; i < activePath.Count; i++)
            {
                Gizmos.DrawSphere(activePath[i], 0.07f);

                if (i > 0)
                {
                    Gizmos.DrawLine(
                        activePath[i - 1],
                        activePath[i]);
                }
            }
        }
#endif
    }
}
";
            string fullPath = Path.GetFullPath(TargetPath);

            File.WriteAllText(fullPath, code);

            string verification = File.ReadAllText(fullPath);

            if (!verification.Contains("V5.1") ||
                !verification.Contains("NEVER allowed to pull the formation backward") ||
                !verification.Contains("BuildCenteredFormationSlotsFromCurrentLayout"))
            {
                Debug.LogError(
                    "[Siege Sketch] Squad locomotion V5.1 patch verification failed.");
                return;
            }

            AssetDatabase.ImportAsset(
                TargetPath,
                ImportAssetOptions.ForceUpdate);

            AssetDatabase.Refresh(
                ImportAssetOptions.ForceUpdate);

            Debug.Log(
                "[Siege Sketch] Squad locomotion V5.1 patched in place. " +
                "Centered pivot + no backward obstacle correction + existing layout slots. " +
                "Existing .meta/GUID preserved.");
        }
    }
}
