using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SiegeSketch.Editor
{
    /// <summary>
    /// Generates P0 Fortress C from validated Fortress B.
    ///
    /// Fortress C = first combined tactical layout:
    /// - destructible wall active
    /// - cannon active
    /// - mine active
    /// - fixed stage and path-budget standards inherited from B
    ///
    /// Intended player choices:
    /// - left detour: shorter/safer from cannon, but mine threatens the route
    /// - center: break through the wall
    /// - right detour: avoids the mine, but is more exposed to the cannon
    /// </summary>
    public static class SiegeSketchGenerateFortressC
    {
        private const string FortressBPath =
            "Assets/SiegeSketch/Scenes/SS_Fortress_B.unity";

        private const string FortressCPath =
            "Assets/SiegeSketch/Scenes/SS_Fortress_C.unity";

        [MenuItem("Siege Sketch/Fortress/003 - Generate Fortress C")]
        public static void Generate()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning(
                    "[Siege Sketch] Stop Play Mode before generating Fortress C.");
                return;
            }

            SceneAsset fortressB =
                AssetDatabase.LoadAssetAtPath<SceneAsset>(FortressBPath);

            if (fortressB == null)
            {
                Debug.LogError(
                    "[Siege Sketch] Fortress B not found at: " +
                    FortressBPath);
                return;
            }

            Scene current =
                SceneManager.GetActiveScene();

            if (current.IsValid() &&
                !string.IsNullOrEmpty(current.path))
            {
                EditorSceneManager.SaveScene(current);
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(FortressCPath) != null)
            {
                AssetDatabase.DeleteAsset(FortressCPath);
            }

            if (!AssetDatabase.CopyAsset(
                    FortressBPath,
                    FortressCPath))
            {
                Debug.LogError(
                    "[Siege Sketch] Could not copy Fortress B to Fortress C.");
                return;
            }

            AssetDatabase.Refresh();

            Scene scene =
                EditorSceneManager.OpenScene(
                    FortressCPath,
                    OpenSceneMode.Single);

            ConfigureFortressC();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log(
                "[Siege Sketch] Fortress C generated successfully. " +
                "Wall ON | Cannon ON | Mine ON | three tactical route concepts.");
        }

        private static void ConfigureFortressC()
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
                cannon == null ||
                mine == null)
            {
                Debug.LogError(
                    "[Siege Sketch] Fortress C configuration failed: " +
                    "StartAnchor, TreasureChest, DestructibleWall, " +
                    "CannonDefense or MineTrap is missing.");
                return;
            }

            wall.gameObject.SetActive(true);
            cannon.gameObject.SetActive(true);
            mine.gameObject.SetActive(true);
            chest.gameObject.SetActive(true);

            // Central wall: the direct route must either fight through it
            // or deliberately choose one of the side approaches.
            Vector3 wallPos =
                Vector3.Lerp(
                    start.position,
                    chest.position,
                    0.50f);

            wallPos.x = 0f;
            wallPos.y = wall.position.y;
            wall.position = wallPos;

            wall.rotation =
                Quaternion.Euler(
                    0f,
                    -4f,
                    0f);

            // Right-side cannon: punishes the wide/right detour.
            cannon.position =
                new Vector3(
                    2.25f,
                    cannon.position.y,
                    wall.position.z + 2.15f);

            // Left-side mine: punishes the opposite detour.
            // Its visual warning remains readable, so the danger is learnable.
            mine.position =
                new Vector3(
                    -2.05f,
                    mine.position.y,
                    wall.position.z + 1.65f);

            // Objective remains centered and clearly readable.
            chest.position =
                new Vector3(
                    0f,
                    chest.position.y,
                    6.35f);

            Selection.activeGameObject =
                mine.gameObject;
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
