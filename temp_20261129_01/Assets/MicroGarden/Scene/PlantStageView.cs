using UnityEngine;

namespace MicroGarden.Scene
{
    /// <summary>
    /// 按周次切换盆栽的生长阶段示意：幼苗 / 长叶 / 开花 / 结果。
    /// 四张 640×640 透明 PNG 共用同一个盆底锚点。
    /// </summary>
    public sealed class PlantStageView : MonoBehaviour
    {
        private static readonly string[] StageResources =
        {
            "MicroGarden/Art/Plant/Stage1_Seedling",
            "MicroGarden/Art/Plant/Stage2_Leafy",
            "MicroGarden/Art/Plant/Stage3_Flower",
            "MicroGarden/Art/Plant/Stage4_Fruit",
        };

        private SpriteRenderer _renderer;
        private Sprite[] _sprites;
        private int _weekIndex = -1;

        public int WeekIndex
        {
            get { return _weekIndex; }
        }

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            if (_renderer == null)
            {
                _renderer = gameObject.AddComponent<SpriteRenderer>();
            }

            _sprites = new Sprite[StageResources.Length];
            for (int i = 0; i < StageResources.Length; i++)
            {
                _sprites[i] = Resources.Load<Sprite>(StageResources[i]);
            }

            SetWeek(0);
        }

        public void SetWeek(int weekIndex)
        {
            if (weekIndex < 0)
            {
                weekIndex = 0;
            }

            if (weekIndex > 3)
            {
                weekIndex = 3;
            }

            _weekIndex = weekIndex;
            if (_renderer != null && _sprites != null && _sprites[weekIndex] != null)
            {
                _renderer.sprite = _sprites[weekIndex];
            }
        }

        public static string GetStageName(int weekIndex)
        {
            switch (weekIndex)
            {
                case 0:
                    return "幼苗";
                case 1:
                    return "长叶";
                case 2:
                    return "开花";
                default:
                    return "结果";
            }
        }
    }
}
