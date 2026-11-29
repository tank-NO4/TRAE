using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MicroGarden.EditorTools
{
    public static class TempSceneTools
    {
        private const string ScenePath = "Assets/MicroGarden/Scenes/MicroGarden2D.unity";
        private const string ArtRoot = "Assets/Resources/MicroGarden/Art";
        private const string PreviewPath = "Assets/MicroGarden/Scenes/MicroGarden2D_Preview.png";

        [MenuItem("Tools/微菜园/临时/导入贴图设置")]
        public static void ConfigureTextures()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { ArtRoot });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                {
                    continue;
                }

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 2048;

                if (path.Contains("/Scene/"))
                {
                    importer.spritePixelsPerUnit = 94f;
                }
                else if (path.Contains("/Plant/"))
                {
                    importer.spritePixelsPerUnit = 117.5f;
                }
                else
                {
                    importer.spritePixelsPerUnit = 100f;
                }

                importer.isReadable = path.Contains("/UI/") || path.Contains("/Calendar/") ||
                                      path.Contains("/Emergency/") || path.Contains("/Fx/");
                importer.SaveAndReimport();
            }

            AssetDatabase.Refresh();
            Debug.Log("TEXTURES DONE");
        }

        [MenuItem("Tools/微菜园/临时/整理布局")]
        public static void ApplyLayout()
        {
            ConfigureTextures();
            UnityEngine.SceneManagement.Scene scene = EditorSceneManager.OpenScene(ScenePath);

            Disable("阳台");
            Disable("工具桌");
            Disable("园艺工具");
            Disable("日历");
            Disable("时钟");

            GameObject oldPlant = GameObject.Find("盆栽");
            if (oldPlant != null)
            {
                oldPlant.name = "盆栽_程序占位";
                oldPlant.SetActive(false);
            }

            GameObject sunGroup = GameObject.Find("天空与太阳");
            if (sunGroup != null)
            {
                Transform sky = sunGroup.transform.Find("天空");
                if (sky != null)
                {
                    sky.gameObject.SetActive(false);
                }
            }

            Sprite background = LoadSprite("Scene/Balcony");
            GameObject backgroundObject = FindOrCreate("背景图");
            SpriteRenderer backgroundRenderer = backgroundObject.GetComponent<SpriteRenderer>();
            if (backgroundRenderer == null)
            {
                backgroundRenderer = backgroundObject.AddComponent<SpriteRenderer>();
            }

            backgroundRenderer.sprite = background;
            backgroundRenderer.sortingOrder = -100;
            backgroundObject.transform.position = Vector3.zero;

            Sprite plantSprite = LoadSprite("Plant/Stage4_Fruit");
            GameObject plant = FindOrCreate("盆栽");
            SpriteRenderer plantRenderer = plant.GetComponent<SpriteRenderer>();
            if (plantRenderer == null)
            {
                plantRenderer = plant.AddComponent<SpriteRenderer>();
            }

            plantRenderer.sprite = plantSprite;
            plantRenderer.sortingOrder = 2;
            plant.transform.position = new Vector3(-2.95f, -1.17f, 0f);

            if (plant.GetComponent<MicroGarden.Scene.PlantStageView>() == null)
            {
                plant.AddComponent<MicroGarden.Scene.PlantStageView>();
            }

            BoxCollider2D collider = plant.GetComponent<BoxCollider2D>();
            if (collider == null)
            {
                collider = plant.AddComponent<BoxCollider2D>();
            }

            collider.offset = new Vector2(0f, 0.55f);
            collider.size = new Vector2(4.8f, 4.6f);
            collider.isTrigger = true;

            CreateTool("工具装饰/修枝剪", "Tools/Pruner", new Vector3(-7.25f, -2.95f, 0f), 0.24f, 1);
            CreateTool("工具装饰/园艺小铲", "Tools/Trowel", new Vector3(-6.35f, -3.12f, 0f), 0.22f, 1);
            CreateTool("工具装饰/松土耙", "Tools/Rake", new Vector3(-5.55f, -3.3f, 0f), 0.18f, 1);

            MicroGarden.Scene.SunCycle sunCycle = sunGroup == null
                ? null
                : sunGroup.GetComponent<MicroGarden.Scene.SunCycle>();
            if (sunCycle != null)
            {
                sunCycle.skyRenderer = backgroundRenderer;
                sunCycle.wallRenderer = null;
                sunCycle.targetCamera = Camera.main;
            }

            Camera camera = Camera.main;
            if (camera != null)
            {
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.96f, 0.93f, 0.85f, 1f);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("LAYOUT DONE");
        }

        [MenuItem("Tools/微菜园/临时/渲染预览")]
        public static void CapturePreview()
        {
            EditorSceneManager.OpenScene(ScenePath);
            Camera camera = Camera.main;
            if (camera == null)
            {
                Debug.LogError("MAIN CAMERA MISSING");
                return;
            }

            RenderTexture rt = new RenderTexture(1920, 1080, 24);
            RenderTexture previous = RenderTexture.active;
            RenderTexture previousTarget = camera.targetTexture;
            camera.targetTexture = rt;
            camera.Render();
            camera.targetTexture = previousTarget;
            RenderTexture.active = rt;
            Texture2D texture = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            rt.Release();
            System.IO.File.WriteAllBytes(PreviewPath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.Refresh();
            Debug.Log("PREVIEW DONE " + PreviewPath);
        }

        private static void CreateTool(string path, string resource, Vector3 position, float scale, int order)
        {
            string[] parts = path.Split('/');
            GameObject root = FindOrCreate(parts[0]);
            Transform parent = root.transform;
            Transform existing = parent.Find(parts[1]);
            GameObject tool = existing == null ? new GameObject(parts[1]) : existing.gameObject;
            if (existing == null)
            {
                tool.transform.SetParent(parent, false);
            }

            SpriteRenderer renderer = tool.GetComponent<SpriteRenderer>();
            if (renderer == null)
            {
                renderer = tool.AddComponent<SpriteRenderer>();
            }

            renderer.sprite = LoadSprite(resource);
            renderer.sortingOrder = order;
            tool.transform.position = position;
            tool.transform.localScale = Vector3.one * scale;
        }

        private static Sprite LoadSprite(string relative)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot + "/" + relative + ".png");
            if (sprite == null)
            {
                Debug.LogWarning("SPRITE MISSING " + relative);
            }

            return sprite;
        }

        private static GameObject FindOrCreate(string name)
        {
            GameObject existing = GameObject.Find(name);
            return existing != null ? existing : new GameObject(name);
        }

        private static void Disable(string name)
        {
            GameObject go = GameObject.Find(name);
            if (go != null)
            {
                go.SetActive(false);
            }
        }
    }
}
