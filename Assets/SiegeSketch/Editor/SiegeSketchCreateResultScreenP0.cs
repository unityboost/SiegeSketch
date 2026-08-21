using SiegeSketch.Runtime.Core;
using SiegeSketch.Runtime.Feedback;
using SiegeSketch.Runtime.Gameplay;
using SiegeSketch.Runtime.Squad;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SiegeSketch.Editor
{
    public static class SiegeSketchCreateResultScreenP0
    {
        [MenuItem("Siege Sketch/Prototype/005 - Create Result Screen P0")]
        public static void Create()
        {
            RaidSessionManager sessionManager =
                Object.FindObjectOfType<RaidSessionManager>();

            RaidTimer raidTimer =
                Object.FindObjectOfType<RaidTimer>();

            SquadController squad =
                Object.FindObjectOfType<SquadController>();

            Canvas canvas =
                Object.FindObjectOfType<Canvas>();

            if (sessionManager == null ||
                raidTimer == null ||
                squad == null ||
                canvas == null)
            {
                Debug.LogError(
                    "[Siege Sketch] Result Screen requires RaidSessionManager, RaidTimer, SquadController and Canvas.");
                return;
            }

            StarRatingSystem rating =
                sessionManager.GetComponent<StarRatingSystem>();

            if (rating == null)
            {
                rating =
                    sessionManager.gameObject.AddComponent<StarRatingSystem>();
            }

            SerializedObject ratingSO =
                new SerializedObject(rating);

            ratingSO.FindProperty("sessionManager").objectReferenceValue =
                sessionManager;

            ratingSO.FindProperty("raidTimer").objectReferenceValue =
                raidTimer;

            ratingSO.FindProperty("squadRoot").objectReferenceValue =
                squad.transform;

            ratingSO.ApplyModifiedPropertiesWithoutUndo();

            GameObject panel =
                GameObject.Find("RaidResultPanel");

            if (panel == null)
            {
                panel =
                    new GameObject(
                        "RaidResultPanel",
                        typeof(RectTransform),
                        typeof(CanvasRenderer),
                        typeof(Image));
                panel.transform.SetParent(canvas.transform, false);
            }

            RectTransform panelRect =
                panel.GetComponent<RectTransform>();

            panelRect.anchorMin = new Vector2(0.08f, 0.18f);
            panelRect.anchorMax = new Vector2(0.92f, 0.82f);
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;

            Image panelImage =
                panel.GetComponent<Image>();

            panelImage.color =
                new Color(0.05f, 0.07f, 0.09f, 0.94f);

            Text title =
                CreateText(
                    panel.transform,
                    "ResultTitle",
                    new Vector2(0.5f, 0.82f),
                    new Vector2(0.5f, 0.82f),
                    new Vector2(0f, 0f),
                    new Vector2(320f, 70f),
                    38,
                    TextAnchor.MiddleCenter);

            Text stars =
                CreateText(
                    panel.transform,
                    "StarsText",
                    new Vector2(0.5f, 0.62f),
                    new Vector2(0.5f, 0.62f),
                    new Vector2(0f, 0f),
                    new Vector2(320f, 46f),
                    25,
                    TextAnchor.MiddleCenter);

            Text survivors =
                CreateText(
                    panel.transform,
                    "SurvivorsText",
                    new Vector2(0.5f, 0.48f),
                    new Vector2(0.5f, 0.48f),
                    new Vector2(0f, 0f),
                    new Vector2(320f, 42f),
                    21,
                    TextAnchor.MiddleCenter);

            Text time =
                CreateText(
                    panel.transform,
                    "TimeText",
                    new Vector2(0.5f, 0.37f),
                    new Vector2(0.5f, 0.37f),
                    new Vector2(0f, 0f),
                    new Vector2(320f, 42f),
                    21,
                    TextAnchor.MiddleCenter);

            Button retry =
                CreateButton(
                    panel.transform,
                    "ResultRetryButton",
                    "RETRY",
                    new Vector2(0.5f, 0.17f),
                    new Vector2(240f, 58f));

            RaidResultUI resultUI =
                panel.GetComponent<RaidResultUI>();

            if (resultUI == null)
            {
                resultUI =
                    panel.AddComponent<RaidResultUI>();
            }

            SerializedObject uiSO =
                new SerializedObject(resultUI);

            uiSO.FindProperty("sessionManager").objectReferenceValue =
                sessionManager;
            uiSO.FindProperty("starRatingSystem").objectReferenceValue =
                rating;
            uiSO.FindProperty("panelRoot").objectReferenceValue =
                panel;
            uiSO.FindProperty("titleText").objectReferenceValue =
                title;
            uiSO.FindProperty("starsText").objectReferenceValue =
                stars;
            uiSO.FindProperty("survivorsText").objectReferenceValue =
                survivors;
            uiSO.FindProperty("timeText").objectReferenceValue =
                time;
            uiSO.FindProperty("retryButton").objectReferenceValue =
                retry;

            uiSO.ApplyModifiedPropertiesWithoutUndo();

            panel.SetActive(false);

            EditorUtility.SetDirty(rating);
            EditorUtility.SetDirty(resultUI);

            EditorSceneManager.MarkSceneDirty(
                SceneManager.GetActiveScene());

            Selection.activeGameObject = panel;

            Debug.Log(
                "[Siege Sketch] Result Screen P0 created. " +
                "Scoring = 70% survivors + 30% remaining time; " +
                "1 star on victory, 2/3 stars by provisional score thresholds.");
        }

        private static Text CreateText(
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

            GameObject go =
                existing != null
                    ? existing.gameObject
                    : new GameObject(
                        name,
                        typeof(RectTransform),
                        typeof(CanvasRenderer),
                        typeof(Text));

            if (existing == null)
            {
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

            return text;
        }

        private static Button CreateButton(
            Transform parent,
            string name,
            string label,
            Vector2 anchor,
            Vector2 size)
        {
            Transform existing =
                parent.Find(name);

            GameObject go =
                existing != null
                    ? existing.gameObject
                    : new GameObject(
                        name,
                        typeof(RectTransform),
                        typeof(CanvasRenderer),
                        typeof(Image),
                        typeof(Button));

            if (existing == null)
            {
                go.transform.SetParent(parent, false);
            }

            RectTransform rect =
                go.GetComponent<RectTransform>();

            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;

            Image image =
                go.GetComponent<Image>();

            image.color =
                new Color(0.10f, 0.55f, 0.92f, 1f);

            Text text =
                CreateText(
                    go.transform,
                    "Label",
                    Vector2.zero,
                    Vector2.one,
                    Vector2.zero,
                    Vector2.zero,
                    22,
                    TextAnchor.MiddleCenter);

            RectTransform textRect =
                text.GetComponent<RectTransform>();

            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            text.text = label;

            return go.GetComponent<Button>();
        }
    }
}
