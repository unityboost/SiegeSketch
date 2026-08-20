using System.IO;
using UnityEditor;
using UnityEngine;

namespace SiegeSketch.Editor
{
    public static class SiegeSketchPatchSquadLocomotionV4
    {
        private const string TargetPath =
            "Assets/SiegeSketch/Runtime/Squad/SquadController.cs";

        [MenuItem("Siege Sketch/Repair/010 - Patch Squad Locomotion V4")]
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
    /// P0-B squad locomotion V4 - stable formation lanes.
    ///
    /// Goals:
    /// - all soldiers keep a fixed formation slot
    /// - one shared, smoothed formation frame is used by the whole squad
    /// - wall stops do not cause the formation to reshuffle
    /// - the path is extrapolated beyond its final point instead of collapsing
    ///   every row onto the same endpoint
    /// - dead soldiers leave holes; surviving soldiers are never reassigned
    ///
    /// Agency rule:
    /// no NavMesh, no danger avoidance and no automatic route correction.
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

        [Header(""Path Following"")]
        [Tooltip(""Distance sampled before/after the formation center to smooth the shared path direction."")]
        [SerializeField, Min(0.05f)] private float tangentSmoothingDistance = 0.70f;

        [Tooltip(""How quickly the ONE shared formation frame rotates toward the path direction."")]
        [SerializeField, Min(0.1f)] private float formationFrameSharpness = 8f;

        [Tooltip(""Reduces formation width slightly in sharp bends."")]
        [SerializeField, Range(0.45f, 1f)] private float minimumCurveWidthScale = 0.78f;

        [Tooltip(""How strongly curve compression reacts to a bend."")]
        [SerializeField, Range(0.1f, 2f)] private float curveCompressionStrength = 0.85f;

        [Header(""Obstacle Blocking"")]
        [Tooltip(""How far ahead of the squad front the drawn route is inspected for walls."")]
        [SerializeField, Min(0.1f)] private float obstacleLookAheadDistance = 1.25f;

        [Tooltip(""Sampling step used while checking the drawn route for a wall."")]
        [SerializeField, Min(0.03f)] private float obstacleProbeStep = 0.12f;

        [Tooltip(""Radius around the route center used to detect a wall."")]
        [SerializeField, Min(0.03f)] private float obstacleProbeRadius = 0.24f;

        [Tooltip(""Distance kept between the squad front and the first detected point inside the wall."")]
        [SerializeField, Min(0f)] private float obstacleStopDistance = 0.38f;

        [Tooltip(""Vertical height of the wall probe above the ground plane."")]
        [SerializeField, Min(0f)] private float obstacleProbeHeight = 0.42f;

        [SerializeField] private LayerMask obstacleMask = ~0;

        [Header(""Motion"")]
        [SerializeField, Min(0.1f)] private float rotationSharpness = 16f;
        [SerializeField, Min(0.1f)] private float positionSharpness = 22f;

        private readonly List<Vector3> activePath = new List<Vector3>();
        private readonly List<float> cumulativeDistances = new List<float>();
        private readonly List<FormationSlot> formationSlots = new List<FormationSlot>();

        private bool raidRunning;
        private float squadFrontDistance;
        private float totalPathLength;
        private float maximumBackOffset;
        private DestructibleWall blockingWall;

        // One shared frame for the entire formation.
        private Vector3 sharedFormationTangent = Vector3.forward;
        private bool sharedFrameInitialized;

        public int SoldierCount => soldiers.Count;
        public bool RaidRunning => raidRunning;
        public float SquadFrontDistance => squadFrontDistance;
        public float TotalPathLength => totalPathLength;
        public bool IsBlocked => blockingWall != null && !blockingWall.IsDestroyed;
        public DestructibleWall BlockingWall => IsBlocked ? blockingWall : null;

        private struct FormationSlot
        {
            public float lateralOffset;
            public float backOffset;

            public FormationSlot(float lateralOffset, float backOffset)
            {
                this.lateralOffset = lateralOffset;
                this.backOffset = backOffset;
            }
        }

