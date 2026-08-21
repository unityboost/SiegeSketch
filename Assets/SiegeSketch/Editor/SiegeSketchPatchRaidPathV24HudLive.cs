using System.IO;
using UnityEditor;
using UnityEngine;

namespace SiegeSketch.Editor
{
    public static class SiegeSketchPatchRaidPathV24HudLive
    {
        private const string DrawerPath =
            "Assets/SiegeSketch/Runtime/Path/RaidPathDrawer.cs";

        [MenuItem("Siege Sketch/Repair/025 - Path V2.4 Bounds + Live HUD")]
        public static void Patch()
        {
            if (!File.Exists(DrawerPath))
            {
                Debug.LogError(
                    "[Siege Sketch] RaidPathDrawer.cs not found.");
                return;
            }

            string hudPath = FindHudSourcePath();

            if (string.IsNullOrEmpty(hudPath))
            {
                Debug.LogError(
                    "[Siege Sketch] Could not locate the source file containing class RaidPrototypeHUD.");
                return;
            }

            string drawerCode = @"using System.Collections.Generic;
using SiegeSketch.Runtime.Core;
using SiegeSketch.Runtime.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SiegeSketch.Runtime.Path
{
    /// <summary>
    /// Raid path drawing V2.4.
    ///
    /// Validation:
    /// - starts in StartZone
    /// - stays inside the playable camera viewport
    /// - stays within the gameplay path budget
    /// - endpoint finishes inside the chest GoalZone
    ///
    /// Feedback:
    /// - RED while invalid
    /// - GREEN only while fully valid
    ///
    /// The path may continue to be drawn beyond the gameplay budget so the
    /// player always sees what they are doing; it simply stays invalid/red.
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

        [Tooltip(""P0 goal radius around the chest. Kept deliberately compact."")]
        [SerializeField, Min(0.1f)] private float goalRadius = 0.55f;

        [Header(""Playable Screen Bounds"")]
        [Tooltip(""Normalized viewport inset. 0.035 = 3.5% safe margin on every screen edge."")]
        [SerializeField, Range(0f, 0.20f)] private float viewportMargin = 0.035f;

        [Header(""Drawing"")]
        [SerializeField, Min(0.1f)] private float startRadius = 0.90f;
        [SerializeField, Min(0.02f)] private float minimumPointDistance = 0.12f;

        [Tooltip(""Gameplay path budget."")]
        [SerializeField, Min(1f)] private float maxPathLength = 60f;

        [Tooltip(""Technical safeguard only."")]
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
        private float workingLength;

        public RaidPathData PathData => pathData;
        public bool IsDrawing => isDrawing;
        public bool CurrentPathValid => currentPathValid;
        public Transform GoalTransform => goalTransform;

        public float WorkingLength => workingLength;
        public float MaxPathLength => maxPathLength;
        public float RemainingPathLength =>
            Mathf.Max(0f, maxPathLength - workingLength);

        public bool IsOverPathBudget =>
            workingLength > maxPathLength + 0.0001f;

        public bool PathStayedInsidePlayableArea =>
            pathStayedInsidePlayableArea;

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
                // Once any portion leaves the playable screen area,
                // this drawn path remains invalid even if the pointer returns.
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
        }

        private void EndDrawing(Vector2 screenPosition)
        {
            if (TryProjectToGround(
                    screenPosition,
                    out Vector3 releasePoint))
            {
                if (!IsInsidePlayableViewport(releasePoint))
                {
                    pathStayedInsidePlayableArea = false;
                }

                if (workingPoints.Count > 0)
                {
                    Vector3 lastPoint =
                        workingPoints[workingPoints.Count - 1];

                    float segmentLength =
                        Vector3.Distance(lastPoint, releasePoint);

                    if (segmentLength > 0.001f)
                    {
                        TryAppendPoint(releasePoint, segmentLength);
                    }
                }

                EvaluateAndDisplayValidity(releasePoint);
            }
            else
            {
                pathStayedInsidePlayableArea = false;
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

            // The goal may never validate a point outside the playable viewport.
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
            string hudCode = @"using SiegeSketch.Runtime.Core;
using SiegeSketch.Runtime.Gameplay;
using SiegeSketch.Runtime.Path;
using UnityEngine;
using UnityEngine.UI;

namespace SiegeSketch.Runtime.Feedback
{
    /// <summary>
    /// Minimal P0 HUD V1.1.
    /// Directly reads RaidPathDrawer V2.4 every frame.
    /// </summary>
    public sealed class RaidPrototypeHUD : MonoBehaviour
    {
        [Header(""References"")]
        [SerializeField] private RaidSessionManager sessionManager;
        [SerializeField] private RaidTimer raidTimer;
        [SerializeField] private RaidPathDrawer pathDrawer;
        [SerializeField] private Text timerText;
        [SerializeField] private Text pathBudgetText;

        private void Update()
        {
            UpdateTimer();
            UpdatePathBudget();
        }

        private void UpdateTimer()
        {
            if (timerText == null ||
                sessionManager == null ||
                raidTimer == null)
            {
                return;
            }

            bool show =
                sessionManager.CurrentState ==
                RaidSessionManager.RaidState.Raid;

            timerText.gameObject.SetActive(show);

            if (!show)
            {
                return;
            }

            int seconds =
                Mathf.CeilToInt(
                    raidTimer.RemainingTime);

            timerText.text =
                seconds.ToString();
        }

        private void UpdatePathBudget()
        {
            if (pathBudgetText == null ||
                sessionManager == null ||
                pathDrawer == null)
            {
                return;
            }

            bool show =
                sessionManager.CurrentState ==
                    RaidSessionManager.RaidState.Planning ||
                sessionManager.CurrentState ==
                    RaidSessionManager.RaidState.PathValidated;

            pathBudgetText.gameObject.SetActive(show);

            if (!show)
            {
                return;
            }

            int used =
                pathDrawer.WorkingLength <= 0.001f
                    ? 0
                    : Mathf.CeilToInt(pathDrawer.WorkingLength);

            int max =
                Mathf.RoundToInt(pathDrawer.MaxPathLength);

            pathBudgetText.text =
                ""PATH "" +
                used +
                "" / "" +
                max;

            bool warning =
                pathDrawer.IsOverPathBudget ||
                !pathDrawer.PathStayedInsidePlayableArea;

            pathBudgetText.color =
                warning
                    ? new Color(0.95f, 0.18f, 0.14f, 1f)
                    : Color.white;
        }
    }
}
";

            File.WriteAllText(
                Path.GetFullPath(DrawerPath),
                drawerCode);

            File.WriteAllText(
                Path.GetFullPath(hudPath),
                hudCode);

            string drawerVerify =
                File.ReadAllText(Path.GetFullPath(DrawerPath));

            string hudVerify =
                File.ReadAllText(Path.GetFullPath(hudPath));

            if (!drawerVerify.Contains("Raid path drawing V2.4") ||
                !drawerVerify.Contains("IsInsidePlayableViewport") ||
                !drawerVerify.Contains("goalRadius = 0.55f") ||
                !hudVerify.Contains("Minimal P0 HUD V1.1") ||
                !hudVerify.Contains("Mathf.CeilToInt(pathDrawer.WorkingLength)"))
            {
                Debug.LogError(
                    "[Siege Sketch] Path V2.4 / HUD V1.1 verification failed.");
                return;
            }

            AssetDatabase.ImportAsset(
                DrawerPath,
                ImportAssetOptions.ForceUpdate);

            AssetDatabase.ImportAsset(
                hudPath,
                ImportAssetOptions.ForceUpdate);

            AssetDatabase.Refresh(
                ImportAssetOptions.ForceUpdate);

            Debug.Log(
                "[Siege Sketch] Path V2.4 + HUD V1.1 installed in place. " +
                "PATH counter updates live; any path portion outside the safe viewport invalidates the route; " +
                "goal radius reduced to 0.55. Existing GUIDs preserved.");
        }

        private static string FindHudSourcePath()
        {
            string[] guids =
                AssetDatabase.FindAssets("RaidPrototypeHUD");

            for (int i = 0; i < guids.Length; i++)
            {
                string path =
                    AssetDatabase.GUIDToAssetPath(guids[i]);

                if (!path.EndsWith(".cs"))
                {
                    continue;
                }

                string fullPath =
                    Path.GetFullPath(path);

                if (!File.Exists(fullPath))
                {
                    continue;
                }

                string source =
                    File.ReadAllText(fullPath);

                if (source.Contains("class RaidPrototypeHUD"))
                {
                    return path;
                }
            }

            return null;
        }
    }
}
