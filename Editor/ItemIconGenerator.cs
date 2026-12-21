using System.IO;
using MemoryCrumbs.Items;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MemoryCrumbs.EditorTools
{
    /// <summary>
    /// Makes inventory icons from the 3D models. Memory Crumbs → Icon Generator.
    /// Uses the item's World Prefab, or the first Inspectable Item in the open scene that holds the item.
    /// Renders on black and on white to get clean see-through edges, saves a PNG and sets it as the item's icon.
    /// This file must be inside a folder called "Editor".
    /// </summary>
    public class ItemIconGenerator : EditorWindow
    {
        private const int IconLayer = 31;

        private int size = 256;
        private float yaw = 30f;
        private float pitch = 30f;
        private float padding = 1.1f;
        private string folder = "Assets/Icons/Items";
        private GameObject modelOverride;

        [MenuItem("Memory Crumbs/Icon Generator")]
        private static void Open() => GetWindow<ItemIconGenerator>("Icon Generator");

        private void OnGUI()
        {
            EditorGUILayout.HelpBox("Select item assets in the Project window, then press Generate.\n" +
                                    "Items need a World Prefab, or a copy of them in the open scene.", MessageType.Info);

            size = EditorGUILayout.IntPopup("Size", size, new[] { "128", "256", "512" }, new[] { 128, 256, 512 });
            yaw = EditorGUILayout.Slider("Turn", yaw, -180f, 180f);
            pitch = EditorGUILayout.Slider("Look down", pitch, -10f, 80f);
            padding = EditorGUILayout.Slider("Padding", padding, 0.8f, 1.6f);
            folder = EditorGUILayout.TextField("Save to", folder);
            modelOverride = (GameObject)EditorGUILayout.ObjectField(
                new GUIContent("Model (optional)", "Use this model instead, for items that only exist after crafting."),
                modelOverride, typeof(GameObject), true);

            EditorGUILayout.Space();
            if (GUILayout.Button("Generate for selected items", GUILayout.Height(30))) Generate(Selection.GetFiltered<ItemData>(SelectionMode.Assets));
            if (GUILayout.Button("Generate for ALL items")) Generate(FindAllItems());
        }

        private static ItemData[] FindAllItems()
        {
            string[] guids = AssetDatabase.FindAssets("t:ItemData");
            var items = new ItemData[guids.Length];
            for (int i = 0; i < guids.Length; i++) items[i] = AssetDatabase.LoadAssetAtPath<ItemData>(AssetDatabase.GUIDToAssetPath(guids[i]));
            return items;
        }

        private void Generate(ItemData[] items)
        {
            if (items.Length == 0) { Debug.LogWarning("Icon Generator: no items selected."); return; }
            Directory.CreateDirectory(folder);

            int made = 0;
            foreach (ItemData item in items)
            {
                GameObject source = items.Length == 1 && modelOverride != null ? modelOverride : FindModel(item);
                if (source == null) { Debug.LogWarning($"Icon Generator: no model for '{item.name}'. Set its World Prefab or put it in the scene."); continue; }

                string path = $"{folder}/{item.Id}.png";
                if (!RenderIcon(source, path)) continue;

                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();

                var so = new SerializedObject(item);
                so.FindProperty("icon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(item);
                made++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"Icon Generator: made {made} icon(s) in {folder}.");
        }

        private static GameObject FindModel(ItemData item)
        {
            if (item.WorldPrefab != null) return item.WorldPrefab.gameObject;

            foreach (InspectableItem found in Object.FindObjectsByType<InspectableItem>(FindObjectsInactive.Include))
            {
                if (found.Data == item) return found.gameObject;
            }

            return null;
        }

        private bool RenderIcon(GameObject source, string path)
        {
            GameObject copy = Instantiate(source, new Vector3(0f, -5000f, 0f), Quaternion.identity);
            copy.hideFlags = HideFlags.HideAndDontSave;
            copy.SetActive(true);
            foreach (Transform t in copy.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = IconLayer;

            var camGO = new GameObject("IconCamera") { hideFlags = HideFlags.HideAndDontSave };
            var lightGO = new GameObject("IconLight") { hideFlags = HideFlags.HideAndDontSave };
            var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 };

            try
            {
                if (!TryGetBounds(copy, out Bounds bounds)) { Debug.LogWarning($"Icon Generator: '{source.name}' has no visible mesh."); return false; }

                float radius = bounds.extents.magnitude;
                Quaternion view = Quaternion.Euler(pitch, yaw, 0f);

                Camera cam = camGO.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = radius * padding;
                cam.transform.rotation = view;
                cam.transform.position = bounds.center - view * Vector3.forward * radius * 4f;
                cam.nearClipPlane = 0.01f;
                cam.farClipPlane = radius * 10f;
                cam.cullingMask = 1 << IconLayer;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.allowHDR = false;
                cam.targetTexture = rt;

                Light light = lightGO.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.2f;
                light.color = new Color(1f, 0.96f, 0.9f);
                light.cullingMask = 1 << IconLayer;
                light.transform.rotation = Quaternion.Euler(45f, yaw - 40f, 0f);

                Color[] onBlack = RenderWith(cam, rt, Color.black);
                Color[] onWhite = RenderWith(cam, rt, Color.white);

                // alpha = how much the background shows through; colour = the black render divided by alpha
                var pixels = new Color[onBlack.Length];
                for (int i = 0; i < pixels.Length; i++)
                {
                    Color b = onBlack[i], w = onWhite[i];
                    float a = 1f - ((w.r - b.r) + (w.g - b.g) + (w.b - b.b)) / 3f;
                    a = Mathf.Clamp01(a);
                    pixels[i] = a > 0.004f ? new Color(b.r / a, b.g / a, b.b / a, a) : Color.clear;
                }

                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                DestroyImmediate(tex);
                return true;
            }
            finally
            {
                DestroyImmediate(copy);
                DestroyImmediate(camGO);
                DestroyImmediate(lightGO);
                rt.Release();
                DestroyImmediate(rt);
            }
        }

        private static Color[] RenderWith(Camera cam, RenderTexture rt, Color background)
        {
            cam.backgroundColor = background;

            var request = new RenderPipeline.StandardRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
            else cam.Render();

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = rt;
            var read = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            read.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            read.Apply();
            RenderTexture.active = previous;

            Color[] result = read.GetPixels();
            DestroyImmediate(read);
            return result;
        }

        private static bool TryGetBounds(GameObject go, out Bounds bounds)
        {
            bounds = default;
            bool found = false;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (!found) { bounds = r.bounds; found = true; }
                else bounds.Encapsulate(r.bounds);
            }
            return found;
        }
    }
}