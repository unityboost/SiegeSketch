using SiegeSketch.Runtime.Feedback;
using SiegeSketch.Runtime.Telemetry;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SiegeSketch.Editor
{
    public static class SiegeSketchAttachPrototypeTelemetry
    {
        [MenuItem("Siege Sketch/Prototype/006 - Attach P0 Telemetry")]
        public static void Attach()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning(
                    "[Siege Sketch] Stop Play Mode before attaching telemetry.");
                return;
            }

            StarRatingSystem starRating =
                Object.FindObjectOfType<StarRatingSystem>();

            if (starRating == null)
            {
                Debug.LogError(
                    "[Siege Sketch] StarRatingSystem not found in the active scene.");
                return;
            }

            GameObject host =
                starRating.gameObject;

            PrototypeTelemetry telemetry =
                host.GetComponent<PrototypeTelemetry>();

            if (telemetry == null)
            {
                telemetry =
                    host.AddComponent<PrototypeTelemetry>();
            }

            SerializedObject so =
                new SerializedObject(telemetry);

            so.FindProperty("starRatingSystem")
                .objectReferenceValue =
                starRating;

            so.FindProperty("writeCsv")
                .boolValue = true;

            so.FindProperty("logToConsole")
                .boolValue = true;

            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(telemetry);
            EditorSceneManager.MarkSceneDirty(
                SceneManager.GetActiveScene());

            Debug.Log(
                "[Siege Sketch] P0 telemetry attached. " +
                "Each result will log locally to Console + CSV.");
        }
    }
}
