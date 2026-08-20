using SiegeSketch.Runtime.Squad;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SiegeSketch.Editor
{
    public static class SiegeSketchRebuildSoldierAgents
    {
        [MenuItem("Siege Sketch/Repair/007 - Rebuild SoldierAgents")]
        public static void RebuildSoldierAgents()
        {
            GameObject squadObject = GameObject.Find("Squad");

            if (squadObject == null)
            {
                Debug.LogError(
                    "[Siege Sketch] Rebuild failed: GameObject 'Squad' not found.");
                return;
            }

            int rebuilt = 0;

            for (int i = 0; i < squadObject.transform.childCount; i++)
            {
                GameObject soldierObject =
                    squadObject.transform.GetChild(i).gameObject;

                SoldierAgent oldAgent =
                    soldierObject.GetComponent<SoldierAgent>();

                if (oldAgent != null)
                {
                    Undo.DestroyObjectImmediate(oldAgent);
                }

                SoldierAgent newAgent =
                    Undo.AddComponent<SoldierAgent>(soldierObject);

                SerializedObject serialized =
                    new SerializedObject(newAgent);

                SerializedProperty maxHealth =
                    serialized.FindProperty("maxHealth");

                SerializedProperty attackDamage =
                    serialized.FindProperty("attackDamage");

                SerializedProperty attackInterval =
                    serialized.FindProperty("attackInterval");

                SerializedProperty attackRange =
                    serialized.FindProperty("attackRange");

                if (maxHealth == null)
                {
                    Debug.LogError(
                        "[Siege Sketch] Rebuild stopped: the compiled SoldierAgent " +
                        "does not contain 'maxHealth'. Re-run the health patch first.",
                        newAgent);
                    return;
                }

                maxHealth.floatValue = 100f;

                if (attackDamage != null)
                    attackDamage.floatValue = 20f;

                if (attackInterval != null)
                    attackInterval.floatValue = 0.5f;

                if (attackRange != null)
                    attackRange.floatValue = 0.65f;

                serialized.ApplyModifiedPropertiesWithoutUndo();

                EditorUtility.SetDirty(newAgent);
                rebuilt++;
            }

            SquadWallCombat wallCombat =
                squadObject.GetComponent<SquadWallCombat>();

            if (wallCombat != null)
            {
                wallCombat.RefreshSoldiers();
                EditorUtility.SetDirty(wallCombat);
            }

            EditorUtility.SetDirty(squadObject);
            EditorSceneManager.MarkSceneDirty(squadObject.scene);

            Selection.activeGameObject =
                squadObject.transform.childCount > 0
                    ? squadObject.transform.GetChild(0).gameObject
                    : squadObject;

            Debug.Log(
                $"[Siege Sketch] SoldierAgents rebuilt successfully: {rebuilt}. " +
                "Expected values: HP 100, Damage 20, Interval 0.5, Range 0.65.",
                squadObject);
        }
    }
}
