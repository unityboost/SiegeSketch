using SiegeSketch.Runtime.Core;
using SiegeSketch.Runtime.Squad;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SiegeSketch.Editor
{
    public static class SiegeSketchAttachSquadDefeatMonitor
    {
        [MenuItem("Siege Sketch/Repair/018 - Attach Squad Defeat Monitor")]
        public static void Attach()
        {
            SquadController squadController =
                Object.FindObjectOfType<SquadController>();

            RaidSessionManager sessionManager =
                Object.FindObjectOfType<RaidSessionManager>();

            if (squadController == null || sessionManager == null)
            {
                Debug.LogError(
                    "[Siege Sketch] SquadController and/or RaidSessionManager not found.");
                return;
            }

            GameObject squadObject =
                squadController.gameObject;

            SquadDefeatMonitor monitor =
                squadObject.GetComponent<SquadDefeatMonitor>();

            if (monitor == null)
            {
                monitor =
                    squadObject.AddComponent<SquadDefeatMonitor>();
            }

            SerializedObject serialized =
                new SerializedObject(monitor);

            serialized.FindProperty("sessionManager").objectReferenceValue =
                sessionManager;

            serialized.FindProperty("squadRoot").objectReferenceValue =
                squadObject.transform;

            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(monitor);
            EditorSceneManager.MarkSceneDirty(
                SceneManager.GetActiveScene());

            Selection.activeGameObject = squadObject;

            Debug.Log(
                "[Siege Sketch] SquadDefeatMonitor attached and wired. " +
                "Rule active: 0 living soldiers during Raid -> FinishRaid(false).");
        }
    }
}
