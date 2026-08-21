using SiegeSketch.Runtime.Core;
using SiegeSketch.Runtime.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SiegeSketch.Editor
{
    public static class SiegeSketchAttachRaidTimer
    {
        [MenuItem("Siege Sketch/Repair/022 - Attach Raid Timer 45s")]
        public static void Attach()
        {
            RaidSessionManager sessionManager =
                Object.FindObjectOfType<RaidSessionManager>();

            if (sessionManager == null)
            {
                Debug.LogError(
                    "[Siege Sketch] RaidSessionManager not found.");
                return;
            }

            RaidTimer timer =
                sessionManager.GetComponent<RaidTimer>();

            if (timer == null)
            {
                timer =
                    sessionManager.gameObject.AddComponent<RaidTimer>();
            }

            SerializedObject serialized =
                new SerializedObject(timer);

            SerializedProperty sessionProperty =
                serialized.FindProperty("sessionManager");

            SerializedProperty limitProperty =
                serialized.FindProperty("timeLimit");

            if (sessionProperty == null || limitProperty == null)
            {
                Debug.LogError(
                    "[Siege Sketch] RaidTimer serialized fields could not be found.");
                return;
            }

            sessionProperty.objectReferenceValue =
                sessionManager;

            limitProperty.floatValue = 45f;

            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(timer);

            EditorSceneManager.MarkSceneDirty(
                SceneManager.GetActiveScene());

            Selection.activeGameObject =
                sessionManager.gameObject;

            Debug.Log(
                "[Siege Sketch] RaidTimer attached and wired. " +
                "Time limit = 45 seconds. Timeout -> FinishRaid(false).");
        }
    }
}
