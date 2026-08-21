using System.IO;
using UnityEditor;
using UnityEngine;

namespace SiegeSketch.Editor
{
    public static class SiegeSketchPatchRaidPathVisualV22
    {
        private const string TargetPath =
            "Assets/SiegeSketch/Runtime/Path/RaidPathDrawer.cs";

        [MenuItem("Siege Sketch/Repair/021 - Smooth Raid Path Visual V2.2")]
        public static void Patch()
        {
            if (!File.Exists(TargetPath))
            {
                Debug.LogError(
                    "[Siege Sketch] RaidPathDrawer.cs not found at: " +
                    TargetPath);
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
    /// Raid path drawing V2.1.
    ///
    /// UX:
    /// - RED while invalid
    /// - GREEN while endpoint is inside the chest goal zone
    ///
    /// Rendering:
    /// - path DATA stays exactly on the gameplay ground plane
    /// - only the LineRenderer VISUAL is lifted slightly above the floor
    ///   to avoid clipping/z-fighting and jagged ""broken"" segments
    /// - line geometry is normalized to a thin rounded ribbon
    /// </summary>
    public sealed class RaidPathDrawer : MonoBehaviour
    {
        [Header(""References"")]
        [SerializeField] private RaidSessionManager sessionManager;
        [SerializeField] private Camera gameplayCamera;
        [SerializeField] private Transform startAnchor;
        [SerializeField] private LineRenderer lineRenderer;

        [Header(""Goal Validation"")]
        [Tooltip(""Optional. If empty, the TreasureChest in the scene is found automatically."")]
        [SerializeField] private Transform goalTransform;
        [SerializeField, Min(0.1f)] private float goalRadius = 0.90f;

        [Header(""Drawing"")]
        [SerializeField, Min(0.1f)] private float startRadius = 0.90f;
        [SerializeField, Min(0.02f)] private float minimumPointDistance = 0.12f;
        [SerializeField, Min(1f)] private float maxPathLength = 30f;
        [SerializeField, Min(1f)] private float rayDistance = 200f;

        [Header(""Path Feedback"")]
        [SerializeField] private Color invalidPathColor =
            new Color(0.95f, 0.12f, 0.10f, 1f);

        [SerializeField] private Color validPathColor =
            new Color(0.10f, 0.90f, 0.22f, 1f);

        [Tooltip(""Visual-only lift above the ground. Path data remains on the ground plane."")]
        [SerializeField, Range(0.01f, 0.25f)] private float lineVisualHeight = 0.075f;

        [Tooltip(""Thin readable mobile path width."")]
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
        private float workingLength;

        public RaidPathData PathData => pathData;
        public bool IsDrawing => isDrawing;
        public bool CurrentPathValid => currentPathValid;
        public Transform GoalTransform => goalTransform;

        private void Awake()
        {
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

            // Reset any legacy/custom width curve that could create spikes.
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
            startedInsideStartZone = true;
            currentPathValid = false;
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
                return;
            }

            if (workingPoints.Count == 0)
            {
                return;
            }

            Vector3 lastPoint =
                workingPoints[workingPoints.Count - 1];

            float segmentLength =
                Vector3.Distance(
                    lastPoint,
                    worldPoint);

            if (segmentLength >= minimumPointDistance)
            {
                if (workingLength + segmentLength <= maxPathLength)
                {
                    workingLength += segmentLength;
                    workingPoints.Add(worldPoint);

                    if (lineRenderer != null)
                    {
                        lineRenderer.positionCount =
                            workingPoints.Count;

                        SetRenderedPoint(
                            workingPoints.Count - 1,
                            worldPoint);
                    }
                }
            }

            EvaluateAndDisplayValidity(worldPoint);
        }

        private void EndDrawing(Vector2 screenPosition)
        {
            if (TryProjectToGround(
                    screenPosition,
                    out Vector3 releasePoint))
            {
                AppendReleasePointIfUseful(releasePoint);
                EvaluateAndDisplayValidity(releasePoint);
            }
            else
            {
                SetValidity(false);
            }

            isDrawing = false;

            if (currentPathValid)
            {
                pathData.SetWaypoints(workingPoints);

                if (sessionManager != null)
                {
                    sessionManager.NotifyPathValidated();
                }
            }
            else
            {
                pathData.Clear();

                if (sessionManager != null)
                {
                    sessionManager.NotifyPathInvalidated();
                }
            }
        }

        private void AppendReleasePointIfUseful(Vector3 releasePoint)
        {
            if (workingPoints.Count == 0)
            {
                return;
            }

            Vector3 lastPoint =
                workingPoints[workingPoints.Count - 1];

            float segmentLength =
                Vector3.Distance(
                    lastPoint,
                    releasePoint);

            if (segmentLength <= 0.001f)
            {
                return;
            }

            if (workingLength + segmentLength > maxPathLength)
            {
                return;
            }

            workingLength += segmentLength;
            workingPoints.Add(releasePoint);

            if (lineRenderer != null)
            {
                lineRenderer.positionCount =
                    workingPoints.Count;

                SetRenderedPoint(
                    workingPoints.Count - 1,
                    releasePoint);
            }
        }

        private void EvaluateAndDisplayValidity(Vector3 currentEndpoint)
        {
            bool hasEnoughPoints =
                workingPoints.Count >= 2;

            bool withinLength =
                workingLength <= maxPathLength;

            bool endpointInsideGoal =
                IsInsideGoalZone(currentEndpoint);

            bool valid =
                startedInsideStartZone &&
                hasEnoughPoints &&
                withinLength &&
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

            // The repaired Sprites/Default material supports vertex tint,
            // so we only tint the renderer here. We do NOT overwrite the
            // material color every frame.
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

            return HorizontalDistance(
                point,
                goalTransform.position) <= goalRadius;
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
                gameplayCamera.ScreenPointToRay(
                    screenPosition);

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

            if (!verification.Contains("lineVisualHeight") ||
                !verification.Contains("SetRenderedPoint") ||
                !verification.Contains("widthCurve") ||
                !verification.Contains("LineAlignment.View"))
            {
                Debug.LogError(
                    "[Siege Sketch] Raid Path visual V2.2 verification failed.");
                return;
            }

            AssetDatabase.ImportAsset(
                TargetPath,
                ImportAssetOptions.ForceUpdate);

            AssetDatabase.Refresh(
                ImportAssetOptions.ForceUpdate);

            Debug.Log(
                "[Siege Sketch] RaidPathDrawer V2.2 installed in place. " +
                "Path data remains planar, while the rendered ribbon is lifted, thin and rounded. " +
                "Existing GUID/references preserved.");
        }
    }
}