        private void Awake()
        {
            if (soldiers.Count == 0)
            {
                CollectSoldiersFromChildren();
            }

            RebuildFormationSlots();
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

            // If Result was reached, the squad freezes exactly where it is.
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

                float stopFrontDistance =
                    Mathf.Max(
                        0f,
                        wallPathDistance - obstacleStopDistance);

                // Keep moving toward the intended attack position.
                // Detection itself must not freeze the group early.
                squadFrontDistance =
                    Mathf.MoveTowards(
                        squadFrontDistance,
                        stopFrontDistance,
                        moveSpeed * Time.deltaTime);

                if (squadFrontDistance > stopFrontDistance)
                {
                    squadFrontDistance = stopFrontDistance;
                }

                UpdateSoldierFormation(false);
                return;
            }

            blockingWall = null;

            squadFrontDistance +=
                moveSpeed * Time.deltaTime;

            UpdateSoldierFormation(false);

            // Keep enough longitudinal travel for the rear rows.
            // SamplePathPosition extrapolates beyond the last point, so the
            // formation never collapses onto the path endpoint.
            if (squadFrontDistance >=
                totalPathLength + maximumBackOffset)
            {
                squadFrontDistance =
                    totalPathLength + maximumBackOffset;

                UpdateSoldierFormation(false);
                raidRunning = false;
            }
        }

        public void CollectSoldiersFromChildren()
        {
            soldiers.Clear();

            for (int i = 0; i < transform.childCount; i++)
            {
                Transform child =
                    transform.GetChild(i);

                if (child.gameObject.activeInHierarchy)
                {
                    soldiers.Add(child);
                }
            }

            RebuildFormationSlots();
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
            RebuildFormationSlots();

            squadFrontDistance = 0f;
            blockingWall = null;
            raidRunning = true;
            sharedFrameInitialized = false;

            UpdateSoldierFormation(true);
        }

        private void HandleRaidReset()
        {
            raidRunning = false;
            squadFrontDistance = 0f;
            totalPathLength = 0f;
            maximumBackOffset = 0f;
            blockingWall = null;
            sharedFrameInitialized = false;

            activePath.Clear();
            cumulativeDistances.Clear();
        }

        private void HandleRaidFinished(bool victory)
        {
            raidRunning = false;
            blockingWall = null;
        }

        private void CopyActivePath()
        {
            activePath.Clear();

            for (int i = 0;
                 i < pathDrawer.PathData.Count;
                 i++)
            {
                activePath.Add(
                    pathDrawer.PathData[i]);
            }
        }

        private void BuildDistanceTable()
        {
            cumulativeDistances.Clear();
            cumulativeDistances.Add(0f);

            totalPathLength = 0f;

            for (int i = 1;
                 i < activePath.Count;
                 i++)
            {
                totalPathLength +=
                    Vector3.Distance(
                        activePath[i - 1],
                        activePath[i]);

                cumulativeDistances.Add(
                    totalPathLength);
            }
        }

        private void RebuildFormationSlots()
        {
            formationSlots.Clear();
            maximumBackOffset = 0f;

            formationColumns =
                Mathf.Max(2, formationColumns);

            int soldierIndex = 0;
            int row = 0;

            while (soldierIndex < soldiers.Count)
            {
                int remaining =
                    soldiers.Count - soldierIndex;

                int soldiersInRow =
                    Mathf.Min(
                        formationColumns,
                        remaining);

                float backOffset =
                    row * formationSpacing;

                maximumBackOffset =
                    Mathf.Max(
                        maximumBackOffset,
                        backOffset);

                for (int column = 0;
                     column < soldiersInRow;
                     column++)
                {
                    float centeredColumn =
                        column -
                        (soldiersInRow - 1) * 0.5f;

                    formationSlots.Add(
                        new FormationSlot(
                            centeredColumn *
                            formationSpacing,
                            backOffset));

                    soldierIndex++;
                }

                row++;
            }
        }

