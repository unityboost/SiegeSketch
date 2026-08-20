using System;
using System.IO;
using System.Linq;
using System.Reflection;
using SiegeSketch.Runtime.Squad;
using UnityEditor;
using UnityEngine;

namespace SiegeSketch.Editor
{
    public static class SiegeSketchDiagnoseSoldierAgent
    {
        [MenuItem("Siege Sketch/Debug/001 - Diagnose SoldierAgent")]
        public static void Diagnose()
        {
            Type type = typeof(SoldierAgent);

            string[] guids = AssetDatabase.FindAssets("t:MonoScript SoldierAgent");

            Debug.Log($"[Siege Sketch] SoldierAgent type: {type.FullName}");
            Debug.Log($"[Siege Sketch] Assembly: {type.Assembly.GetName().Name}");
            Debug.Log($"[Siege Sketch] MonoScript candidates found: {guids.Length}");

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                MonoScript script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);

                string className = script != null && script.GetClass() != null
                    ? script.GetClass().FullName
                    : "<no compiled class>";

                bool containsMaxHealth = false;

                if (File.Exists(path))
                {
                    string text = File.ReadAllText(path);
                    containsMaxHealth = text.Contains("maxHealth");
                }

                Debug.Log(
                    $"[Siege Sketch] Script: {path} | Class: {className} | " +
                    $"Source contains maxHealth: {containsMaxHealth}");
            }

            FieldInfo[] fields = type.GetFields(
                BindingFlags.Instance |
                BindingFlags.Public |
                BindingFlags.NonPublic);

            string fieldList = string.Join(
                ", ",
                fields.Select(f => $"{f.FieldType.Name} {f.Name}"));

            Debug.Log(
                $"[Siege Sketch] Compiled SoldierAgent fields ({fields.Length}): {fieldList}");

            FieldInfo maxHealthField = type.GetField(
                "maxHealth",
                BindingFlags.Instance |
                BindingFlags.NonPublic |
                BindingFlags.Public);

            Debug.Log(
                maxHealthField != null
                    ? "[Siege Sketch] RESULT: compiled SoldierAgent DOES contain maxHealth."
                    : "[Siege Sketch] RESULT: compiled SoldierAgent DOES NOT contain maxHealth.");
        }
    }
}
