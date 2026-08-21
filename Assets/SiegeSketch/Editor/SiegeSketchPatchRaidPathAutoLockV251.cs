using System.IO;
using UnityEditor;
using UnityEngine;

namespace SiegeSketch.Editor
{
    public static class SiegeSketchPatchRaidPathAutoLockV251
    {
        private const string TargetPath =
            "Assets/SiegeSketch/Runtime/Path/RaidPathDrawer.cs";

        [MenuItem("Siege Sketch/Repair/027 - Path V2.5.1 Lock Guard")]
        public static void Patch()
        {
            if (!File.Exists(TargetPath))
            {
                Debug.LogError(
                    "[Siege Sketch] RaidPathDrawer.cs not found.");
                return;
            }

            string fullPath =
                Path.GetFullPath(TargetPath);

            string source =
                File.ReadAllText(fullPath);

            const string oldMethodStart =
@"        private void TryBeginDrawing(Vector2 screenPosition)
        {
            AutoResolveReferences();
            ConfigureLineRenderer();";

            const string newMethodStart =
@"        private void TryBeginDrawing(Vector2 screenPosition)
        {
            // V2.5.1 LOCK GUARD:
            // Once a route is auto-locked/validated, no pointer press is allowed
            // to start a new route until the raid/session is reset.
            //
            // This is essential because the RAID button overlaps the StartZone
            // in screen space in the current P0 layout. Without this guard,
            // pressing RAID can be interpreted by RaidPathDrawer first as a new
            // path start, which clears PathData and sends Planning immediately
            // before the UI button calls TryStartRaid().
            if (pathLocked)
            {
                return;
            }

            if (sessionManager != null &&
                sessionManager.CurrentState !=
                RaidSessionManager.RaidState.Planning)
            {
                return;
            }

            AutoResolveReferences();
            ConfigureLineRenderer();";

            if (!source.Contains(oldMethodStart))
            {
                Debug.LogError(
                    "[Siege Sketch] V2.5.1 patch aborted: expected " +
                    "TryBeginDrawing block was not found. No file changed.");
                return;
            }

            source =
                source.Replace(
                    oldMethodStart,
                    newMethodStart);

            File.WriteAllText(
                fullPath,
                source);

            string verification =
                File.ReadAllText(fullPath);

            if (!verification.Contains("V2.5.1 LOCK GUARD") ||
                !verification.Contains("if (pathLocked)") ||
                !verification.Contains("RaidSessionManager.RaidState.Planning"))
            {
                Debug.LogError(
                    "[Siege Sketch] Path V2.5.1 lock guard verification failed.");
                return;
            }

            AssetDatabase.ImportAsset(
                TargetPath,
                ImportAssetOptions.ForceUpdate);

            AssetDatabase.Refresh(
                ImportAssetOptions.ForceUpdate);

            Debug.Log(
                "[Siege Sketch] Path V2.5.1 lock guard installed. " +
                "A validated auto-locked path can no longer be erased by " +
                "the pointer press used to click RAID. Existing GUID preserved.");
        }
    }
}