        private bool TryFindWallAhead(
            out DestructibleWall foundWall,
            out float wallPathDistance)
        {
            foundWall = null;
            wallPathDistance = 0f;

            float startDistance =
                Mathf.Max(
                    0f,
                    squadFrontDistance);

            float endDistance =
                Mathf.Min(
                    totalPathLength,
                    squadFrontDistance +
                    obstacleLookAheadDistance);

            for (float distance = startDistance;
                 distance <= endDistance;
                 distance += obstacleProbeStep)
            {
                SamplePathPosition(
                    distance,
                    out Vector3 pathPoint);

                Vector3 probePosition =
                    pathPoint +
                    Vector3.up *
                    obstacleProbeHeight;

                Collider[] hits =
                    Physics.OverlapSphere(
                        probePosition,
                        obstacleProbeRadius,
                        obstacleMask,
                        QueryTriggerInteraction.Ignore);

                for (int i = 0;
                     i < hits.Length;
                     i++)
                {
                    DestructibleWall wall =
                        hits[i]
                            .GetComponentInParent<
                                DestructibleWall>();

                    if (wall == null ||
                        wall.IsDestroyed)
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

        private void UpdateSoldierFormation(
            bool snap)
        {
            int count =
                Mathf.Min(
                    soldiers.Count,
                    formationSlots.Count);

            if (count == 0)
            {
                return;
            }

            // IMPORTANT:
            // Every soldier uses the SAME formation frame.
            // This prevents rows from rotating independently and visually
            // swapping lanes in curves, at walls or near the chest.
            float formationCenterDistance =
                squadFrontDistance -
                maximumBackOffset * 0.5f;

            Vector3 desiredSharedTangent =
                SampleSmoothedTangent(
                    formationCenterDistance);

            UpdateSharedFormationFrame(
                desiredSharedTangent,
                snap);

            Vector3 sharedRight =
                Vector3.Cross(
                    Vector3.up,
                    sharedFormationTangent)
                    .normalized;

            float sharedCurveWidthScale =
                CalculateCurveWidthScale(
                    formationCenterDistance);

            for (int i = 0;
                 i < count;
                 i++)
            {
                Transform soldier =
                    soldiers[i];

                if (soldier == null)
                {
                    continue;
                }

                // Dead/inactive soldiers keep their reserved slot.
                // We do NOT rebuild/reindex the formation.
                if (!soldier.gameObject.activeInHierarchy)
                {
                    continue;
                }

                FormationSlot slot =
                    formationSlots[i];

                float soldierDistance =
                    squadFrontDistance -
                    slot.backOffset;

                SamplePathPosition(
                    soldierDistance,
                    out Vector3 centerPoint);

                Vector3 targetPosition =
                    centerPoint +
                    sharedRight *
                    slot.lateralOffset *
                    sharedCurveWidthScale;

                targetPosition.y =
                    soldier.position.y;

                if (snap)
                {
                    soldier.position =
                        targetPosition;
                }
                else
                {
                    float positionT =
                        1f -
                        Mathf.Exp(
                            -positionSharpness *
                            Time.deltaTime);

                    soldier.position =
                        Vector3.Lerp(
                            soldier.position,
                            targetPosition,
                            positionT);
                }

                Vector3 facing =
                    sharedFormationTangent;

                facing.y = 0f;

                if (facing.sqrMagnitude >
                    0.0001f)
                {
                    Quaternion targetRotation =
                        Quaternion.LookRotation(
                            facing.normalized,
                            Vector3.up);

                    if (snap)
                    {
                        soldier.rotation =
                            targetRotation;
                    }
                    else
                    {
                        float rotationT =
                            1f -
                            Mathf.Exp(
                                -rotationSharpness *
                                Time.deltaTime);

                        soldier.rotation =
                            Quaternion.Slerp(
                                soldier.rotation,
                                targetRotation,
                                rotationT);
                    }
                }
            }
        }

        private void UpdateSharedFormationFrame(
            Vector3 desiredTangent,
            bool snap)
        {
            desiredTangent.y = 0f;

            if (desiredTangent.sqrMagnitude <
                0.0001f)
            {
                desiredTangent =
                    Vector3.forward;
            }

            desiredTangent.Normalize();

            if (snap ||
                !sharedFrameInitialized)
            {
                sharedFormationTangent =
                    desiredTangent;

                sharedFrameInitialized = true;
                return;
            }

            float frameT =
                1f -
                Mathf.Exp(
                    -formationFrameSharpness *
                    Time.deltaTime);

            sharedFormationTangent =
                Vector3.Slerp(
                    sharedFormationTangent,
                    desiredTangent,
                    frameT);

            sharedFormationTangent.y = 0f;

            if (sharedFormationTangent.sqrMagnitude <
                0.0001f)
            {
                sharedFormationTangent =
                    desiredTangent;
            }
            else
            {
                sharedFormationTangent.Normalize();
            }
        }

        private float CalculateCurveWidthScale(
            float distance)
        {
            float sample =
                tangentSmoothingDistance;

            Vector3 before =
                SampleRawTangent(
                    distance - sample);

            Vector3 after =
                SampleRawTangent(
                    distance + sample);

            float angle =
                Vector3.Angle(
                    before,
                    after);

            float bend01 =
                Mathf.Clamp01(
                    angle / 90f);

            float compression =
                Mathf.Clamp01(
                    bend01 *
                    curveCompressionStrength);

            return Mathf.Lerp(
                1f,
                minimumCurveWidthScale,
                compression);
        }

        private Vector3 SampleSmoothedTangent(
            float distance)
        {
            float halfWindow =
                tangentSmoothingDistance;

            SamplePathPosition(
                distance - halfWindow,
                out Vector3 before);

            SamplePathPosition(
                distance + halfWindow,
                out Vector3 after);

            Vector3 tangent =
                after - before;

            tangent.y = 0f;

            if (tangent.sqrMagnitude <
                0.0001f)
            {
                tangent =
                    SampleRawTangent(
                        distance);
            }

            return tangent.normalized;
        }

        private Vector3 SampleRawTangent(
            float distance)
        {
            if (activePath.Count < 2)
            {
                return Vector3.forward;
            }

            if (distance <= 0f)
            {
                return FlattenedDirection(
                    activePath[1] -
                    activePath[0]);
            }

            if (distance >= totalPathLength)
            {
                return FlattenedDirection(
                    activePath[
                        activePath.Count - 1] -
                    activePath[
                        activePath.Count - 2]);
            }

            int segmentIndex =
                FindSegmentIndex(distance);

            return FlattenedDirection(
                activePath[segmentIndex + 1] -
                activePath[segmentIndex]);
        }

        private void SamplePathPosition(
            float distance,
            out Vector3 position)
        {
            Vector3 firstDirection =
                FlattenedDirection(
                    activePath[1] -
                    activePath[0]);

            if (distance <= 0f)
            {
                position =
                    activePath[0] +
                    firstDirection * distance;
                return;
            }

            if (distance >= totalPathLength)
            {
                Vector3 finalDirection =
                    FlattenedDirection(
                        activePath[
                            activePath.Count - 1] -
                        activePath[
                            activePath.Count - 2]);

                // IMPORTANT:
                // Extrapolate beyond the final waypoint.
                // Do not clamp all rows onto the same endpoint.
                position =
                    activePath[
                        activePath.Count - 1] +
                    finalDirection *
                    (distance - totalPathLength);

                return;
            }

            int segmentIndex =
                FindSegmentIndex(distance);

            float segmentStartDistance =
                cumulativeDistances[
                    segmentIndex];

            float segmentEndDistance =
                cumulativeDistances[
                    segmentIndex + 1];

            float segmentLength =
                segmentEndDistance -
                segmentStartDistance;

            float t =
                segmentLength >
                Mathf.Epsilon
                    ? (distance -
                       segmentStartDistance) /
                      segmentLength
                    : 0f;

            position =
                Vector3.LerpUnclamped(
                    activePath[segmentIndex],
                    activePath[
                        segmentIndex + 1],
                    t);
        }

        private int FindSegmentIndex(
            float distance)
        {
            for (int i = 0;
                 i <
                 cumulativeDistances.Count - 1;
                 i++)
            {
                if (distance <=
                    cumulativeDistances[i + 1])
                {
                    return i;
                }
            }

            return
                cumulativeDistances.Count - 2;
        }

        private static Vector3 FlattenedDirection(
            Vector3 direction)
        {
            direction.y = 0f;

            if (direction.sqrMagnitude <
                0.0001f)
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

            for (int i = 0;
                 i < activePath.Count;
                 i++)
            {
                Gizmos.DrawSphere(
                    activePath[i],
                    0.07f);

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

            string fullPath =
                Path.GetFullPath(TargetPath);

            File.WriteAllText(
                fullPath,
                code);

            string verification =
                File.ReadAllText(
                    fullPath);

            if (!verification.Contains("sharedFormationTangent") ||
                !verification.Contains("Extrapolate beyond the final waypoint"))
            {
                Debug.LogError(
                    "[Siege Sketch] Squad locomotion V4 patch verification failed.");
                return;
            }

            AssetDatabase.ImportAsset(
                TargetPath,
                ImportAssetOptions.ForceUpdate);

            AssetDatabase.Refresh(
                ImportAssetOptions.ForceUpdate);

            Debug.Log(
                "[Siege Sketch] Squad locomotion V4 patched in place. " +
                "Existing .meta/GUID preserved.");
        }
    }
}
