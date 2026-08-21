using SiegeSketch.Runtime.Core;
using SiegeSketch.Runtime.Feedback;
using SiegeSketch.Runtime.Gameplay;
using SiegeSketch.Runtime.Path;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SiegeSketch.Editor
{
    public static class SiegeSketchCreateRaidPrototypeHUD
    {
        [MenuItem("Siege Sketch/Repair/024 - Create Timer + Path HUD")]
        public static void CreateOrRepair()
        {
            RaidSessionManager sessionManager =
                Object.FindObjectOfType<RaidSessionManager>();

            RaidTimer timer =
                Object.FindObjectOfType<RaidTimer>();

            RaidPathDrawer drawer =
                Object.FindObjectOfType<RaidPathDrawer>();

            Canvas canvas =
                Object.FindObjectOfType<Canvas>();

            if (sessionManager == null ||
                timer == null ||
                drawer == null ||
                canvas == null)
            {
                Debug.LogError(
                    "[Siege Sketch] HUD setup requires RaidSessionManager, RaidTimer, RaidPathDrawer and a Canvas.");
                return;
            }

            GameObject hudObject =
                GameObject.Find("RaidPrototypeHUD");

            if (hudObject == null)
            {
                hudObject =
                    new GameObject(
                        "RaidPrototypeHUD",
                        typeof(RectTransform));

                hudObject.transform.SetParent(
                    canvas.transform,
                    false);
            }

            RectTransform hudRect =
                hudObject.GetComponent<RectTransform>();

            hudRect.anchorMin = Vector2.zero;
            hudRect.anchorMax = Vector2.one;
            hudRect.offsetMin = Vector2.zero;
            hudRect.offsetMax = Vector2.zero;

            RaidPrototypeHUD hud =
                hudObject.GetComponent<RaidPrototypeHUD>();

            if (hud == null)
            {
                hud =
                    hudObject.AddComponent<RaidPrototypeHUD>();
            }

            Text timerText =
                GetOrCreateText(
                    hudObject.transform,
                    "TimerText",
                    new Vector2(0.5f, 1f),
                    new Vector2(0.5f, 1f),
                    new Vector2(0f, -48f),
                    new Vector2(180f, 58f),
                    34,
                    TextAnchor.MiddleCenter);

            Text pathText =
                GetOrCreateText(
                    hudObject.transform,
                    "PathBudgetText",
                    new Vector2(0.5f, 1f),
                    new Vector2(0.5f, 1f),
                    new Vector2(0f, -88f),
                    new Vector2(240f, 42f),
                    21,
                    TextAnchor.MiddleCenter);

            timerText.text = "45";
            pathText.text = "PATH 0 / 60";

            SerializedObject serialized =
                new SerializedObject(hud);

            serialized.FindProperty("sessionManager").objectReferenceValue =
                sessionManager;

            serialized.FindProperty("raidTimer").objectReferenceValue =
                timer;

            serialized.FindProperty("pathDrawer").objectReferenceValue =
                drawer;

            serialized.FindProperty("timerText").objectReferenceValue =
                timerText;

            serialized.FindProperty("pathBudgetText").objectReferenceValue =
                pathText;

            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(hud);

            EditorSceneManager.MarkSceneDirty(
                SceneManager.GetActiveScene());

            Selection.activeGameObject =
                hudObject;

            Debug.Log(
                "[Siege Sketch] RaidPrototypeHUD created/wired. " +
                "Countdown appears during Raid; PATH used/max appears during planning.");
        }

        private static Text GetOrCreateText(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPosition,
            Vector2 size,
            int fontSize,
            TextAnchor alignment)
        {
            Transform existing =
                parent.Find(name);

            GameObject go;

            if (existing != null)
            {
                go = existing.gameObject;
            }
            else
            {
                go =
                    new GameObject(
                        name,
                        typeof(RectTransform),
                        typeof(CanvasRenderer),
                        typeof(Text));

                go.transform.SetParent(parent, false);
            }

            RectTransform rect =
                go.GetComponent<RectTransform>();

            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            Text text =
                go.GetComponent<Text>();

            text.font =
                Resources.GetBuiltinResource<Font>(
                    "LegacyRuntime.ttf");

            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;

            Outline outline =
                go.GetComponent<Outline>();

            if (outline == null)
            {
                outline =
                    go.AddComponent<Outline>();
            }

            outline.effectColor =
                new Color(0f, 0f, 0f, 0.75f);

            outline.effectDistance =
                new Vector2(1.5f, -1.5f);

            return text;
        }
    }
}
