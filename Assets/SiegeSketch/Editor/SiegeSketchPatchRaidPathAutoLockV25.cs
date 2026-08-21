using System.IO;
using UnityEditor;
using UnityEngine;

namespace SiegeSketch.Editor
{
    public static class SiegeSketchPatchRaidPathAutoLockV25
    {
        private const string TargetPath =
            "Assets/SiegeSketch/Runtime/Path/RaidPathDrawer.cs";

        [MenuItem("Siege Sketch/Repair/026 - Path V2.5 Auto Lock Goal")]
        public static void Patch()
        {
            if (!File.Exists(TargetPath))
            {
                Debug.LogError(
                    "[Siege Sketch] RaidPathDrawer.cs not found.");
                return;
            }

            string code = @"using System.Collections.Generic;
using SiegeSketch.Runtime.Core;
using SiegeSketch.Runtime.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SiegeSketch.Runtime.Path
{
    /// <summary>
    /// Raid path drawing V2.5 - Auto Lock on Goal.
    ///
    /// Validation:
    /// - starts in StartZone
    /// - stays inside the playable camera viewport
    /// - stays within the gameplay path budget
    /// - endpoint reaches the chest GoalZone
    ///
    /// UX:
    /// - RED while invalid
    /// - as soon as the endpoint becomes valid in the GoalZone:
    ///     * line turns GREEN
    ///     * final endpoint is secured
    ///     * drawing is immediately locked
    ///     * path is validated without waiting for physical pointer release
    /// - continued finger/mouse movement is ignored until a new draw begins
    /// </summary>
    public sealed class RaidPathDrawer : MonoBehaviour
    {
        [Header(""References"")]
        [SerializeField] private RaidSessionManager sessionManager;
        [SerializeField] private Camera gameplayCamera;
        [SerializeField] private Transform startAnchor;
        [SerializeField] private LineRenderer lineRenderer;

        [Header(""Goal Validation"")]
        [SerializeField] private Transform goalTransform;
        [SerializeField, Min(0.1f)] private float goalRadius = 0.55f;

        [Header(""Playable Screen Bounds"")]
        [SerializeField, Range(0f, 0.20f)] private float viewportMargin = 0.035f;

        [Header(""Drawing"")]
        [SerializeField, Min(0.1f)] private float startRadius = 0.90f;
        [SerializeField, Min(0.02f)] private float minimumPointDistance = 0.12f;
        [SerializeField, Min(1f)] private float maxPathLength = 60f;
        [SerializeField, Min(1f)] private float hardDrawingSafetyLimit = 120f;
        [SerializeField, Min(1f)] private float rayDistance = 200f;

        [Header(""Path Feedback"")]
        [SerializeField] private Color invalidPathColor =
            new Color(0.95f, 0.12f, 0.10f, 1f);

        [SerializeField] private Color validPathColor =
            new Color(0.10f, 0.90f, 0.22f, 1f);

        [SerializeField, Range(0.01f, 0.25f)] private float lineVisualHeight = 0.075f;
        [SerializeField, Range(0.02f, 0.20f)] private float lineWidth = 0.065f;

        [Header(""Debug"")]
        [SerializeField] private bool logValidationChanges = false;

        private readonly List<Vector3> workingPoints =
            new List<Vector3>();

        private readonly RaidPathData pathData =
            new RaidPathData();

        private bool isDrawing;
        private bool startedInsideStartZone;
        private bool currentPathValid;
        private bool pathStayedInsidePlayableArea;
        private bool pathLocked;
        private float workingLength;

        public RaidPathData PathData => pathData;
        public bool IsDrawing => isDrawing;
        public bool CurrentPathValid => currentPathValid;
        public bool IsPathLocked => pathLocked;
        public Transform GoalTransform => goalTransform;
        public float WorkingLength => workingLength;
        public float MaxPathLength => maxPathLength;
        public float RemainingPathLength => Mathf.Max(0f, maxPathLength - workingLength);
        public bool IsOverPathBudget => workingLength > maxPathLength + 0.0001f;
        public bool PathStayedInsidePlayableArea => pathStayedInsidePlayableArea;

        private void Awake()
        {
            hardDrawingSafetyLimit =
                Mathf.Max(hardDrawingSafetyLimit, maxPathLength);

            AutoResolveReferences();
            ConfigureLineRenderer();

            if (lineRenderer != null)
            {
                lineRenderer.positionCount = 0;
                ApplyLineColor(false);
            }
        }

        private void Update()
        {
            Pointer pointer = Pointer.current;

            if (pointer == null)
            {
                return;
            }

            Vector2 screenPosition =
                pointer.position.ReadValue();

            if (pointer.press.wasPressedThisFrame)
            {
                TryBeginDrawing(screenPosition);
            }

            if (isDrawing && pointer.press.isPressed)
            {
                ContinueDrawing(screenPosition);
            }

            if (isDrawing && pointer.press.wasReleasedThisFrame)
            {
                EndDrawing(screenPosition);
            }
        }

        private void AutoResolveReferences()
        {
            if (gameplayCamera == null)
            {
                gameplayCamera = Camera.main;
            }

            if (goalTransform == null)
            {
                TreasureChest chest =
                    FindObjectOfType<TreasureChest>();

                if (chest != null)
                {
                    goalTransform = chest.transform;
                }
            }
        }

        private void ConfigureLineRenderer()
        {
            if (lineRenderer == null)
            {
                return;
            }

            lineRenderer.enabled = true;
            lineRenderer.useWorldSpace = true;
            lineRenderer.loop = false;
            lineRenderer.widthCurve =
                AnimationCurve.Linear(0f, 1f, 1f, 1f);
            lineRenderer.widthMultiplier = lineWidth;
            lineRenderer.numCornerVertices = 8;
            lineRenderer.numCapVertices = 8;
            lineRenderer.alignment = LineAlignment.View;
            lineRenderer.textureMode = LineTextureMode.Stretch;
        }

        private void TryBeginDrawing(Vector2 screenPosition)
        {
            AutoResolveReferences();
            ConfigureLineRenderer();

            if (!TryProjectToGround(
                    screenPosition,
                    out Vector3 worldPoint))
            {
                return;
            }

            bool insideStart =
                startAnchor != null &&
                HorizontalDistance(
                    worldPoint,
                    startAnchor.position) <= startRadius;

            if (!insideStart)
            {
                return;
            }

            isDrawing = true;
            pathLocked = false;
            startedInsideStartZone = true;
            currentPathValid = false;
            pathStayedInsidePlayableArea =
                IsInsidePlayableViewport(worldPoint);
            workingLength = 0f;

            workingPoints.Clear();
            workingPoints.Add(worldPoint);
            pathData.Clear();

            if (sessionManager != null)
            {
                sessionManager.NotifyPathInvalidated();
            }

            if (lineRenderer != null)
            {
                lineRenderer.positionCount = 1;
                SetRenderedPoint(0, worldPoint);
                ApplyLineColor(false);
            }
        }

        private void ContinueDrawing(Vector2 screenPosition)
        {
            if (!TryProjectToGround(
                    screenPosition,
                    out Vector3 worldPoint))
            {
                pathStayedInsidePlayableArea = false;
                SetValidity(false);
                return;
            }

            if (!IsInsidePlayableViewport(worldPoint))
            {
                pathStayedInsidePlayableArea = false;
            }

            if (workingPoints.Count == 0)
            {
                return;
            }

            Vector3 lastPoint =
                workingPoints[workingPoints.Count - 1];

            float segmentLength =
                Vector3.Distance(lastPoint, worldPoint);

            if (segmentLength >= minimumPointDistance)
            {
                TryAppendPoint(worldPoint, segmentLength);
            }

            EvaluateAndDisplayValidity(worldPoint);

            // AUTO-LOCK:
            // The instant the route becomes green/valid, secure the actual
            // endpoint under the pointer and stop sampling the touch/mouse.
            if (currentPathValid)
            {
                LockPathAtGoal(worldPoint);
            }
        }

        private void EndDrawing(Vector2 screenPosition)
        {
            // Normally a valid route never reaches this method anymore because
            // V2.5 auto-locks as soon as it enters the GoalZone.
            if (TryProjectToGround(
                    screenPosition,
                    out Vector3 releasePoint))
            {
                if (!IsInsidePlayableViewport(releasePoint))
                {
                    pathStayedInsidePlayableArea = false;
                }

                AppendFinalEndpointIfNeeded(releasePoint);
                EvaluateAndDisplayValidity(releasePoint);
            }
            else
            {
                pathStayedInsidePlayableArea = false;
                SetValidity(false);
            }

            if (currentPathValid)
            {
                LockPathAtGoal(
                    workingPoints.Count > 0
                        ? workingPoints[workingPoints.Count - 1]
                        : Vector3.zero);
                return;
            }

            isDrawing = false;
            pathLocked = false;
            pathData.Clear();

            if (sessionManager != null)
            {
                sessionManager.NotifyPathInvalidated();
            }
        }

        private void LockPathAtGoal(Vector3 exactEndpoint)
        {
            if (pathLocked)
            {
                return;
            }

            AppendFinalEndpointIfNeeded(exactEndpoint);
            EvaluateAndDisplayValidity(exactEndpoint);

            if (!currentPathValid)
            {
                return;
            }

            pathLocked = true;
            isDrawing = false;

            pathData.SetWaypoints(workingPoints);
            ApplyLineColor(true);

            if (sessionManager != null)
            {
                sessionManager.NotifyPathValidated();
            }

            if (logValidationChanges)
            {
                Debug.Log(
                    ""[Siege Sketch] Path AUTO-LOCKED on GoalZone."",
                    this);
            }
        }

        private void AppendFinalEndpointIfNeeded(Vector3 endpoint)
        {
            if (workingPoints.Count == 0)
            {
                return;
            }

            Vector3 lastPoint =
                workingPoints[workingPoints.Count - 1];

            float segmentLength =
                Vector3.Distance(lastPoint, endpoint);

            if (segmentLength <= 0.001f)
            {
                return;
            }

            if (workingLength + segmentLength >
                hardDrawingSafetyLimit)
            {
                return;
            }

            workingLength += segmentLength;
            workingPoints.Add(endpoint);

            if (lineRenderer != null)
            {
                lineRenderer.positionCount =
                    workingPoints.Count;

                SetRenderedPoint(
                    workingPoints.Count - 1,
                    endpoint);
            }
        }

        private void TryAppendPoint(
            Vector3 point,
            float segmentLength)
        {
            if (workingLength + segmentLength >
                hardDrawingSafetyLimit)
            {
                SetValidity(false);
                return;
            }

            workingLength += segmentLength;
            workingPoints.Add(point);

            if (lineRenderer != null)
            {
                lineRenderer.positionCount =
                    workingPoints.Count;

                SetRenderedPoint(
                    workingPoints.Count - 1,
                    point);
            }
        }

        private void EvaluateAndDisplayValidity(
            Vector3 currentEndpoint)
        {
            bool hasEnoughPoints =
                workingPoints.Count >= 2;

            bool withinGameplayBudget =
                !IsOverPathBudget;

            bool endpointInsideGoal =
                IsInsideGoalZone(currentEndpoint);

            bool endpointInsidePlayableArea =
                IsInsidePlayableViewport(currentEndpoint);

            bool valid =
                startedInsideStartZone &&
                hasEnoughPoints &&
                withinGameplayBudget &&
                pathStayedInsidePlayableArea &&
                endpointInsidePlayableArea &&
                endpointInsideGoal;

            SetValidity(valid);
        }

        private void SetValidity(bool valid)
        {
            if (currentPathValid == valid)
            {
                ApplyLineColor(valid);
                return;
            }

            currentPathValid = valid;
            ApplyLineColor(valid);

            if (logValidationChanges)
            {
                Debug.Log(
                    valid
                        ? ""[Siege Sketch] Path feedback -> VALID (green).""
                        : ""[Siege Sketch] Path feedback -> INVALID (red)."",
                    this);
            }
        }

        private void ApplyLineColor(bool valid)
        {
            if (lineRenderer == null)
            {
                return;
            }

            Color color =
                valid
                    ? validPathColor
                    : invalidPathColor;

            lineRenderer.startColor = color;
            lineRenderer.endColor = color;
        }

        private void SetRenderedPoint(
            int index,
            Vector3 groundPoint)
        {
            if (lineRenderer == null)
            {
                return;
            }

            Vector3 visualPoint = groundPoint;
            visualPoint.y += lineVisualHeight;

            lineRenderer.SetPosition(index, visualPoint);
        }

        private bool IsInsideGoalZone(Vector3 point)
        {
            AutoResolveReferences();

            if (goalTransform == null)
            {
                return false;
            }

            if (!IsInsidePlayableViewport(point))
            {
                return false;
            }

            return HorizontalDistance(
                point,
                goalTransform.position) <= goalRadius;
        }

        private bool IsInsidePlayableViewport(Vector3 worldPoint)
        {
            if (gameplayCamera == null)
            {
                return false;
            }

            Vector3 viewport =
                gameplayCamera.WorldToViewportPoint(worldPoint);

            if (viewport.z <= 0f)
            {
                return false;
            }

            float min = viewportMargin;
            float max = 1f - viewportMargin;

            return
                viewport.x >= min &&
                viewport.x <= max &&
                viewport.y >= min &&
                viewport.y <= max;
        }

        private bool TryProjectToGround(
            Vector2 screenPosition,
            out Vector3 worldPoint)
        {
            worldPoint = default;

            if (gameplayCamera == null)
            {
                return false;
            }

            Ray ray =
                gameplayCamera.ScreenPointToRay(screenPosition);

            float groundY =
                startAnchor != null
                    ? startAnchor.position.y
                    : 0f;

            Plane gameplayPlane =
                new Plane(
                    Vector3.up,
                    new Vector3(0f, groundY, 0f));

            if (!gameplayPlane.Raycast(
                    ray,
                    out float enter))
            {
                return false;
            }

            if (enter < 0f || enter > rayDistance)
            {
                return false;
            }

            worldPoint = ray.GetPoint(enter);
            worldPoint.y = groundY;

            return true;
        }

        private static float HorizontalDistance(
            Vector3 a,
            Vector3 b)
        {
            Vector3 delta = b - a;
            delta.y = 0f;
            return delta.magnitude;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (startAnchor != null)
            {
                Gizmos.DrawWireSphere(
                    startAnchor.position,
                    startRadius);
            }

            if (goalTransform != null)
            {
                Gizmos.DrawWireSphere(
                    goalTransform.position,
                    goalRadius);
            }
        }
#endif
    }
}
";
            string fullPath = Path.GetFullPath(TargetPath);

            File.WriteAllText(fullPath, code);

            string verification = File.ReadAllText(fullPath);

            if (!verification.Contains("Raid path drawing V2.5") ||
                !verification.Contains("LockPathAtGoal") ||
                !verification.Contains("pathLocked = true") ||
                !verification.Contains("AUTO-LOCKED on GoalZone"))
            {
                Debug.LogError(
                    "[Siege Sketch] Path V2.5 auto-lock verification failed.");
                return;
            }

            AssetDatabase.ImportAsset(
                TargetPath,
                ImportAssetOptions.ForceUpdate);

            AssetDatabase.Refresh(
                ImportAssetOptions.ForceUpdate);

            Debug.Log(
                "[Siege Sketch] RaidPathDrawer V2.5 installed in place. " +
                "The route now auto-locks and validates the instant it reaches the valid GoalZone. " +
                "Continued touch/mouse movement is ignored until a new draw starts. Existing GUID preserved.");
        }
    }
}
