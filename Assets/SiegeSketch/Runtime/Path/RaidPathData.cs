using System;
using System.Collections.Generic;
using UnityEngine;

namespace SiegeSketch.Runtime.Path
{
    /// <summary>
    /// Runtime data container for the validated raid path.
    /// Stores the cleaned world-space waypoints and the resulting total length.
    /// </summary>
    [Serializable]
    public sealed class RaidPathData
    {
        [SerializeField]
        private List<Vector3> waypoints = new List<Vector3>();

        [SerializeField]
        private float totalLength;

        public IReadOnlyList<Vector3> Waypoints => waypoints;
        public int Count => waypoints.Count;
        public float TotalLength => totalLength;
        public bool HasPath => waypoints.Count >= 2;

        public Vector3 this[int index] => waypoints[index];

        public void Clear()
        {
            waypoints.Clear();
            totalLength = 0f;
        }

        public void SetWaypoints(IList<Vector3> points)
        {
            waypoints.Clear();

            if (points == null)
            {
                totalLength = 0f;
                return;
            }

            for (int i = 0; i < points.Count; i++)
            {
                waypoints.Add(points[i]);
            }

            RecalculateLength();
        }

        public void SetWaypoints(IEnumerable<Vector3> points)
        {
            waypoints.Clear();

            if (points == null)
            {
                totalLength = 0f;
                return;
            }

            foreach (Vector3 point in points)
            {
                waypoints.Add(point);
            }

            RecalculateLength();
        }

        public Vector3 GetWaypoint(int index)
        {
            return waypoints[index];
        }

        private void RecalculateLength()
        {
            totalLength = 0f;

            for (int i = 1; i < waypoints.Count; i++)
            {
                totalLength += Vector3.Distance(waypoints[i - 1], waypoints[i]);
            }
        }
    }
}
