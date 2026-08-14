using SiegeSketch.Runtime.Squad;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SiegeSketch.Editor
{
    public static class SiegeSketchRebuildSquadWallCombat
    {
        [MenuItem("Siege Sketch/Repair/003 - Rebuild SquadWallCombat")]
        public static void RebuildSquadWallCombat()
        {
            GameObject squadObject = GameObject.Find("Squad");

            if (squadObject == null)
            {
                Debug.LogError(
                    "[Siege Sketch] Rebuild failed: GameObject 'Squad' not found.");
                return;
            }

            SquadController squadController =
                squadObject.GetComponent<SquadController>();

            if (squadController == null)
            {
                Debug.LogError(
                    "[Siege Sketch] Rebuild failed: SquadController is missing on Squad.",
                    squadObject);
                return;
            }

            SquadWallCombat oldCombat =
                squadObject.GetComponent<SquadWallCombat>();

            if (oldCombat != null)
            {
                Undo.DestroyObjectImmediate(oldCombat);
            }

            SquadWallCombat newCombat =
                Undo.AddComponent<SquadWallCombat>(squadObject);

            SerializedObject serialized =
                new SerializedObject(newCombat);

            SerializedProperty controllerProperty =
                serialized.FindProperty("squadController");

            if (controllerProperty == null)
            {
                Debug.LogError(
                    "[Siege Sketch] Rebuild failed: serialized field 'squadController' not found.",
                    newCombat);
                return;
            }

            controllerProperty.objectReferenceValue = squadController;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            newCombat.RefreshSoldiers();

            EditorUtility.SetDirty(newCombat);
            EditorUtility.SetDirty(squadObject);
            EditorSceneManager.MarkSceneDirty(squadObject.scene);

            Selection.activeGameObject = squadObject;
            EditorGUIUtility.PingObject(squadObject);

            Debug.Log(
                "[Siege Sketch] SquadWallCombat rebuilt and linked to the current SquadController.",
                squadObject);
        }
    }
}
