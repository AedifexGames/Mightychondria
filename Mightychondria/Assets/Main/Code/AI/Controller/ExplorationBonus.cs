using UnityEngine;
using System.Collections.Generic;

namespace AI.Observation
{
    public class ExplorationBonus
    {
        private readonly Dictionary<Vector3Int, int> counts = new();
        private readonly float cellSize;

        public ExplorationBonus(float cellSize = 1f)
        {
            this.cellSize = Mathf.Max(0.05f, cellSize);
        }

        public int CellsVisited => counts.Count;

        public void Reset() => counts.Clear();

        public float Visit(Vector3 position, float beta)
        {
            if (beta <= 0f) return 0f;

            Vector3Int cell = Vector3Int.FloorToInt(position / cellSize);
            counts.TryGetValue(cell, out int n);
            n++;
            counts[cell] = n;

            return beta / Mathf.Sqrt(n);
        }
    }
}