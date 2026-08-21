using System.IO;
using SiegeSketch.Runtime.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SiegeSketch.Editor
{
    /// <summary>
    /// P0 fortress generator.
    ///
    /// Standard stage footprint:
    /// - width  : 8.0 world units
    /// - length : 14.0 world units
    ///
    /// Graybox obstacle art is normalized to a more compact footprint so the
    /// fixed portrait stage has more tactical room without shrinking soldiers.
    ///
    /// Fortress A:
    /// - one mandatory destructible wall
    /// - cannon disabled
    /// - mine disabled
    /// - chest kept as objective
    ///
    /// The generator works from the currently open validated prototype scene,
    /// creates a SCENE COPY, then edits the copy. The source scene is preserved.
    /// </summary>
    public static class SiegeSketchFortressTestGenerator
    {
        private const string SceneFolder =
            "Assets/SiegeSketch/Scenes";

        private const string FortressAPath =
            SceneFolder + "/SS_Fortress_A.unity";

        private const float StageWidth = 8.0f;
        private const float StageLength = 14.0f;

        [MenuItem("Siege Sketch/Fortress/001 - Generate Fortress A")]
        public static void GenerateFortressA()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning(
                    "[Siege Sketch] Stop Play Mode before generating a fortress.");
                return;
            }

            Scene sourceScene =
                SceneManager.GetActiveScene();

            if (!sourceScene.IsValid() ||
                string.IsNullOrEmpty(sourceScene.path))
            {
                Debug.LogError(
                    "[Siege Sketch] Save the current prototype scene before generating Fortress A.");
                return;
            }

            EditorSceneManager.SaveScene(sourceScene);

            if (!AssetDatabase.IsValidFolder(SceneFolder))
            {
                Directory.CreateDirectory(
                    Path.GetFullPath(SceneFolder));
                AssetDatabase.Refresh();
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(FortressAPath) != null)
            {
                AssetDatabase.DeleteAsset(FortressAPath);
            }

            if (!AssetDatabase.CopyAsset(
                    sourceScene.path,
                    FortressAPath))
            {
                Debug.LogError(
                    "[Siege Sketch] Could not copy the source scene to Fortress A.");
                return;
            }

            AssetDatabase.Refresh();

            Scene fortressScene =
                EditorSceneManager.OpenScene(
                    FortressAPath,
                    OpenSceneMode.Single);

            NormalizeStageFootprint();
            ConfigureFortressA();

            EditorSceneManager.MarkSceneDirty(fortressScene);
            EditorSceneManager.SaveScene(fortressScene);

            Debug.Log(
                "[Siege Sketch] Fortress A generated: " +
                FortressAPath +
                " | Stage 8.0 x 14.0 | compact wall | cannon OFF | mine OFF.");
        }

        private static void NormalizeStageFootprint()
        {
            Transform ground =
                FindSceneObject("Ground");

            if (ground != null)
            {
                ResizeWorldXZ(
                    ground,
                    StageWidth,
                    StageLength);
            }

            Transform wall =
                FindSceneObject("DestructibleWall");

            if (wall != null)
            {
                ResizeWorldXYZ(
                    wall,
                    new Vector3(3.60f, 1.05f, 0.52f));
            }

            Transform cannon =
                FindSceneObject("CannonDefense");

            if (cannon != null)
            {
                cannon.localScale *= 0.82f;
            }

            Transform mine =
                FindSceneObject("MineTrap");

            if (mine != null)
            {
                mine.localScale *= 0.85f;
            }
        }

        private static void ConfigureFortressA()
        {
            Transform wall =
                FindSceneObject("DestructibleWall");

            Transform cannon =
                FindSceneObject("CannonDefense");

            Transform mine =
                FindSceneObject("MineTrap");

            Transform chest =
                FindSceneObject("TreasureChest");

            Transform start =
                FindSceneObject("StartAnchor");

            if (wall != null)
            {
                wall.gameObject.SetActive(true);

                DestructibleWall destructible =
                    wall.GetComponent<DestructibleWall>();

                if (destructible != null)
                {
                    SerializedObject so =
                        new SerializedObject(destructible);

                    SerializedProperty hp =
                        so.FindProperty("maxHealth");

                    if (hp != null)
                    {
                        hp.floatValue = 250f;
                    }

                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            if (cannon != null)
            {
                cannon.gameObject.SetActive(false);
            }

            if (mine != null)
            {
                mine.gameObject.SetActive(false);
            }

            if (chest != null)
            {
                chest.gameObject.SetActive(true);
            }

            if (start != null &&
                chest != null &&
                wall != null)
            {
                Vector3 midpoint =
                    Vector3.Lerp(
                        start.position,
                        chest.position,
                        0.52f);

                midpoint.x = 0f;
                midpoint.y = wall.position.y;

                wall.position = midpoint;
            }

            Selection.activeGameObject =
                wall != null
                    ? wall.gameObject
                    : null;
        }

        private static void ResizeWorldXZ(
            Transform target,
            float desiredWidth,
            float desiredLength)
        {
            Renderer renderer =
                target.GetComponent<Renderer>();

            if (renderer == null)
            {
                renderer =
                    target.GetComponentInChildren<Renderer>();
            }

            if (renderer == null)
            {
                return;
            }

            Vector3 size =
                renderer.bounds.size;

            Vector3 scale =
                target.localScale;

            if (size.x > 0.0001f)
            {
                scale.x *= desiredWidth / size.x;
            }

            if (size.z > 0.0001f)
            {
                scale.z *= desiredLength / size.z;
            }

            target.localScale = scale;
        }

        private static void ResizeWorldXYZ(
            Transform target,
            Vector3 desiredSize)
        {
            Renderer renderer =
                target.GetComponent<Renderer>();

            if (renderer == null)
            {
                renderer =
                    target.GetComponentInChildren<Renderer>();
            }

            if (renderer == null)
            {
                return;
            }

            Vector3 current =
                renderer.bounds.size;

            Vector3 scale =
                target.localScale;

            if (current.x > 0.0001f)
            {
                scale.x *= desiredSize.x / current.x;
            }

            if (current.y > 0.0001f)
            {
                scale.y *= desiredSize.y / current.y;
            }

            if (current.z > 0.0001f)
            {
                scale.z *= desiredSize.z / current.z;
            }

            target.localScale = scale;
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
