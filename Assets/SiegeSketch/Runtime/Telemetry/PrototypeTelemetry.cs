using System;
using System.Globalization;
using System.IO;
using SiegeSketch.Runtime.Feedback;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SiegeSketch.Runtime.Telemetry
{
    /// <summary>
    /// Local-only P0 telemetry.
    /// No backend, no account, no network.
    /// Writes one CSV row at each raid result so Fortress A/B/C can be compared.
    /// </summary>
    public sealed class PrototypeTelemetry : MonoBehaviour
    {
        [SerializeField] private StarRatingSystem starRatingSystem;
        [SerializeField] private bool writeCsv = true;
        [SerializeField] private bool logToConsole = true;

        private const string FileName = "SiegeSketch_P0_Telemetry.csv";

        private string CsvPath =>
            global::System.IO.Path.Combine(
                Application.persistentDataPath,
                FileName);

        private void OnEnable()
        {
            if (starRatingSystem != null)
                starRatingSystem.ResultCalculated += HandleResult;
        }

        private void OnDisable()
        {
            if (starRatingSystem != null)
                starRatingSystem.ResultCalculated -= HandleResult;
        }

        private void HandleResult(StarRatingSystem.ResultData result)
        {
            string sceneName = SceneManager.GetActiveScene().name;

            if (logToConsole)
            {
                Debug.Log(
                    "[Siege Sketch][Telemetry] " +
                    sceneName + " | " +
                    (result.victory ? "VICTORY" : "DEFEAT") +
                    " | Stars=" + result.stars +
                    " | Survivors=" + result.aliveSoldiers + "/" + result.totalSoldiers +
                    " | Time=" + result.elapsedTime.ToString("0.00") + "s" +
                    " | Score=" + result.performanceScore.ToString("0.000"));
            }

            if (!writeCsv)
                return;

            try
            {
                bool createHeader = !File.Exists(CsvPath);

                using (StreamWriter writer = new StreamWriter(CsvPath, true))
                {
                    if (createHeader)
                    {
                        writer.WriteLine(
                            "timestamp,scene,victory,stars,alive,total,elapsed_seconds," +
                            "remaining_seconds,survivor_ratio,remaining_time_ratio,performance_score");
                    }

                    writer.WriteLine(
                        Csv(DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)) + "," +
                        Csv(sceneName) + "," +
                        (result.victory ? "1" : "0") + "," +
                        result.stars + "," +
                        result.aliveSoldiers + "," +
                        result.totalSoldiers + "," +
                        F(result.elapsedTime) + "," +
                        F(result.remainingTime) + "," +
                        F(result.survivorRatio) + "," +
                        F(result.remainingTimeRatio) + "," +
                        F(result.performanceScore));
                }

                if (createHeader)
                {
                    Debug.Log("[Siege Sketch][Telemetry] CSV created at: " + CsvPath);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[Siege Sketch][Telemetry] CSV write failed: " + ex.Message);
            }
        }

        private static string F(float value)
        {
            return value.ToString("0.0000", CultureInfo.InvariantCulture);
        }

        private static string Csv(string value)
        {
            if (string.IsNullOrEmpty(value))
                return "";

            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }
}
