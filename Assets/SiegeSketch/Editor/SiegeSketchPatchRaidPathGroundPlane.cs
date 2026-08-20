using System.IO;
using UnityEditor;
using UnityEngine;

namespace SiegeSketch.Editor
{
    public static class SiegeSketchPatchRaidPathGroundPlane
    {
        private const string TargetPath =
            "Assets/SiegeSketch/Runtime/Path/RaidPathDrawer.cs";

        [MenuItem("Siege Sketch/Repair/014 - Fix Raid Path Ground Projection")]
        public static void Patch()
        {
            if (!File.Exists(TargetPath))
            {
                Debug.LogError(
                    "[Siege Sketch] RaidPathDrawer.cs not found at: " +
                    TargetPath);
                return;
            }

            string source = File.ReadAllText(TargetPath);

            const string oldBlock =
@"        private bool TryProjectToGround(Vector2 screenPosition, out Vector3 worldPoint)
        {
            worldPoint = default;

            if (gameplayCamera == null)
            {
                return false;
            }

            Ray ray = gameplayCamera.ScreenPointToRay(screenPosition);

            if (!Physics.Raycast(
                    ray,
                    out RaycastHit hit,
                    rayDistance,
                    groundMask,
                    QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            worldPoint = hit.point;
            return true;
        }";

            const string newBlock =
@"        private bool TryProjectToGround(Vector2 screenPosition, out Vector3 worldPoint)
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
        }";

            if (!source.Contains(oldBlock))
            {
                Debug.LogError(
                    "[Siege Sketch] Ground projection patch aborted: " +
                    "expected TryProjectToGround block was not found. " +
                    "No file was changed.");
                return;
            }

            source = source.Replace(oldBlock, newBlock);

            string fullPath = Path.GetFullPath(TargetPath);
            File.WriteAllText(fullPath, source);

            string verification = File.ReadAllText(fullPath);

            if (!verification.Contains("Plane gameplayPlane") ||
                verification.Contains("worldPoint = hit.point;"))
            {
                Debug.LogError(
                    "[Siege Sketch] Ground projection patch verification failed.");
                return;
            }

            AssetDatabase.ImportAsset(
                TargetPath,
                ImportAssetOptions.ForceUpdate);

            AssetDatabase.Refresh(
                ImportAssetOptions.ForceUpdate);

            Debug.Log(
                "[Siege Sketch] RaidPathDrawer fixed: pointer now projects " +
                "onto the flat gameplay plane and ignores obstacle colliders. " +
                "Existing .meta/GUID and serialized references preserved.");
        }
    }
}
