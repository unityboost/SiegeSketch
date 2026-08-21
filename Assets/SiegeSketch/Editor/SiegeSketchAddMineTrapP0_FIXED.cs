using System;
using System.IO;
using SiegeSketch.Runtime.Core;
using SiegeSketch.Runtime.Squad;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SiegeSketch.Editor
{
    /// <summary>
    /// Safe two-pass MineTrap builder.
    /// This script has NO compile-time reference to MineTrap.
    /// Pass 1 creates the runtime script.
    /// Pass 2 (after Unity compiles) creates and wires the scene object.
    /// </summary>
    public static class SiegeSketchAddMineTrapP0
    {
        private const string RuntimePath =
            "Assets/SiegeSketch/Runtime/Gameplay/MineTrap.cs";

        [MenuItem("Siege Sketch/Prototype/004 - Add Mine Trap P0")]
        public static void AddMine()
        {
            Type mineType =
                FindType("SiegeSketch.Runtime.Gameplay.MineTrap");

            if (mineType == null)
            {
                Debug.Log(
                    "[Siege Sketch] MineTrap runtime type is not compiled yet. " +
                    "Create/confirm MineTrap.cs, wait for 0 errors, then run this menu again.");
                return;
            }

            Component existing =
                UnityEngine.Object.FindObjectOfType(mineType) as Component;

            if (existing != null)
            {
                Selection.activeGameObject = existing.gameObject;

                Debug.Log(
                    "[Siege Sketch] MineTrap already exists in the scene. Selected it.");
                return;
            }

            RaidSessionManager sessionManager =
                UnityEngine.Object.FindObjectOfType<RaidSessionManager>();

            SquadController squadController =
                UnityEngine.Object.FindObjectOfType<SquadController>();

            if (sessionManager == null || squadController == null)
            {
                Debug.LogError(
                    "[Siege Sketch] Could not find RaidSessionManager and/or SquadController.");
                return;
            }

            GameObject environment =
                GameObject.Find("Environment");

            Transform parent =
                environment != null
                    ? environment.transform
                    : null;

            GameObject root =
                new GameObject("MineTrap");

            if (parent != null)
            {
                root.transform.SetParent(parent);
            }

            root.transform.position =
                new Vector3(-1.55f, 0f, 4.45f);

            Component mine =
                root.AddComponent(mineType);

            GameObject visuals =
                new GameObject("Visuals");

            visuals.transform.SetParent(root.transform, false);

            GameObject mineBody =
                GameObject.CreatePrimitive(PrimitiveType.Cylinder);

            mineBody.name = "MineBody";
            mineBody.transform.SetParent(visuals.transform, false);
            mineBody.transform.localPosition =
                new Vector3(0f, 0.09f, 0f);
            mineBody.transform.localScale =
                new Vector3(0.38f, 0.09f, 0.38f);

            GameObject cap =
                GameObject.CreatePrimitive(PrimitiveType.Sphere);

            cap.name = "MineCap";
            cap.transform.SetParent(visuals.transform, false);
            cap.transform.localPosition =
                new Vector3(0f, 0.18f, 0f);
            cap.transform.localScale =
                new Vector3(0.26f, 0.16f, 0.26f);

            Material darkMaterial =
                CreateMaterial(
                    "SS_Mine_Dark",
                    new Color(0.12f, 0.12f, 0.14f, 1f));

            Material dangerMaterial =
                CreateMaterial(
                    "SS_Mine_Danger",
                    new Color(0.95f, 0.18f, 0.06f, 1f));

            ApplyMaterial(mineBody, darkMaterial);
            ApplyMaterial(cap, dangerMaterial);

            const int markerCount = 12;
            const float ringRadius = 0.72f;

            for (int i = 0; i < markerCount; i++)
            {
                float angle =
                    (Mathf.PI * 2f * i) / markerCount;

                GameObject marker =
                    GameObject.CreatePrimitive(PrimitiveType.Cube);

                marker.name =
                    "DangerMarker_" + (i + 1).ToString("00");

                marker.transform.SetParent(visuals.transform, false);

                marker.transform.localPosition =
                    new Vector3(
                        Mathf.Cos(angle) * ringRadius,
                        0.025f,
                        Mathf.Sin(angle) * ringRadius);

                marker.transform.localRotation =
                    Quaternion.Euler(
                        0f,
                        -angle * Mathf.Rad2Deg,
                        0f);

                marker.transform.localScale =
                    new Vector3(0.12f, 0.035f, 0.05f);

                Collider markerCollider =
                    marker.GetComponent<Collider>();

                if (markerCollider != null)
                {
                    UnityEngine.Object.DestroyImmediate(markerCollider);
                }

                ApplyMaterial(marker, dangerMaterial);
            }

            SerializedObject serializedMine =
                new SerializedObject(mine);

            serializedMine.FindProperty("squadRoot").objectReferenceValue =
                squadController.transform;

            serializedMine.FindProperty("sessionManager").objectReferenceValue =
                sessionManager;

            serializedMine.FindProperty("visualRoot").objectReferenceValue =
                visuals.transform;

            serializedMine.FindProperty("triggerRadius").floatValue = 0.72f;
            serializedMine.FindProperty("fuseDelay").floatValue = 0.22f;
            serializedMine.FindProperty("explosionRadius").floatValue = 1.20f;
            serializedMine.FindProperty("damage").floatValue = 70f;

            serializedMine.ApplyModifiedPropertiesWithoutUndo();

            Scene activeScene =
                SceneManager.GetActiveScene();

            EditorSceneManager.MarkSceneDirty(activeScene);

            Selection.activeGameObject = root;

            Debug.Log(
                "[Siege Sketch] MineTrap P0 added at (-1.55, 0, 4.45). " +
                "Trigger 0.72 / Fuse 0.22 / AoE 1.20 / Damage 70.");
        }

        private static Type FindType(string fullName)
        {
            Type direct =
                Type.GetType(fullName + ", Assembly-CSharp");

            if (direct != null)
            {
                return direct;
            }

            var assemblies =
                AppDomain.CurrentDomain.GetAssemblies();

            for (int i = 0; i < assemblies.Length; i++)
            {
                Type type =
                    assemblies[i].GetType(fullName);

                if (type != null)
                {
                    return type;
                }
            }

            return null;
        }

        private static Material CreateMaterial(
            string name,
            Color color)
        {
            Shader shader =
                Shader.Find("Universal Render Pipeline/Lit");

            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            if (shader == null)
            {
                return null;
            }

            Material material =
                new Material(shader);

            material.name = name;

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }

            material.color = color;

            return material;
        }

        private static void ApplyMaterial(
            GameObject gameObject,
            Material material)
        {
            if (gameObject == null || material == null)
            {
                return;
            }

            Renderer renderer =
                gameObject.GetComponent<Renderer>();

            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }
        }
    }
}
