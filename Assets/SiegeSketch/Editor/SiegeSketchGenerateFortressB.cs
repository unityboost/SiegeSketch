using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SiegeSketch.Editor
{
    /// <summary>
    /// Generates P0 Fortress B from the validated Fortress A scene.
    ///
    /// Fortress B goal:
    /// - keep the standardized 8 x 14 stage
    /// - keep Max Path Length inherited from A (currently 30)
    /// - wall active
    /// - cannon active
    /// - mine inactive
    ///
    /// Tactical lesson:
    /// the wall is not only an obstacle; while intact, it can also block cannon projectiles.
    /// </summary>
    public static class SiegeSketchGenerateFortressB
    {
        private const string FortressAPath =
            "Assets/SiegeSketch/Scenes/SS_Fortress_A.unity";

        private const string FortressBPath =
            "Assets/SiegeSketch/Scenes/SS_Fortress_B.unity";

        [MenuItem("Siege Sketch/Fortress/002 - Generate Fortress B")]
        public static void Generate()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning(
                    "[Siege Sketch] Stop Play Mode before generating Fortress B.");
                return;
            }

            SceneAsset fortressA =
                AssetDatabase.LoadAssetAtPath<SceneAsset>(FortressAPath);

            if (fortressA == null)
            {
                Debug.LogError(
                    "[Siege Sketch] Fortress A not found at: " +
                    FortressAPath);
                return;
            }

            Scene current =
                SceneManager.GetActiveScene();

            if (current.IsValid() &&
                !string.IsNullOrEmpty(current.path))
            {
                EditorSceneManager.SaveScene(current);
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(FortressBPath) != null)
            {
                AssetDatabase.DeleteAsset(FortressBPath);
            }

            if (!AssetDatabase.CopyAsset(
                    FortressAPath,
                    FortressBPath))
            {
                Debug.LogError(
                    "[Siege Sketch] Could not copy Fortress A to Fortress B.");
                return;
            }

            AssetDatabase.Refresh();

            Scene scene =
                EditorSceneManager.OpenScene(
                    FortressBPath,
                    OpenSceneMode.Single);

            ConfigureFortressB();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log(
                "[Siege Sketch] Fortress B generated successfully. " +
                "Wall ON | Cannon ON | Mine OFF | inherited stage/path standards from Fortress A.");
        }

        private static void ConfigureFortressB()
        {
            Transform start =
                FindSceneObject("StartAnchor");

            Transform chest =
                FindSceneObject("TreasureChest");

            Transform wall =
                FindSceneObject("DestructibleWall");

            Transform cannon =
                FindSceneObject("CannonDefense");

            Transform mine =
                FindSceneObject("MineTrap");

            if (start == null ||
                chest == null ||
                wall == null ||
                cannon == null)
            {
                Debug.LogError(
                    "[Siege Sketch] Fortress B configuration failed: " +
                    "StartAnchor, TreasureChest, DestructibleWall or CannonDefense is missing.");
                return;
            }

            wall.gameObject.SetActive(true);
            cannon.gameObject.SetActive(true);

            if (mine != null)
            {
                mine.gameObject.SetActive(false);
            }

            chest.gameObject.SetActive(true);

            // Wall sits slightly below center and spans the main approach.
            Vector3 wallPos =
                Vector3.Lerp(
                    start.position,
                    chest.position,
                    0.53f);

            wallPos.x = -0.35f;
            wallPos.y = wall.position.y;

            wall.position = wallPos;

            // Cannon is offset to the right and above the wall.
            // The intact wall can absorb shots during the approach.
            cannon.position =
                new Vector3(
                    2.25f,
                    cannon.position.y,
                    wall.position.z + 2.05f);

            // Keep the goal clearly readable above the defense.
            chest.position =
                new Vector3(
                    0.35f,
                    chest.position.y,
                    6.35f);

            Selection.activeGameObject =
                cannon.gameObject;
        }

        private static Transform FindSceneObject(
            string objectName)
        {
            Transform[] transforms =
                Resources.FindObjectsOfTypeAll<Transform>();

            Scene scene =
                SceneManager.GetActiveScene();

            for (int i = 0; i < transforms.Length; i++)
            {
                Transform t =
                    transforms[i];

                if (t == null ||
                    t.name != objectName ||
                    t.gameObject.scene != scene)
                {
                    continue;
                }

                return t;
            }

            return null;
        }
    }
}
