using System.Collections.Generic;
using UnityEngine;

public sealed class CampGrid
{
    readonly HashSet<Vector2Int> blocked = new HashSet<Vector2Int>();
    static readonly Vector2Int[] Directions = {
        Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down
    };

    public void SetBlocked(Vector2Int cell, bool value)
    {
        if (value) blocked.Add(cell);
        else blocked.Remove(cell);
    }

    public bool CanStand(Vector2Int cell) =>
        cell.x >= -4 && cell.x <= 4 && cell.y >= -4 && cell.y <= 4 && !blocked.Contains(cell);

    // A zero-length path means the worker is already beside the tree.
    public List<Vector2Int> Route(Vector2Int start, Vector2Int tree)
    {
        var frontier = new Queue<Vector2Int>();
        var parent = new Dictionary<Vector2Int, Vector2Int> { [start] = start };
        frontier.Enqueue(start);
        while (frontier.Count > 0)
        {
            var cell = frontier.Dequeue();
            if ((cell - tree).sqrMagnitude == 1)
            {
                var path = new List<Vector2Int>();
                while (cell != start)
                {
                    path.Add(cell);
                    cell = parent[cell];
                }
                path.Reverse();
                return path;
            }
            foreach (var step in Directions)
            {
                var next = cell + step;
                if (!CanStand(next) || parent.ContainsKey(next)) continue;
                parent.Add(next, cell);
                frontier.Enqueue(next);
            }
        }
        return null;
    }
}
