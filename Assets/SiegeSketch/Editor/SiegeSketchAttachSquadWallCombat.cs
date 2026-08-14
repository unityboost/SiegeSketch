using SiegeSketch.Runtime.Squad;
using UnityEditor;
using UnityEngine;

namespace SiegeSketch.Editor
{
    public static class SiegeSketchAttachSquadWallCombat
    {
        [MenuItem("Siege Sketch/Repair/002 - Attach SquadWallCombat")]
        public static void AttachSquadWallCombat()
        {
            GameObject squadObject = GameObject.Find("Squad");

            if (squadObject == null)
            {
                Debug.LogError(
                    "[Siege Sketch] Attach failed: GameObject 'Squad' not found.");
                return;
            }

            SquadController squadController =
                squadObject.GetComponent<SquadController>();

            if (squadController == null)
            {
                Debug.LogError(
                    "[Siege Sketch] Attach failed: SquadController is missing on Squad.",
                    squadObject);
                return;
            }

            SquadWallCombat wallCombat =
                squadObject.GetComponent<SquadWallCombat>();

            if (wallCombat == null)
            {
                wallCombat = Undo.AddComponent<SquadWallCombat>(squadObject);
            }

            SerializedObject serialized =
                new SerializedObject(wallCombat);

            serialized.FindProperty("squadController")
                .objectReferenceValue = squadController;

            serialized.ApplyModifiedPropertiesWithoutUndo();

            wallCombat.RefreshSoldiers();

            EditorUtility.SetDirty(wallCombat);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                squadObject.scene);

            Selection.activeGameObject = squadObject;
            EditorGUIUtility.PingObject(squadObject);

            Debug.Log(
                "[Siege Sketch] SquadWallCombat attached and configured successfully.",
                squadObject);
        }
    }
}
