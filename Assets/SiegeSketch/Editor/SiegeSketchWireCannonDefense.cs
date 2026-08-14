using SiegeSketch.Runtime.Core;
using SiegeSketch.Runtime.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SiegeSketch.Editor
{
    public static class SiegeSketchWireCannonDefense
    {
        [MenuItem("Siege Sketch/Repair/005 - Wire CannonDefense")]
        public static void WireCannonDefense()
        {
            CannonDefense cannon =
                Object.FindObjectOfType<CannonDefense>();

            RaidSessionManager sessionManager =
                Object.FindObjectOfType<RaidSessionManager>();

            GameObject squadObject =
                GameObject.Find("Squad");

            if (cannon == null)
            {
                Debug.LogError(
                    "[Siege Sketch] Wire failed: CannonDefense not found.");
                return;
            }

            if (sessionManager == null)
            {
                Debug.LogError(
                    "[Siege Sketch] Wire failed: RaidSessionManager not found.");
                return;
            }

            if (squadObject == null)
            {
                Debug.LogError(
                    "[Siege Sketch] Wire failed: Squad not found.");
                return;
            }

            SerializedObject serialized =
                new SerializedObject(cannon);

            serialized.FindProperty("squadRoot")
                .objectReferenceValue = squadObject.transform;

            serialized.FindProperty("sessionManager")
                .objectReferenceValue = sessionManager;

            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(cannon);
            EditorSceneManager.MarkSceneDirty(cannon.gameObject.scene);

            Selection.activeGameObject = cannon.gameObject;
            EditorGUIUtility.PingObject(cannon.gameObject);

            Debug.Log(
                "[Siege Sketch] CannonDefense wired successfully.",
                cannon);
        }
    }
}
