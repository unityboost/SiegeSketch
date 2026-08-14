using SiegeSketch.Runtime.Core;
using SiegeSketch.Runtime.Path;
using SiegeSketch.Runtime.Squad;
using UnityEditor;
using UnityEngine;

namespace SiegeSketch.Editor
{
    public static class SiegeSketchRepairSquadController
    {
        [MenuItem("Siege Sketch/Repair/001 - Reattach SquadController")]
        public static void ReattachSquadController()
        {
            GameObject squadObject = GameObject.Find("Squad");

            if (squadObject == null)
            {
                Debug.LogError("[Siege Sketch] Repair failed: GameObject 'Squad' not found.");
                return;
            }

            RaidSessionManager sessionManager =
                Object.FindObjectOfType<RaidSessionManager>();

            RaidPathDrawer pathDrawer =
                Object.FindObjectOfType<RaidPathDrawer>();

            if (sessionManager == null)
            {
                Debug.LogError("[Siege Sketch] Repair failed: RaidSessionManager not found.");
                return;
            }

            if (pathDrawer == null)
            {
                Debug.LogError("[Siege Sketch] Repair failed: RaidPathDrawer not found.");
                return;
            }

            int removedMissingScripts =
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(squadObject);

            SquadController controller =
                squadObject.GetComponent<SquadController>();

            if (controller == null)
            {
                controller = Undo.AddComponent<SquadController>(squadObject);
            }

            SerializedObject serialized =
                new SerializedObject(controller);

            serialized.FindProperty("sessionManager")
                .objectReferenceValue = sessionManager;

            serialized.FindProperty("pathDrawer")
                .objectReferenceValue = pathDrawer;

            SerializedProperty soldiersProperty =
                serialized.FindProperty("soldiers");

            soldiersProperty.arraySize = squadObject.transform.childCount;

            for (int i = 0; i < squadObject.transform.childCount; i++)
            {
                soldiersProperty
                    .GetArrayElementAtIndex(i)
                    .objectReferenceValue =
                    squadObject.transform.GetChild(i);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(controller);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                squadObject.scene);

            Selection.activeGameObject = squadObject;
            EditorGUIUtility.PingObject(squadObject);

            Debug.Log(
                $"[Siege Sketch] SquadController repaired successfully. " +
                $"Missing scripts removed: {removedMissingScripts}. " +
                $"Soldiers assigned: {squadObject.transform.childCount}.",
                squadObject);
        }
    }
}
