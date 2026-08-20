using System;
using System.Collections.Generic;
using SiegeSketch.Runtime.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SiegeSketch.Runtime.Path
{
    /// <summary>
    /// Prototype 0 path drawing:
    /// pointer input -> ground projection -> sampled world points -> LineRenderer preview.
    ///
    /// For P0-A, a path is considered valid when:
    /// - drawing started inside the start anchor radius
    /// - at least two sampled points exist
    ///
    /// More advanced validation (endpoint/chest, obstacles, etc.) will be added later.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class RaidPathDrawer : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Camera gameplayCamera;
        [SerializeField] private Transform startAnchor;
        [SerializeField] private RaidSessionManager sessionManager;

        [Header("Ground Projection")]
        [SerializeField] private LayerMask groundMask = ~0;
        [SerializeField] private float rayDistance = 250f;

        [Header("Drawing")]
        [SerializeField, Min(0.05f)] private float startRadius = 1.25f;
        [SerializeField, Min(0.01f)] private float minimumPointDistance = 0.20f;
        [SerializeField, Min(1f)] private float maximumPathLength = 40f;

        [Header("Preview")]
        [SerializeField, Min(0.01f)] private float lineWidth = 0.18f;
        [SerializeField] private float lineYOffset = 0.04f;

        private readonly List<Vector3> sampledPoints = new List<Vector3>();
        private readonly RaidPathData pathData = new RaidPathData();

        private LineRenderer lineRenderer;
        private bool isDrawing;
        private float sampledLength;

        public RaidPathData PathData => pathData;
        public bool IsDrawing => isDrawing;
        public bool HasValidPath => pathData.HasPath;

        public event Action<RaidPathData> PathChanged;
        public event Action<RaidPathData> PathCompleted;

        private void Awake()
        {
            lineRenderer = GetComponent<LineRenderer>();
            ConfigureLineRenderer();

            if (gameplayCamera == null)
            {
                gameplayCamera = Camera.main;
            }

            ClearPath(false);
        }

        private void Update()
        {
            if (!CanAcceptDrawingInput())
            {
                return;
            }

            Pointer pointer = Pointer.current;
            if (pointer == null)
            {
                return;
            }

            if (pointer.press.wasPressedThisFrame)
            {
                TryBeginPath(pointer.position.ReadValue());
            }

            if (isDrawing && pointer.press.isPressed)
            {
                ContinuePath(pointer.position.ReadValue());
            }

            if (isDrawing && pointer.press.wasReleasedThisFrame)
            {
                CompletePath();
            }
        }

        public void ClearPath()
        {
            ClearPath(true);
        }

        private bool CanAcceptDrawingInput()
        {
            if (sessionManager == null)
            {
                return true;
            }

            return sessionManager.IsPlanning;
        }

        private void TryBeginPath(Vector2 screenPosition)
        {
            if (!TryProjectToGround(screenPosition, out Vector3 worldPoint))
            {
                return;
            }

            if (startAnchor != null)
            {
                Vector3 flattenedDelta = worldPoint - startAnchor.position;
                flattenedDelta.y = 0f;

                if (flattenedDelta.sqrMagnitude > startRadius * startRadius)
                {
                    return;
                }
            }

            sampledPoints.Clear();
            sampledLength = 0f;
            pathData.Clear();

            AddPoint(worldPoint);

            isDrawing = true;

            if (sessionManager != null)
            {
                sessionManager.NotifyPathInvalidated();
            }
        }

        private void ContinuePath(Vector2 screenPosition)
        {
            if (!TryProjectToGround(screenPosition, out Vector3 worldPoint))
            {
                return;
            }

            if (sampledPoints.Count == 0)
            {
                AddPoint(worldPoint);
                return;
            }

            Vector3 previous = sampledPoints[sampledPoints.Count - 1];
            float segmentLength = Vector3.Distance(previous, worldPoint);

            if (segmentLength < minimumPointDistance)
            {
                return;
            }

            float remainingLength = maximumPathLength - sampledLength;
            if (remainingLength <= 0f)
            {
                return;
            }

            if (segmentLength > remainingLength)
            {
                Vector3 direction = (worldPoint - previous).normalized;
                worldPoint = previous + direction * remainingLength;
            }

            AddPoint(worldPoint);
        }

        private void CompletePath()
        {
            isDrawing = false;

            pathData.SetWaypoints(sampledPoints);

            if (pathData.HasPath)
            {
                sessionManager?.NotifyPathValidated();
                PathCompleted?.Invoke(pathData);
            }
            else
            {
                sessionManager?.NotifyPathInvalidated();
            }

            PathChanged?.Invoke(pathData);
        }

        private void AddPoint(Vector3 worldPoint)
        {
            if (sampledPoints.Count > 0)
            {
                sampledLength += Vector3.Distance(
                    sampledPoints[sampledPoints.Count - 1],
                    worldPoint);
            }

            sampledPoints.Add(worldPoint);
            pathData.SetWaypoints(sampledPoints);

            RefreshLine();
            PathChanged?.Invoke(pathData);
        }

        private bool TryProjectToGround(Vector2 screenPosition, out Vector3 worldPoint)
        {
            worldPoint = default;

            if (gameplayCamera == null)
            {
                return false;
            }

            Ray ray = gameplayCamera.ScreenPointToRay(screenPosition);

            // P0 uses a flat gameplay floor.
            // Project the pointer onto a mathematical horizontal plane instead
            // of raycasting scene colliders. Otherwise walls, cannons, chests,
            // etc. can become accidental path surfaces and inject elevated
            // waypoints into the raid path.
            float groundY =
                startAnchor != null
                    ? startAnchor.position.y
                    : 0f;

            Plane gameplayPlane =
                new Plane(
                    Vector3.up,
                    new Vector3(0f, groundY, 0f));

            if (!gameplayPlane.Raycast(ray, out float enter))
            {
                return false;
            }

            if (enter < 0f || enter > rayDistance)
            {
                return false;
            }

            worldPoint = ray.GetPoint(enter);

            // Keep path data perfectly planar.
            worldPoint.y = groundY;

            return true;
        }

        private void RefreshLine()
        {
            if (lineRenderer == null)
            {
                return;
            }

            lineRenderer.positionCount = sampledPoints.Count;

            for (int i = 0; i < sampledPoints.Count; i++)
            {
                Vector3 point = sampledPoints[i];
                point.y += lineYOffset;
                lineRenderer.SetPosition(i, point);
            }
        }

        private void ClearPath(bool notify)
        {
            isDrawing = false;
            sampledLength = 0f;

            sampledPoints.Clear();
            pathData.Clear();

            if (lineRenderer != null)
            {
                lineRenderer.positionCount = 0;
            }

            sessionManager?.NotifyPathInvalidated();

            if (notify)
            {
                PathChanged?.Invoke(pathData);
            }
        }

        private void ConfigureLineRenderer()
        {
            lineRenderer.useWorldSpace = true;
            lineRenderer.loop = false;
            lineRenderer.widthMultiplier = lineWidth;
            lineRenderer.numCapVertices = 6;
            lineRenderer.numCornerVertices = 4;
            lineRenderer.positionCount = 0;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (startAnchor == null)
            {
                return;
            }

            Gizmos.DrawWireSphere(startAnchor.position, startRadius);
        }
#endif
    }
}
