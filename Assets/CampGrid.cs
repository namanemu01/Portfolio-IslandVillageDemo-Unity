using System.Collections.Generic;
using UnityEngine;

public sealed class CampGrid
{
    readonly HashSet<Vector2Int> blocked = new HashSet<Vector2Int>();
    readonly List<House> houses = new List<House>();
    static readonly Vector2Int[] Directions = {
        Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down
    };

    public void SetBlocked(Vector2Int cell, bool value)
    {
        if (value) blocked.Add(cell);
        else blocked.Remove(cell);
    }

    public bool CanStand(Vector2Int cell)
    {
        if (cell.x < -4 || cell.x > 4 || cell.y < -4 || cell.y > 4 || blocked.Contains(cell))
            return false;
        foreach (var house in houses)
            if (house.plot.Contains(cell)) return false;
        return true;
    }

    // Preview only. Test the route with the future walls already blocking movement.
    public enum Site { Blocked, NoAccess, NeedWood, Ready, NoWorker }

    // Committed houses remain independent of terrain and resource removal.
    public readonly struct House
    {
        public readonly RectInt plot;
        public readonly Vector2Int door;
        public House(RectInt plot, Vector2Int door)
        {
            this.plot = plot;
            this.door = door;
        }
    }

    // Only after validation or restoring an already paid plan.
    public void ReserveHouse(House house) => houses.Add(house);
    internal void ReplaceHouse(int index, House house) => houses[index] = house;

    public Site PreviewPlacement(House candidate, IReadOnlyList<Vector2Int> residents, int movingIndex = -1)
        => PreviewPlacement(candidate,residents,movingIndex,out _);

    internal Site PreviewPlacement(House candidate, IReadOnlyList<Vector2Int> residents, int movingIndex,
        out CampGrid future)
    {
        future = new CampGrid();
        if (movingIndex < -1 || movingIndex >= houses.Count) return Site.Blocked;
        future.blocked.UnionWith(blocked);
        var doors = new HashSet<Vector2Int>();
        for (int i=0; i<=houses.Count; i++)
        {
            if (i==movingIndex) continue;
            var house = i==houses.Count ? candidate : houses[i];
            RectInt plot = house.plot;
            if (plot.width<1 || plot.height<1 || plot.width>9 || plot.height>9 ||
                !future.CanStand(plot.min) || !future.CanStand(plot.max-Vector2Int.one))
                return Site.Blocked;
            foreach (var cell in plot.allPositionsWithin)
            {
                if (!future.CanStand(cell)) return Site.Blocked;
                future.SetBlocked(cell,true);
            }
            if (plot.Contains(house.door) ||
                !System.Array.Exists(Directions, step => plot.Contains(house.door+step)))
                return Site.NoAccess;
            doors.Add(house.door);
        }

        // As in A4, each door needs a path from at least one resident.
        var seen = new HashSet<Vector2Int>();
        var queue = new Queue<Vector2Int>();
        foreach (var start in residents)
        {
            if (!future.CanStand(start)) return Site.Blocked;
            if (seen.Add(start)) queue.Enqueue(start);
        }
        while (queue.Count>0)
        {
            var cell = queue.Dequeue();
            doors.Remove(cell);
            if (doors.Count==0) return Site.Ready;
            foreach (var step in Directions)
            {
                var next = cell+step;
                if (future.CanStand(next) && seen.Add(next)) queue.Enqueue(next);
            }
        }
        return Site.NoAccess;
    }

    public Site CheckHut(RectInt plot, Vector2Int door, int wood, int cost, IEnumerable<Vector2Int> residents)
    {
        if (plot.width < 3 || plot.height < 1 || cost <= 0 ||
            door.y != plot.yMin-1 || door.x <= plot.xMin || door.x >= plot.xMax-1)
            return Site.Blocked;
        var preview = new CampGrid();
        preview.blocked.UnionWith(blocked);
        preview.houses.AddRange(houses);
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
    public List<Vector2Int> Route(Vector2Int start, Vector2Int tree, bool exact=false)
    {
        var frontier = new Queue<Vector2Int>();
        var parent = new Dictionary<Vector2Int, Vector2Int> { [start] = start };
        frontier.Enqueue(start);
        while (frontier.Count > 0)
        {
            var cell = frontier.Dequeue();
            if ((cell - tree).sqrMagnitude == (exact ? 0 : 1))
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
