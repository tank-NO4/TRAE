using UnityEngine;

namespace MicroGarden.Scene
{
    public enum PlantHealthStatus
    {
        Healthy,      // 健康翠绿
        Yellowing,    // 叶子发黄
        Wilted,       // 叶片萎蔫
    }

    /// <summary>
    /// 盆栽生长视图：
    /// 1. 按周次切换番茄生长阶段：幼苗 / 长叶 / 开花 / 结果；
    /// 2. 真实原植株自身叶片变色系统：直接将原植株的叶片平滑由翠绿 ⇄ 发黄干枯，绝无外部贴图悬浮在上方！
    /// 3. 支持平滑色彩淡入淡出（Cross-Fade）与健康状态切换。
    /// </summary>
    [ExecuteAlways]
    public sealed class PlantStageView : MonoBehaviour
    {
        private static readonly string[] StageResources =
        {
            "MicroGarden/Art/Plant/Stage1_Seedling",
            "MicroGarden/Art/Plant/Stage2_Leafy",
            "MicroGarden/Art/Plant/Stage3_Flower",
            "MicroGarden/Art/Plant/Stage4_Fruit",
        };

        private static readonly string[] StageYellowResources =
        {
            "MicroGarden/Art/Plant/Stage1_Seedling_Yellow",
            "MicroGarden/Art/Plant/Stage2_Leafy_Yellow",
            "MicroGarden/Art/Plant/Stage3_Flower_Yellow",
            "MicroGarden/Art/Plant/Stage4_Fruit_Yellow",
        };

        private const float PixelsPerUnit = 117.5f;

        private SpriteRenderer _renderer;
        private SpriteRenderer _rendererYellow;
        private GameObject _yellowLayerObj;

        private Sprite[] _spritesHealthy;
        private Sprite[] _spritesYellow;

        private int _weekIndex = -1;
        private PlantHealthStatus _healthStatus = PlantHealthStatus.Healthy;

        private float _yellowAlpha = 0f;
        private float _targetYellowAlpha = 0f;

        public int WeekIndex
        {
            get { return _weekIndex; }
        }

        public PlantHealthStatus HealthStatus
        {
            get { return _healthStatus; }
        }

        public bool IsYellow
        {
            get { return _healthStatus == PlantHealthStatus.Yellowing; }
        }

        private void Awake()
        {
            // 彻底清理并销毁旧的外部悬浮贴片“黄叶挂件”
            CleanOldFloatingOverlay();

            _renderer = GetComponent<SpriteRenderer>();
            if (_renderer == null)
            {
                _renderer = gameObject.AddComponent<SpriteRenderer>();
            }

            // 初始化同位置的原植株黄叶平滑过渡图层（同尺寸同锚点，修改原植株自身）
            InitYellowLayer();

            _spritesHealthy = LoadSprites(StageResources);
            _spritesYellow = LoadSprites(StageYellowResources);

            SetWeek(0);
            SetHealthStatus(PlantHealthStatus.Healthy, true);
        }

        private void CleanOldFloatingOverlay()
        {
            Transform oldOverlay = transform.Find("黄叶挂件");
            if (oldOverlay != null)
            {
                if (Application.isPlaying) Destroy(oldOverlay.gameObject);
                else DestroyImmediate(oldOverlay.gameObject);
            }
        }

        private void InitYellowLayer()
        {
            Transform existing = transform.Find("植株黄叶图层");
            if (existing != null)
            {
                _yellowLayerObj = existing.gameObject;
                _rendererYellow = _yellowLayerObj.GetComponent<SpriteRenderer>();
            }
            else
            {
                _yellowLayerObj = new GameObject("植株黄叶图层");
                _yellowLayerObj.transform.SetParent(transform, false);
                _yellowLayerObj.transform.localPosition = Vector3.zero;
                _yellowLayerObj.transform.localRotation = Quaternion.identity;
                _yellowLayerObj.transform.localScale = Vector3.one;
                _rendererYellow = _yellowLayerObj.AddComponent<SpriteRenderer>();
            }

            if (_renderer != null && _rendererYellow != null)
            {
                _rendererYellow.sortingLayerID = _renderer.sortingLayerID;
                _rendererYellow.sortingOrder = _renderer.sortingOrder + 1;
            }
            if (_rendererYellow != null)
            {
                _rendererYellow.color = new Color(1f, 1f, 1f, 0f);
            }
        }

        private Sprite[] LoadSprites(string[] resourcePaths)
        {
            Sprite[] sprites = new Sprite[resourcePaths.Length];
            for (int i = 0; i < resourcePaths.Length; i++)
            {
                Texture2D texture = Resources.Load<Texture2D>(resourcePaths[i]);
                if (texture != null)
                {
                    sprites[i] = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                        new Vector2(0.5f, 0.5f), PixelsPerUnit);
                }
            }
            return sprites;
        }

        private void Update()
        {
            CleanOldFloatingOverlay();

            // 平滑渐变黄叶过渡（修改原植株的叶片色彩）
            if (_rendererYellow != null)
            {
                float speed = Application.isPlaying ? Time.deltaTime * 3.5f : 1f;
                _yellowAlpha = Mathf.Lerp(_yellowAlpha, _targetYellowAlpha, speed);
                _rendererYellow.color = new Color(1f, 1f, 1f, _yellowAlpha);

                if (_yellowLayerObj != null)
                {
                    if (_yellowAlpha > 0.005f)
                    {
                        if (!_yellowLayerObj.activeSelf) _yellowLayerObj.SetActive(true);
                    }
                    else if (Application.isPlaying && _targetYellowAlpha <= 0f)
                    {
                        if (_yellowLayerObj.activeSelf) _yellowLayerObj.SetActive(false);
                    }
                }
            }
        }

        public void SetWeek(int weekIndex)
        {
            if (weekIndex < 0) weekIndex = 0;
            if (weekIndex > 3) weekIndex = 3;

            _weekIndex = weekIndex;

            if (_renderer != null && _spritesHealthy != null && weekIndex < _spritesHealthy.Length)
            {
                _renderer.sprite = _spritesHealthy[weekIndex];
            }

            if (_rendererYellow != null && _spritesYellow != null && weekIndex < _spritesYellow.Length)
            {
                _rendererYellow.sprite = _spritesYellow[weekIndex];
            }
        }

        /// <summary>设置植物健康状态并触发原植株自身叶片平滑变色</summary>
        public void SetHealthStatus(PlantHealthStatus status, bool immediate = false)
        {
            _healthStatus = status;
            switch (status)
            {
                case PlantHealthStatus.Yellowing:
                    _targetYellowAlpha = 1f;
                    break;
                case PlantHealthStatus.Wilted:
                    _targetYellowAlpha = 0.55f;
                    break;
                default:
                    _targetYellowAlpha = 0f;
                    break;
            }

            if (immediate)
            {
                _yellowAlpha = _targetYellowAlpha;
                if (_rendererYellow != null)
                {
                    _rendererYellow.color = new Color(1f, 1f, 1f, _yellowAlpha);
                    if (_yellowLayerObj != null)
                    {
                        _yellowLayerObj.SetActive(_yellowAlpha > 0.005f);
                    }
                }
            }
        }

        public void SetYellowing(bool isYellow)
        {
            SetHealthStatus(isYellow ? PlantHealthStatus.Yellowing : PlantHealthStatus.Healthy);
        }

        public static string GetStageName(int weekIndex)
        {
            switch (weekIndex)
            {
                case 0: return "幼苗";
                case 1: return "长叶";
                case 2: return "开花";
                default: return "结果";
            }
        }
    }
}
