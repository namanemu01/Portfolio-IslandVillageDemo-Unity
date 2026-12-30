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

    // Preview only. Test the route with the future walls already blocking movement.
    public enum Site { Blocked, NoAccess, NeedWood, Ready }

    public Site CheckHut(RectInt plot, Vector2Int door, int wood, int cost, IEnumerable<Vector2Int> residents)
    {
        if (plot.width < 3 || plot.height < 1 || cost <= 0 ||
            door.y != plot.yMin-1 || door.x <= plot.xMin || door.x >= plot.xMax-1)
            return Site.Blocked;
        var preview = new CampGrid();
        preview.blocked.UnionWith(blocked);
        foreach (var cell in plot.allPositionsWithin)
        {
            if (!CanStand(cell)) return Site.Blocked;
            preview.SetBlocked(cell,true);
        }
        if (!preview.CanStand(door)) return Site.NoAccess;
        bool reachable = false;
        foreach (var start in residents)
        {
            if (plot.Contains(start)) return Site.Blocked;
            // The wall cell above the door has exactly one walkable neighbour.
            if (preview.CanStand(start) && preview.Route(start,door+Vector2Int.up) != null)
                reachable = true;
        }
        if (!reachable) return Site.NoAccess;
        return wood < cost ? Site.NeedWood : Site.Ready;
    }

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
