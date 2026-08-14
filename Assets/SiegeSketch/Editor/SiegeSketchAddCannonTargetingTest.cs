using SiegeSketch.Runtime.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SiegeSketch.Editor
{
    public static class SiegeSketchAddCannonTargetingTest
    {
        [MenuItem("Siege Sketch/Prototype/003 - Add Cannon Targeting Test")]
        public static void AddCannonTargetingTest()
        {
            GameObject environment =
                GameObject.Find("Environment");

            GameObject squad =
                GameObject.Find("Squad");

            if (environment == null)
            {
                Debug.LogError(
                    "[Siege Sketch] Cannot add cannon: Environment not found.");
                return;
            }

            if (squad == null)
            {
                Debug.LogError(
                    "[Siege Sketch] Cannot add cannon: Squad not found.");
                return;
            }

            GameObject existing =
                GameObject.Find("CannonDefense");

            if (existing != null)
            {
                Object.DestroyImmediate(existing);
            }

            GameObject cannonRoot =
                new GameObject("CannonDefense");

            cannonRoot.transform.SetParent(environment.transform);
            cannonRoot.transform.position =
                new Vector3(2.65f, 0f, 3.0f);

            GameObject baseObject =
                GameObject.CreatePrimitive(PrimitiveType.Cylinder);

            baseObject.name = "Base";
            baseObject.transform.SetParent(cannonRoot.transform);
            baseObject.transform.localPosition =
                new Vector3(0f, 0.30f, 0f);
            baseObject.transform.localScale =
                new Vector3(0.85f, 0.30f, 0.85f);

            GameObject turret =
                GameObject.CreatePrimitive(PrimitiveType.Cube);

            turret.name = "Turret";
            turret.transform.SetParent(cannonRoot.transform);
            turret.transform.localPosition =
                new Vector3(0f, 0.72f, 0f);
            turret.transform.localScale =
                new Vector3(0.70f, 0.42f, 0.70f);

            GameObject barrel =
                GameObject.CreatePrimitive(PrimitiveType.Cube);

            barrel.name = "Barrel";
            barrel.transform.SetParent(cannonRoot.transform);
            barrel.transform.localPosition =
                new Vector3(0f, 0.72f, -0.60f);
            barrel.transform.localScale =
                new Vector3(0.24f, 0.24f, 1.0f);

            CannonDefense cannon =
                cannonRoot.AddComponent<CannonDefense>();

            SerializedObject serialized =
                new SerializedObject(cannon);

            serialized.FindProperty("squadRoot")
                .objectReferenceValue = squad.transform;

            serialized.FindProperty("logTargetChanges")
                .boolValue = true;

            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(cannonRoot);
            EditorSceneManager.MarkSceneDirty(cannonRoot.scene);

            Selection.activeGameObject = cannonRoot;
            EditorGUIUtility.PingObject(cannonRoot);

            Debug.Log(
                "[Siege Sketch] Cannon targeting test added. " +
                "Range = 4.5. Target logging enabled.",
                cannonRoot);
        }
    }
}
