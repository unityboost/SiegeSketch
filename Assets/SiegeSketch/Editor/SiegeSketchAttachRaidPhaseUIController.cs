using SiegeSketch.Runtime.Core;
using SiegeSketch.Runtime.Feedback;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SiegeSketch.Editor
{
    public static class SiegeSketchAttachRaidPhaseUIController
    {
        [MenuItem("Siege Sketch/Repair/030 - Result UI Cleanup V1.2")]
        public static void Attach()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning(
                    "[Siege Sketch] Stop Play Mode before applying Result UI Cleanup V1.2.");
                return;
            }

            RaidSessionManager sessionManager =
                Object.FindObjectOfType<RaidSessionManager>();

            Canvas canvas =
                Object.FindObjectOfType<Canvas>();

            if (sessionManager == null || canvas == null)
            {
                Debug.LogError(
                    "[Siege Sketch] RaidSessionManager and/or Canvas not found.");
                return;
            }

            GameObject host =
                FindDirectOrDeepChild(
                    canvas.transform,
                    "RaidPhaseUIController");

            if (host == null)
            {
                host = new GameObject("RaidPhaseUIController");
                host.transform.SetParent(canvas.transform, false);
            }

            RaidPhaseUIController controller =
                host.GetComponent<RaidPhaseUIController>();

            if (controller == null)
            {
                controller =
                    host.AddComponent<RaidPhaseUIController>();
            }

            GameObject title =
                FindDirectOrDeepChild(canvas.transform, "Title");

            GameObject hint =
                FindDirectOrDeepChild(canvas.transform, "Hint");

            GameObject retry =
                FindDirectOrDeepChild(canvas.transform, "RetryButton");

            GameObject raid =
                FindDirectOrDeepChild(canvas.transform, "RaidButton");

            GameObject hud =
                FindDirectOrDeepChild(canvas.transform, "RaidPrototypeHUD");

            SerializedObject serialized =
                new SerializedObject(controller);

            serialized.FindProperty("sessionManager").objectReferenceValue =
                sessionManager;

            serialized.FindProperty("titleObject").objectReferenceValue =
                title;

            serialized.FindProperty("hintObject").objectReferenceValue =
                hint;

            serialized.FindProperty("retryButtonObject").objectReferenceValue =
                retry;

            serialized.FindProperty("raidButtonObject").objectReferenceValue =
                raid;

            serialized.FindProperty("prototypeHudRoot").objectReferenceValue =
                hud;

            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(controller);
            EditorSceneManager.MarkSceneDirty(
                SceneManager.GetActiveScene());

            Selection.activeGameObject = host;

            Debug.Log(
                "[Siege Sketch] Result UI Cleanup V1.2 installed. " +
                "Planning title/hint/buttons hide during Raid and Result; " +
                "RaidPrototypeHUD hides on Result; Result panel remains independent.");
        }

        private static GameObject FindDirectOrDeepChild(
            Transform root,
            string objectName)
        {
            if (root == null)
            {
                return null;
            }

            if (root.name == objectName)
            {
                return root.gameObject;
            }

            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);

                if (child.name == objectName)
                {
                    return child.gameObject;
                }

                GameObject nested =
                    FindDirectOrDeepChild(child, objectName);

                if (nested != null)
                {
                    return nested;
                }
            }

            return null;
        }
    }
}
