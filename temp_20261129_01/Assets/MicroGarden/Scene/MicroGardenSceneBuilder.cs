using System;
using System.Collections.Generic;
using UnityEngine;

namespace MicroGarden.Scene
{
    /// <summary>
    /// 在运行时生成整个“阳台微菜园”场景：房间、太阳、盆栽与叶子、日历、时钟、园艺工具、相机与灯光。
    /// 挂到空物体上，进入 Play 即可看到；所有模型用 Unity 内置几何体拼装，无需任何美术资源。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MicroGardenSceneBuilder : MonoBehaviour
    {
        [Header("生成设置")]
        [SerializeField] private bool buildOnAwake = true;
        [SerializeField] private Font customFont;

        [Header("种植起始日（留空则使用今天）")]
        [SerializeField] private int plantingYear;
        [SerializeField] private int plantingMonth;
        [SerializeField] private int plantingDay;

        private readonly Dictionary<string, Material> _materials = new Dictionary<string, Material>();
        private readonly List<Material> _createdMaterials = new List<Material>();

        private static Font s_builtinFont;

        /// <summary>本次生成中创建的所有材质，便于外部保存或替换。</summary>
        public IReadOnlyList<Material> CreatedMaterials
        {
            get { return _createdMaterials; }
        }

        private void Awake()
        {
            if (buildOnAwake)
            {
                BuildScene();
            }
        }

        public DateTime GetPlantingStartDate()
        {
            if (plantingYear > 0 && plantingMonth > 0 && plantingDay > 0)
            {
                try
                {
                    return new DateTime(plantingYear, plantingMonth, plantingDay);
                }
                catch (ArgumentOutOfRangeException)
                {
                }
            }

            return DateTime.Today;
        }

        public void BuildScene()
        {
            RenderSettings.ambientLight = new Color(0.62f, 0.64f, 0.67f, 1f);

            BuildRoom();
            BuildSun();
            BuildPottedPlant();
            BuildTable();
            BuildTools();
            BuildCalendar();
            BuildClock();
            EnsureCamera();
        }

        private void BuildRoom()
        {
            Transform room = CreateGroup(transform, "房间");
            Material floor = GetMaterial("Floor", new Color(0.55f, 0.42f, 0.3f));
            Material wall = GetMaterial("Wall", new Color(0.88f, 0.86f, 0.8f));
            Material trim = GetMaterial("Trim", new Color(0.96f, 0.94f, 0.9f));

            CreatePrimitive("地板", PrimitiveType.Cube, room, new Vector3(0f, -0.05f, 0f),
                new Vector3(8f, 0.1f, 6f), Vector3.zero, floor);
            CreatePrimitive("后墙", PrimitiveType.Cube, room, new Vector3(0f, 1.5f, 3f),
                new Vector3(8f, 3f, 0.1f), Vector3.zero, wall);
            CreatePrimitive("左墙", PrimitiveType.Cube, room, new Vector3(-4f, 1.5f, 0f),
                new Vector3(0.1f, 3f, 6f), Vector3.zero, wall);

            // 右墙中间留出窗户
            CreatePrimitive("右墙下段", PrimitiveType.Cube, room, new Vector3(4f, 0.5f, 0f),
                new Vector3(0.1f, 1f, 6f), Vector3.zero, wall);
            CreatePrimitive("右墙上段", PrimitiveType.Cube, room, new Vector3(4f, 2.8f, 0f),
                new Vector3(0.1f, 0.4f, 6f), Vector3.zero, wall);
            CreatePrimitive("右墙后段", PrimitiveType.Cube, room, new Vector3(4f, 1.8f, -2.15f),
                new Vector3(0.1f, 1.6f, 1.7f), Vector3.zero, wall);
            CreatePrimitive("右墙前段", PrimitiveType.Cube, room, new Vector3(4f, 1.8f, 2.15f),
                new Vector3(0.1f, 1.6f, 1.7f), Vector3.zero, wall);

            // 窗框与中挺（不封玻璃，方便看到外面的太阳）
            CreatePrimitive("窗框上", PrimitiveType.Cube, room, new Vector3(3.98f, 2.6f, 0f),
                new Vector3(0.12f, 0.08f, 2.7f), Vector3.zero, trim);
            CreatePrimitive("窗框下", PrimitiveType.Cube, room, new Vector3(3.98f, 1f, 0f),
                new Vector3(0.12f, 0.08f, 2.7f), Vector3.zero, trim);
            CreatePrimitive("窗框后", PrimitiveType.Cube, room, new Vector3(3.98f, 1.8f, -1.33f),
                new Vector3(0.12f, 1.6f, 0.08f), Vector3.zero, trim);
            CreatePrimitive("窗框前", PrimitiveType.Cube, room, new Vector3(3.98f, 1.8f, 1.33f),
                new Vector3(0.12f, 1.6f, 0.08f), Vector3.zero, trim);
            CreatePrimitive("窗中挺", PrimitiveType.Cube, room, new Vector3(3.98f, 1.8f, 0f),
                new Vector3(0.06f, 1.6f, 0.05f), Vector3.zero, trim);
            CreatePrimitive("后墙踢脚线", PrimitiveType.Cube, room, new Vector3(0f, 0.07f, 2.94f),
                new Vector3(8f, 0.14f, 0.03f), Vector3.zero, trim);
        }

        private void BuildSun()
        {
            Transform sunGroup = CreateGroup(transform, "太阳");
            Material sunMaterial = GetMaterial("Sun", new Color(1f, 0.85f, 0.35f), true);

            // 放在后墙之外的“天空”里，没有天花板，所以从室内能看到。
            Vector3 sunCenter = new Vector3(2.2f, 4.3f, 6.5f);
            CreatePrimitive("太阳", PrimitiveType.Sphere, sunGroup, sunCenter, new Vector3(1.2f, 1.2f, 1.2f),
                Vector3.zero, sunMaterial);

            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45f;
                double radian = angle * Math.PI / 180.0;
                Vector3 rayPosition = sunCenter + new Vector3((float)Math.Sin(radian) * 0.85f,
                    (float)Math.Cos(radian) * 0.85f, -0.06f);
                CreatePrimitive("阳光" + i, PrimitiveType.Cube, sunGroup, rayPosition,
                    new Vector3(0.05f, 0.35f, 0.02f), new Vector3(0f, 0f, -angle), sunMaterial);
            }

            Light sunLight = null;
            Light[] lights = FindObjectsOfType<Light>();
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Directional)
                {
                    sunLight = lights[i];
                    break;
                }
            }

            if (sunLight == null)
            {
                GameObject lightObject = new GameObject("太阳光");
                lightObject.transform.SetParent(transform, false);
                sunLight = lightObject.AddComponent<Light>();
            }

            sunLight.type = LightType.Directional;
            sunLight.color = new Color(1f, 0.96f, 0.86f);
            sunLight.intensity = 1.15f;
            sunLight.shadows = LightShadows.Soft;
            sunLight.transform.rotation = Quaternion.Euler(50f, 160f, 0f);
        }

        private void BuildPottedPlant()
        {
            Transform plant = CreateGroup(transform, "盆栽");
            Vector3 origin = new Vector3(0f, 0f, 0.9f);
            Material pot = GetMaterial("Pot", new Color(0.72f, 0.36f, 0.22f));
            Material soil = GetMaterial("Soil", new Color(0.23f, 0.16f, 0.11f));
            Material stem = GetMaterial("Stem", new Color(0.22f, 0.48f, 0.2f));
            Material leafA = GetMaterial("LeafA", new Color(0.27f, 0.62f, 0.26f));
            Material leafB = GetMaterial("LeafB", new Color(0.36f, 0.72f, 0.32f));
            Material tomato = GetMaterial("Tomato", new Color(0.85f, 0.16f, 0.13f));

            CreatePrimitive("花盆", PrimitiveType.Cylinder, plant, origin + new Vector3(0f, 0.32f, 0f),
                new Vector3(0.56f, 0.32f, 0.56f), Vector3.zero, pot);
            CreatePrimitive("花盆边沿", PrimitiveType.Cylinder, plant, origin + new Vector3(0f, 0.65f, 0f),
                new Vector3(0.62f, 0.05f, 0.62f), Vector3.zero, pot);
            CreatePrimitive("土壤", PrimitiveType.Cylinder, plant, origin + new Vector3(0f, 0.68f, 0f),
                new Vector3(0.5f, 0.03f, 0.5f), Vector3.zero, soil);
            CreatePrimitive("主茎", PrimitiveType.Cylinder, plant, origin + new Vector3(0f, 1.4f, 0f),
                new Vector3(0.05f, 0.7f, 0.05f), Vector3.zero, stem);

            float[] heights = { 0.95f, 1.15f, 1.35f, 1.55f, 1.75f, 1.95f, 2.1f };
            float[] angles = { 20f, 120f, 210f, 60f, 160f, 290f, 15f };
            for (int i = 0; i < heights.Length; i++)
            {
                float angle = angles[i];
                Vector3 offset = Quaternion.Euler(0f, angle, 0f) * Vector3.right * 0.24f;
                Vector3 position = origin + new Vector3(0f, heights[i], 0f) + offset;
                Material material = i % 2 == 0 ? leafA : leafB;
                CreatePrimitive("叶子" + (i + 1), PrimitiveType.Sphere, plant, position,
                    new Vector3(0.42f, 0.035f, 0.22f), new Vector3(0f, angle, 12f), material);
            }

            CreatePrimitive("小番茄1", PrimitiveType.Sphere, plant, origin + new Vector3(0.12f, 1.3f, 0.1f),
                new Vector3(0.14f, 0.14f, 0.14f), Vector3.zero, tomato);
            CreatePrimitive("小番茄2", PrimitiveType.Sphere, plant, origin + new Vector3(-0.1f, 1.62f, -0.12f),
                new Vector3(0.12f, 0.12f, 0.12f), Vector3.zero, tomato);
        }

        private void BuildTable()
        {
            Transform table = CreateGroup(transform, "工具桌");
            Material wood = GetMaterial("TableWood", new Color(0.45f, 0.31f, 0.19f));
            Vector3 center = new Vector3(-2.1f, 0f, 0.9f);

            CreatePrimitive("桌面", PrimitiveType.Cube, table, center + new Vector3(0f, 0.78f, 0f),
                new Vector3(1.7f, 0.08f, 0.95f), Vector3.zero, wood);

            Vector3[] legs =
            {
                new Vector3(-0.72f, 0f, -0.36f),
                new Vector3(0.72f, 0f, -0.36f),
                new Vector3(-0.72f, 0f, 0.36f),
                new Vector3(0.72f, 0f, 0.36f),
            };
            for (int i = 0; i < legs.Length; i++)
            {
                CreatePrimitive("桌腿" + (i + 1), PrimitiveType.Cube, table, center + legs[i] + new Vector3(0f, 0.37f, 0f),
                    new Vector3(0.08f, 0.74f, 0.08f), Vector3.zero, wood);
            }
        }

        private void BuildTools()
        {
            Transform tools = CreateGroup(transform, "园艺工具");
            Material canMaterial = GetMaterial("WateringCan", new Color(0.24f, 0.55f, 0.36f));
            Material metal = GetMaterial("ToolMetal", new Color(0.68f, 0.7f, 0.73f));
            Material handle = GetMaterial("ToolHandle", new Color(0.72f, 0.22f, 0.2f));

            // 浇水壶
            Vector3 can = new Vector3(-2.55f, 0.82f, 0.85f);
            CreatePrimitive("浇水壶", PrimitiveType.Cylinder, tools, can + new Vector3(0f, 0.17f, 0f),
                new Vector3(0.17f, 0.17f, 0.17f), Vector3.zero, canMaterial);
            CreatePrimitive("壶嘴", PrimitiveType.Capsule, tools, can + new Vector3(0.22f, 0.28f, 0f),
                new Vector3(0.03f, 0.16f, 0.03f), new Vector3(0f, 0f, 55f), canMaterial);
            CreatePrimitive("壶柄", PrimitiveType.Cube, tools, can + new Vector3(-0.17f, 0.3f, 0f),
                new Vector3(0.03f, 0.18f, 0.12f), Vector3.zero, canMaterial);

            // 小铲子
            Vector3 trowel = new Vector3(-1.7f, 0.83f, 1f);
            CreatePrimitive("铲柄", PrimitiveType.Capsule, tools, trowel + new Vector3(0f, 0.03f, -0.12f),
                new Vector3(0.03f, 0.09f, 0.03f), new Vector3(90f, 0f, 0f), handle);
            CreatePrimitive("铲头", PrimitiveType.Cube, tools, trowel + new Vector3(0f, 0.025f, 0.12f),
                new Vector3(0.1f, 0.02f, 0.2f), Vector3.zero, metal);

            // 修枝剪
            Vector3 shear = new Vector3(-2.9f, 0.83f, 1.25f);
            CreatePrimitive("剪刀柄A", PrimitiveType.Capsule, tools, shear + new Vector3(-0.05f, 0.03f, -0.1f),
                new Vector3(0.025f, 0.08f, 0.025f), new Vector3(70f, 0f, 20f), handle);
            CreatePrimitive("剪刀柄B", PrimitiveType.Capsule, tools, shear + new Vector3(0.05f, 0.03f, -0.1f),
                new Vector3(0.025f, 0.08f, 0.025f), new Vector3(70f, 0f, -20f), handle);
            CreatePrimitive("剪刀刃A", PrimitiveType.Cube, tools, shear + new Vector3(-0.03f, 0.03f, 0.10f),
                new Vector3(0.02f, 0.015f, 0.18f), new Vector3(0f, 8f, 0f), metal);
            CreatePrimitive("剪刀刃B", PrimitiveType.Cube, tools, shear + new Vector3(0.03f, 0.03f, 0.10f),
                new Vector3(0.02f, 0.015f, 0.18f), new Vector3(0f, -8f, 0f), metal);
            CreatePrimitive("剪刀轴", PrimitiveType.Sphere, tools, shear + new Vector3(0f, 0.03f, 0.03f),
                new Vector3(0.04f, 0.04f, 0.04f), Vector3.zero, metal);
        }

        private void BuildCalendar()
        {
            Transform calendar = CreateGroup(transform, "日历");
            Material board = GetMaterial("CalendarBoard", new Color(0.97f, 0.95f, 0.9f));
            Material normal = GetMaterial("CalendarCell", new Color(0.93f, 0.92f, 0.88f));
            Material past = GetMaterial("CalendarCellPast", new Color(0.78f, 0.78f, 0.74f));
            Material today = GetMaterial("CalendarCellToday", new Color(0.96f, 0.66f, 0.3f));
            Material completed = GetMaterial("CalendarCellCompleted", new Color(0.36f, 0.62f, 0.33f));
            Material partial = GetMaterial("CalendarCellPartial", new Color(0.82f, 0.84f, 0.55f));

            Vector3 center = new Vector3(-1.6f, 2f, 2.92f);
            CreatePrimitive("日历底板", PrimitiveType.Cube, calendar, center, new Vector3(2.55f, 1.55f, 0.06f),
                Vector3.zero, board);
            CreateText(calendar, "日历标题", "阳台微菜园 · 4 周种植周历", center + new Vector3(0f, 0.6f, -0.05f), 0.09f,
                new Color(0.2f, 0.28f, 0.2f));

            List<CalendarPanel.CellView> cells = new List<CalendarPanel.CellView>();
            float cellSize = 0.24f;
            float pitch = 0.29f;
            for (int week = 0; week < 4; week++)
            {
                for (int day = 0; day < 7; day++)
                {
                    int dayIndex = week * 7 + day;
                    float x = center.x + (day - 3) * pitch;
                    float y = center.y + 0.34f - week * pitch;

                    GameObject cell = CreatePrimitive("第" + (dayIndex + 1) + "天", PrimitiveType.Cube, calendar,
                        new Vector3(x, y, center.z - 0.045f), new Vector3(cellSize, cellSize, 0.02f), Vector3.zero,
                        normal);
                    CreateText(calendar, "日号" + (dayIndex + 1), (dayIndex + 1).ToString(),
                        new Vector3(x, y, center.z - 0.062f), 0.07f, new Color(0.25f, 0.25f, 0.25f));

                    CalendarPanel.CellView view = new CalendarPanel.CellView();
                    view.DayIndex = dayIndex;
                    view.Renderer = cell.GetComponent<MeshRenderer>();
                    cells.Add(view);
                }
            }

            CalendarPanel panel = calendar.gameObject.AddComponent<CalendarPanel>();
            panel.Setup(GetPlantingStartDate(), cells, normal, today, past, completed, partial);
        }

        private void BuildClock()
        {
            Transform clock = CreateGroup(transform, "时钟");
            Material frame = GetMaterial("ClockFrame", new Color(0.42f, 0.3f, 0.2f));
            Material face = GetMaterial("ClockFace", new Color(0.98f, 0.97f, 0.94f));
            Material tick = GetMaterial("ClockTick", new Color(0.25f, 0.25f, 0.25f));
            Material hourMaterial = GetMaterial("ClockHourHand", new Color(0.15f, 0.15f, 0.15f));
            Material minuteMaterial = GetMaterial("ClockMinuteHand", new Color(0.2f, 0.2f, 0.2f));
            Material secondMaterial = GetMaterial("ClockSecondHand", new Color(0.8f, 0.15f, 0.15f));

            Vector3 center = new Vector3(1.9f, 2.05f, 2.9f);
            CreatePrimitive("钟框", PrimitiveType.Cylinder, clock, center + new Vector3(0f, 0f, 0.02f),
                new Vector3(0.66f, 0.03f, 0.66f), new Vector3(90f, 0f, 0f), frame);
            CreatePrimitive("钟面", PrimitiveType.Cylinder, clock, center, new Vector3(0.6f, 0.02f, 0.6f),
                new Vector3(90f, 0f, 0f), face);

            for (int i = 0; i < 12; i++)
            {
                float angle = i * 30f;
                double radian = angle * Math.PI / 180.0;
                Vector3 tickPosition = center + new Vector3((float)Math.Sin(radian) * 0.5f,
                    (float)Math.Cos(radian) * 0.5f, -0.035f);
                float tickHeight = i % 3 == 0 ? 0.1f : 0.06f;
                CreatePrimitive("刻度" + i, PrimitiveType.Cube, clock, tickPosition,
                    new Vector3(0.02f, tickHeight, 0.01f), new Vector3(0f, 0f, -angle), tick);
            }

            Transform hourHand = CreateHand(clock, "时针", center + new Vector3(0f, 0f, -0.045f), 0.28f, 0.035f,
                hourMaterial);
            Transform minuteHand = CreateHand(clock, "分针", center + new Vector3(0f, 0f, -0.055f), 0.42f, 0.026f,
                minuteMaterial);
            Transform secondHand = CreateHand(clock, "秒针", center + new Vector3(0f, 0f, -0.065f), 0.47f, 0.014f,
                secondMaterial);

            TextMesh digital = CreateText(clock, "数字时间", "--:--:--", center + new Vector3(0f, -0.92f, -0.04f),
                0.12f, new Color(0.2f, 0.22f, 0.2f));

            GardenClock clockComponent = clock.gameObject.AddComponent<GardenClock>();
            clockComponent.Setup(hourHand, minuteHand, secondHand, digital);
        }

        private Transform CreateHand(Transform parent, string name, Vector3 pivotPosition, float length, float width,
            Material material)
        {
            Transform pivot = CreateGroup(parent, name);
            pivot.localPosition = pivotPosition;
            CreatePrimitive(name + "条", PrimitiveType.Cube, pivot, new Vector3(0f, length * 0.5f, 0f),
                new Vector3(width, length, 0.012f), Vector3.zero, material);
            return pivot;
        }

        private void EnsureCamera()
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                GameObject cameraObject = new GameObject("主相机");
                cameraObject.tag = "MainCamera";
                camera = cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
            }

            camera.transform.position = transform.position + new Vector3(0f, 2.2f, -5.8f);
            camera.transform.LookAt(transform.position + new Vector3(0f, 1.25f, 0.9f));
            camera.fieldOfView = 47f;
            camera.nearClipPlane = 0.05f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.72f, 0.82f, 0.9f);
        }

        private Transform CreateGroup(Transform parent, string name)
        {
            GameObject group = new GameObject(name);
            group.transform.SetParent(parent, false);
            return group.transform;
        }

        private GameObject CreatePrimitive(string name, PrimitiveType type, Transform parent, Vector3 localPosition,
            Vector3 localScale, Vector3 localEulerAngles, Material material)
        {
            GameObject item = GameObject.CreatePrimitive(type);
            item.name = name;
            item.transform.SetParent(parent, false);
            item.transform.localPosition = localPosition;
            item.transform.localScale = localScale;
            item.transform.localEulerAngles = localEulerAngles;

            Renderer renderer = item.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }

            return item;
        }

        private TextMesh CreateText(Transform parent, string name, string content, Vector3 localPosition, float height,
            Color color)
        {
            GameObject textObject = new GameObject(name);
            textObject.transform.SetParent(parent, false);
            textObject.transform.localPosition = localPosition;

            TextMesh textMesh = textObject.AddComponent<TextMesh>();
            Font font = customFont != null ? customFont : GetBuiltinFont();
            if (font != null)
            {
                textMesh.font = font;
            }

            textMesh.text = content;
            textMesh.fontSize = 64;
            textMesh.characterSize = height;
            textMesh.anchor = TextAnchor.MiddleCenter;
            textMesh.alignment = TextAlignment.Center;
            textMesh.color = color;

            MeshRenderer renderer = textObject.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                if (font != null)
                {
                    renderer.sharedMaterial = font.material;
                }

                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            return textMesh;
        }

        private Material GetMaterial(string key, Color color, bool emission = false)
        {
            Material material;
            if (_materials.TryGetValue(key, out material))
            {
                return material;
            }

            Shader shader = Shader.Find("Standard");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }

            if (shader == null)
            {
                shader = Shader.Find("Legacy Shaders/Diffuse");
            }

            material = new Material(shader);
            material.name = key;
            material.color = color;

            if (emission)
            {
                material.EnableKeyword("_EMISSION");
                if (material.HasProperty("_EmissionColor"))
                {
                    material.SetColor("_EmissionColor", color * 1.6f);
                }
            }

            _materials.Add(key, material);
            _createdMaterials.Add(material);
            return material;
        }

        private static Font GetBuiltinFont()
        {
            if (s_builtinFont != null)
            {
                return s_builtinFont;
            }

            try
            {
                s_builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            catch (Exception)
            {
            }

            if (s_builtinFont == null)
            {
                try
                {
                    s_builtinFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }
                catch (Exception)
                {
                }
            }

            return s_builtinFont;
        }
    }
}
