using System.Collections.Generic;
using SiegeSketch.Runtime.Core;
using SiegeSketch.Runtime.Gameplay;
using SiegeSketch.Runtime.Path;
using SiegeSketch.Runtime.Squad;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SiegeSketch.Editor
{
    /// <summary>
    /// Generates the first P0-A graybox scene for Siege Sketch.
    /// Scope: camera + ground + start anchor + 24 soldiers + chest
    /// + path drawer + RAID/RETRY UI.
    /// No walls, cannon, mines or meta systems yet.
    /// </summary>
    public static class SiegeSketchPrototypeBuilder
    {
        private const string ScenePath =
            "Assets/SiegeSketch/Scenes/SS_Prototype_01.unity";

        private const string MaterialFolder =
            "Assets/SiegeSketch/Materials";

        [MenuItem("Siege Sketch/Prototype/002 - Build P0-A Graybox Scene")]
        public static void BuildPrototypeScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            EnsureFolder("Assets/SiegeSketch", "Scenes");
            EnsureFolder("Assets/SiegeSketch", "Materials");

            Scene scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene,
                NewSceneMode.Single);

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

            Material groundMaterial = GetOrCreateMaterial(
                "M_Graybox_Ground",
                new Color(0.20f, 0.24f, 0.28f, 1f));

            Material startMaterial = GetOrCreateMaterial(
                "M_Graybox_Start",
                new Color(0.15f, 0.65f, 0.95f, 1f));

            Material soldierMaterial = GetOrCreateMaterial(
                "M_Graybox_Soldier",
                new Color(0.18f, 0.55f, 0.95f, 1f));

            Material chestMaterial = GetOrCreateMaterial(
                "M_Graybox_Chest",
                new Color(1.00f, 0.62f, 0.10f, 1f));

            Material wallMaterial = GetOrCreateMaterial(
                "M_Graybox_Wall",
                new Color(0.62f, 0.32f, 0.20f, 1f));

            Material lineMaterial = GetOrCreateUnlitMaterial(
                "M_PathPreview",
                new Color(0.15f, 0.95f, 1.00f, 1f));

            GameObject root = new GameObject("SS_Prototype_01");

            Transform environmentRoot =
                CreateChild(root.transform, "Environment");

            Transform gameplayRoot =
                CreateChild(root.transform, "Gameplay");

            Transform uiRoot =
                CreateChild(root.transform, "UI");

            CreateLighting(root.transform);

            Camera gameplayCamera = CreateCamera(root.transform);

            GameObject ground = CreateGround(
                environmentRoot,
                groundMaterial);

            Transform startAnchor = CreateStartAnchor(
                environmentRoot,
                startMaterial);

            GameObject chestRoot = CreateChest(
                environmentRoot,
                chestMaterial);

            CreateDestructibleWall(
                environmentRoot,
                wallMaterial);

            RaidSessionManager sessionManager =
                CreateSessionManager(gameplayRoot);

            RaidPathDrawer pathDrawer = CreatePathDrawer(
                gameplayRoot,
                gameplayCamera,
                startAnchor,
                sessionManager,
                lineMaterial);

            SquadController squadController = CreateSquad(
                gameplayRoot,
                sessionManager,
                pathDrawer,
                soldierMaterial);

            ConfigureTreasureChest(
                chestRoot,
                sessionManager,
                squadController.transform);

            PrototypeRaidControls controls =
                CreateRaidControls(
                    gameplayRoot,
                    sessionManager);

            CreateUI(
                uiRoot,
                controls);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight =
                new Color(0.55f, 0.58f, 0.62f, 1f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            AddSceneToBuildSettings(ScenePath);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeGameObject = root;
            EditorGUIUtility.PingObject(root);

            Debug.Log(
                "[Siege Sketch] P0-A graybox generated successfully. " +
                "Open Game view, press Play, draw from the blue start zone, " +
                "then press RAID.");
        }

        private static Camera CreateCamera(Transform parent)
        {
            GameObject go = new GameObject("GameplayCamera");
            go.transform.SetParent(parent);

            Camera camera = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();

            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor =
                new Color(0.075f, 0.09f, 0.11f, 1f);

            camera.fieldOfView = 43f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;

            go.transform.position =
                new Vector3(0f, 15.5f, -15.5f);

            LookAt(
                go.transform,
                new Vector3(0f, 0f, 0.25f));

            go.tag = "MainCamera";

            return camera;
        }

        private static void CreateLighting(Transform parent)
        {
            GameObject lightGo = new GameObject("DirectionalLight");
            lightGo.transform.SetParent(parent);

            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            light.shadows = LightShadows.Soft;

            lightGo.transform.rotation =
                Quaternion.Euler(48f, -32f, 0f);
        }

        private static GameObject CreateGround(
            Transform parent,
            Material material)
        {
            GameObject ground =
                GameObject.CreatePrimitive(PrimitiveType.Cube);

            ground.name = "Ground";
            ground.transform.SetParent(parent);

            ground.transform.position =
                new Vector3(0f, -0.10f, 0f);

            ground.transform.localScale =
                new Vector3(10f, 0.20f, 18f);

            ground.GetComponent<MeshRenderer>().sharedMaterial =
                material;

            return ground;
        }

        private static Transform CreateStartAnchor(
            Transform parent,
            Material material)
        {
            GameObject anchor = new GameObject("StartAnchor");
            anchor.transform.SetParent(parent);
            anchor.transform.position =
                new Vector3(0f, 0f, -6.9f);

            GameObject pad =
                GameObject.CreatePrimitive(PrimitiveType.Cylinder);

            pad.name = "StartZone_Visual";
            pad.transform.SetParent(anchor.transform);
            pad.transform.localPosition =
                new Vector3(0f, 0.035f, 0f);

            pad.transform.localScale =
                new Vector3(2.6f, 0.035f, 2.6f);

            RemoveCollider(pad);

            pad.GetComponent<MeshRenderer>().sharedMaterial =
                material;

            return anchor.transform;
        }

        private static GameObject CreateChest(
            Transform parent,
            Material material)
        {
            GameObject chestRoot = new GameObject("TreasureChest");
            chestRoot.transform.SetParent(parent);
            chestRoot.transform.position =
                new Vector3(0f, 0f, 7.15f);

            GameObject body =
                GameObject.CreatePrimitive(PrimitiveType.Cube);

            body.name = "Body";
            body.transform.SetParent(chestRoot.transform);
            body.transform.localPosition =
                new Vector3(0f, 0.38f, 0f);

            body.transform.localScale =
                new Vector3(1.45f, 0.70f, 1.00f);

            RemoveCollider(body);

            body.GetComponent<MeshRenderer>().sharedMaterial =
                material;

            GameObject lid =
                GameObject.CreatePrimitive(PrimitiveType.Cube);

            lid.name = "Lid";
            lid.transform.SetParent(chestRoot.transform);
            lid.transform.localPosition =
                new Vector3(0f, 0.84f, -0.03f);

            lid.transform.localScale =
                new Vector3(1.55f, 0.24f, 1.08f);

            lid.transform.localRotation =
                Quaternion.Euler(-8f, 0f, 0f);

            RemoveCollider(lid);

            lid.GetComponent<MeshRenderer>().sharedMaterial =
                material;

            return chestRoot;
        }

        private static void ConfigureTreasureChest(
            GameObject chestRoot,
            RaidSessionManager sessionManager,
            Transform squadRoot)
        {
            TreasureChest chest =
                chestRoot.GetComponent<TreasureChest>();

            if (chest == null)
            {
                chest = chestRoot.AddComponent<TreasureChest>();
            }

            SerializedObject serialized =
                new SerializedObject(chest);

            serialized.FindProperty("sessionManager")
                .objectReferenceValue = sessionManager;

            serialized.FindProperty("squadRoot")
                .objectReferenceValue = squadRoot;

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject CreateDestructibleWall(
            Transform parent,
            Material material)
        {
            GameObject wall =
                GameObject.CreatePrimitive(PrimitiveType.Cube);

            wall.name = "DestructibleWall";
            wall.transform.SetParent(parent);

            // Central P0-B test wall.
            // Wide enough to be an obvious obstacle, but with space to route around it.
            wall.transform.position =
                new Vector3(0f, 0.65f, 0.4f);

            wall.transform.localScale =
                new Vector3(4.6f, 1.3f, 0.65f);

            wall.GetComponent<MeshRenderer>().sharedMaterial =
                material;

            // Keep the BoxCollider generated by the Cube.
            // It will be used by the blocking/obstacle detection step.
            wall.AddComponent<DestructibleWall>();

            return wall;
        }

        private static RaidSessionManager CreateSessionManager(
            Transform parent)
        {
            GameObject go = new GameObject("RaidSessionManager");
            go.transform.SetParent(parent);

            return go.AddComponent<RaidSessionManager>();
        }

        private static PrototypeRaidControls CreateRaidControls(
            Transform parent,
            RaidSessionManager sessionManager)
        {
            GameObject go =
                new GameObject("PrototypeRaidControls");

            go.transform.SetParent(parent);

            PrototypeRaidControls controls =
                go.AddComponent<PrototypeRaidControls>();

            SerializedObject serialized =
                new SerializedObject(controls);

            serialized.FindProperty("sessionManager")
                .objectReferenceValue = sessionManager;

            serialized.ApplyModifiedPropertiesWithoutUndo();

            return controls;
        }

        private static RaidPathDrawer CreatePathDrawer(
            Transform parent,
            Camera gameplayCamera,
            Transform startAnchor,
            RaidSessionManager sessionManager,
            Material lineMaterial)
        {
            GameObject go = new GameObject("RaidPathDrawer");
            go.transform.SetParent(parent);

            LineRenderer line =
                go.AddComponent<LineRenderer>();

            line.sharedMaterial = lineMaterial;
            line.shadowCastingMode =
                ShadowCastingMode.Off;

            line.receiveShadows = false;
            line.textureMode =
                LineTextureMode.Stretch;

            RaidPathDrawer drawer =
                go.AddComponent<RaidPathDrawer>();

            SerializedObject serialized =
                new SerializedObject(drawer);

            serialized.FindProperty("gameplayCamera")
                .objectReferenceValue = gameplayCamera;

            serialized.FindProperty("startAnchor")
                .objectReferenceValue = startAnchor;

            serialized.FindProperty("sessionManager")
                .objectReferenceValue = sessionManager;

            serialized.ApplyModifiedPropertiesWithoutUndo();

            return drawer;
        }

        private static SquadController CreateSquad(
            Transform parent,
            RaidSessionManager sessionManager,
            RaidPathDrawer pathDrawer,
            Material soldierMaterial)
        {
            GameObject squadGo = new GameObject("Squad");
            squadGo.transform.SetParent(parent);

            List<Transform> soldiers =
                new List<Transform>();

            const int soldierCount = 24;
            const int columns = 5;

            float spacingX = 0.46f;
            float spacingZ = 0.46f;

            for (int i = 0; i < soldierCount; i++)
            {
                int row = i / columns;
                int column = i % columns;

                float centeredColumn =
                    column - (columns - 1) * 0.5f;

                GameObject soldier =
                    GameObject.CreatePrimitive(
                        PrimitiveType.Capsule);

                soldier.name = $"Soldier_{i + 1:00}";
                soldier.transform.SetParent(
                    squadGo.transform);

                soldier.transform.position =
                    new Vector3(
                        centeredColumn * spacingX,
                        0.42f,
                        -7.25f - row * spacingZ);

                soldier.transform.localScale =
                    new Vector3(0.34f, 0.42f, 0.34f);

                RemoveCollider(soldier);

                soldier.GetComponent<MeshRenderer>()
                    .sharedMaterial = soldierMaterial;

                soldier.AddComponent<SoldierAgent>();

                soldiers.Add(soldier.transform);
            }

            SquadController squad =
                squadGo.AddComponent<SquadController>();

            SerializedObject serialized =
                new SerializedObject(squad);

            serialized.FindProperty("sessionManager")
                .objectReferenceValue = sessionManager;

            serialized.FindProperty("pathDrawer")
                .objectReferenceValue = pathDrawer;

            SerializedProperty soldiersProperty =
                serialized.FindProperty("soldiers");

            soldiersProperty.arraySize = soldiers.Count;

            for (int i = 0; i < soldiers.Count; i++)
            {
                soldiersProperty
                    .GetArrayElementAtIndex(i)
                    .objectReferenceValue = soldiers[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();

            return squad;
        }

        private static void CreateUI(
            Transform parent,
            PrototypeRaidControls controls)
        {
            GameObject canvasGo = new GameObject(
                "Canvas",
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));

            canvasGo.transform.SetParent(parent);

            Canvas canvas =
                canvasGo.GetComponent<Canvas>();

            canvas.renderMode =
                RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler =
                canvasGo.GetComponent<CanvasScaler>();

            scaler.uiScaleMode =
                CanvasScaler.ScaleMode.ScaleWithScreenSize;

            scaler.referenceResolution =
                new Vector2(1080f, 1920f);

            scaler.matchWidthOrHeight = 0.5f;

            CreateText(
                canvasGo.transform,
                "Title",
                "DRAW YOUR RAID",
                new Vector2(0f, -115f),
                new Vector2(850f, 120f),
                54,
                TextAnchor.MiddleCenter);

            CreateText(
                canvasGo.transform,
                "Hint",
                "Draw from the blue zone, then launch the raid.",
                new Vector2(0f, -210f),
                new Vector2(900f, 90f),
                30,
                TextAnchor.MiddleCenter);

            Button retryButton = CreateButton(
                canvasGo.transform,
                "RetryButton",
                "RETRY",
                new Vector2(-225f, 135f));

            Button raidButton = CreateButton(
                canvasGo.transform,
                "RaidButton",
                "RAID",
                new Vector2(225f, 135f));

            UnityEventTools.AddPersistentListener(
                retryButton.onClick,
                controls.Retry);

            UnityEventTools.AddPersistentListener(
                raidButton.onClick,
                controls.LaunchRaid);

            GameObject eventSystemGo = new GameObject(
                "EventSystem",
                typeof(EventSystem),
                typeof(InputSystemUIInputModule));

            eventSystemGo.transform.SetParent(parent);
        }

        private static Text CreateText(
            Transform parent,
            string name,
            string content,
            Vector2 anchoredPosition,
            Vector2 size,
            int fontSize,
            TextAnchor alignment)
        {
            GameObject go = new GameObject(
                name,
                typeof(RectTransform),
                typeof(Text));

            go.transform.SetParent(parent, false);

            RectTransform rect =
                go.GetComponent<RectTransform>();

            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            Text text = go.GetComponent<Text>();
            text.text = content;
            text.font =
                Resources.GetBuiltinResource<Font>(
                    "LegacyRuntime.ttf");

            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.alignment = alignment;
            text.color = Color.white;

            Outline outline = go.AddComponent<Outline>();
            outline.effectColor =
                new Color(0f, 0f, 0f, 0.65f);

            outline.effectDistance =
                new Vector2(2f, -2f);

            return text;
        }

        private static Button CreateButton(
            Transform parent,
            string name,
            string label,
            Vector2 anchoredPosition)
        {
            GameObject go = new GameObject(
                name,
                typeof(RectTransform),
                typeof(Image),
                typeof(Button));

            go.transform.SetParent(parent, false);

            RectTransform rect =
                go.GetComponent<RectTransform>();

            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = new Vector2(360f, 130f);

            Image image = go.GetComponent<Image>();
            image.color =
                new Color(0.10f, 0.58f, 0.92f, 0.96f);

            Button button = go.GetComponent<Button>();

            ColorBlock colors = button.colors;
            colors.highlightedColor =
                new Color(0.18f, 0.70f, 1f, 1f);

            colors.pressedColor =
                new Color(0.06f, 0.42f, 0.75f, 1f);

            button.colors = colors;

            GameObject labelGo = new GameObject(
                "Label",
                typeof(RectTransform),
                typeof(Text));

            labelGo.transform.SetParent(
                go.transform,
                false);

            RectTransform labelRect =
                labelGo.GetComponent<RectTransform>();

            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            Text text = labelGo.GetComponent<Text>();
            text.text = label;
            text.font =
                Resources.GetBuiltinResource<Font>(
                    "LegacyRuntime.ttf");

            text.fontSize = 42;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;

            return button;
        }

        private static Material GetOrCreateMaterial(
            string assetName,
            Color color)
        {
            string path =
                $"{MaterialFolder}/{assetName}.mat";

            Material material =
                AssetDatabase.LoadAssetAtPath<Material>(
                    path);

            if (material != null)
            {
                return material;
            }

            Shader shader =
                Shader.Find(
                    "Universal Render Pipeline/Lit");

            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            material = new Material(shader)
            {
                name = assetName
            };

            SetMaterialColor(material, color);

            AssetDatabase.CreateAsset(material, path);

            return material;
        }

        private static Material GetOrCreateUnlitMaterial(
            string assetName,
            Color color)
        {
            string path =
                $"{MaterialFolder}/{assetName}.mat";

            Material material =
                AssetDatabase.LoadAssetAtPath<Material>(
                    path);

            if (material != null)
            {
                return material;
            }

            Shader shader =
                Shader.Find(
                    "Universal Render Pipeline/Unlit");

            if (shader == null)
            {
                shader = Shader.Find(
                    "Unlit/Color");
            }

            material = new Material(shader)
            {
                name = assetName
            };

            SetMaterialColor(material, color);

            AssetDatabase.CreateAsset(material, path);

            return material;
        }

        private static void SetMaterialColor(
            Material material,
            Color color)
        {
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }

            material.color = color;
        }

        private static Transform CreateChild(
            Transform parent,
            string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);

            return go.transform;
        }

        private static void LookAt(
            Transform transform,
            Vector3 target)
        {
            Vector3 direction =
                target - transform.position;

            transform.rotation =
                Quaternion.LookRotation(
                    direction.normalized,
                    Vector3.up);
        }

        private static void RemoveCollider(
            GameObject go)
        {
            Collider collider =
                go.GetComponent<Collider>();

            if (collider != null)
            {
                Object.DestroyImmediate(collider);
            }
        }

        private static void EnsureFolder(
            string parent,
            string child)
        {
            string path = $"{parent}/{child}";

            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(
                    parent,
                    child);
            }
        }

        private static void AddSceneToBuildSettings(
            string scenePath)
        {
            List<EditorBuildSettingsScene> scenes =
                new List<EditorBuildSettingsScene>(
                    EditorBuildSettings.scenes);

            foreach (EditorBuildSettingsScene scene in scenes)
            {
                if (scene.path == scenePath)
                {
                    scene.enabled = true;
                    EditorBuildSettings.scenes =
                        scenes.ToArray();

                    return;
                }
            }

            scenes.Add(
                new EditorBuildSettingsScene(
                    scenePath,
                    true));

            EditorBuildSettings.scenes =
                scenes.ToArray();
        }
    }
}
