using UnityEngine;

namespace MicroGarden.Scene
{
    /// <summary>
    /// 日历面板：按种植起始日高亮“今天”，并把已经过去的日期置灰。
    /// </summary>
    public sealed class CalendarPanel : MonoBehaviour
    {
        public sealed class CellView
        {
            public int DayIndex;
            public MeshRenderer Renderer;
        }

        private readonly System.Collections.Generic.List<CellView> _cells =
            new System.Collections.Generic.List<CellView>();

        private System.DateTime _startDate;
        private Material _normalMaterial;
        private Material _todayMaterial;
        private Material _pastMaterial;
        private int _lastDayIndex = int.MinValue;

        public void Setup(System.DateTime startDate, System.Collections.Generic.List<CellView> cells,
            Material normalMaterial, Material todayMaterial, Material pastMaterial)
        {
            _startDate = startDate.Date;
            _cells.Clear();
            if (cells != null)
            {
                _cells.AddRange(cells);
            }

            _normalMaterial = normalMaterial;
            _todayMaterial = todayMaterial;
            _pastMaterial = pastMaterial;
            Refresh(true);
        }

        private void Update()
        {
            if (_cells.Count == 0)
            {
                return;
            }

            Refresh(false);
        }

        private void Refresh(bool force)
        {
            int todayIndex = (System.DateTime.Now.Date - _startDate).Days;
            if (!force && todayIndex == _lastDayIndex)
            {
                return;
            }

            _lastDayIndex = todayIndex;
            for (int i = 0; i < _cells.Count; i++)
            {
                CellView cell = _cells[i];
                if (cell == null || cell.Renderer == null)
                {
                    continue;
                }

                Material material = _normalMaterial;
                if (cell.DayIndex == todayIndex)
                {
                    material = _todayMaterial;
                }
                else if (cell.DayIndex < todayIndex)
                {
                    material = _pastMaterial;
                }

                cell.Renderer.sharedMaterial = material;
            }
        }
    }
}
