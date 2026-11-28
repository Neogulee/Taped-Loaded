using System.Collections.Generic;
using TapedLoaded.Domain.Common;

namespace TapedLoaded.Domain.Combat
{
    /// <summary>
    /// 적 위치 검색용 공간 해시(NFR-01). 매 스텝 다시 만들고, 리스트는 재사용해서 GC를 줄인다.
    /// </summary>
    internal sealed class SpatialHashGrid
    {
        private readonly float _cellSize;
        private readonly Dictionary<long, List<Enemy>> _cells = new Dictionary<long, List<Enemy>>(256);
        private readonly Stack<List<Enemy>> _listPool = new Stack<List<Enemy>>(256);
        private float _maxRadius;

        public SpatialHashGrid(float cellSize)
        {
            _cellSize = cellSize > 0.1f ? cellSize : 0.1f;
        }

        public void Clear()
        {
            foreach (KeyValuePair<long, List<Enemy>> cell in _cells)
            {
                cell.Value.Clear();
                _listPool.Push(cell.Value);
            }

            _cells.Clear();
            _maxRadius = 0f;
        }

        public void Insert(Enemy enemy)
        {
            long key = Key(CellOf(enemy.Position.X), CellOf(enemy.Position.Y));
            if (!_cells.TryGetValue(key, out List<Enemy> list))
            {
                list = _listPool.Count > 0 ? _listPool.Pop() : new List<Enemy>(8);
                _cells[key] = list;
            }

            list.Add(enemy);
            if (enemy.Radius > _maxRadius) _maxRadius = enemy.Radius;
        }

        /// <summary>center에서 radius 안에 몸이 걸치는 살아 있는 적을 results에 더한다.</summary>
        public void Query(Vec2 center, float radius, List<Enemy> results)
        {
            float reach = radius + _maxRadius;
            int minX = CellOf(center.X - reach);
            int maxX = CellOf(center.X + reach);
            int minY = CellOf(center.Y - reach);
            int maxY = CellOf(center.Y + reach);

            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    if (!_cells.TryGetValue(Key(x, y), out List<Enemy> list)) continue;
                    for (int i = 0; i < list.Count; i++)
                    {
                        Enemy enemy = list[i];
                        if (!enemy.IsAlive) continue;
                        float touch = radius + enemy.Radius;
                        if (Vec2.DistanceSquared(enemy.Position, center) <= touch * touch) results.Add(enemy);
                    }
                }
            }
        }

        private int CellOf(float value) => MathUtil.FloorToInt(value / _cellSize);

        private static long Key(int x, int y) => ((long)x << 32) ^ (uint)y;
    }
}
