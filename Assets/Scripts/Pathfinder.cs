using System.Collections.Generic;
using UnityEngine;

/// Απλό A* πάνω σε πλέγμα, ώστε οι φρουροί να βρίσκουν δρόμο γύρω από τους τοίχους
/// όταν "ακούν" τον παίκτη χωρίς να τον βλέπουν.
public static class Pathfinder
{
    const float Cell = 1f;
    const float MinX = -20f, MinZ = -12f;
    const int W = 40, H = 24;

    static readonly bool[,] _blocked = new bool[W, H];
    static bool _built;

    public static void Build((Vector3 center, Vector3 size)[] walls, float margin)
    {
        for (int x = 0; x < W; x++)
        {
            for (int z = 0; z < H; z++)
            {
                float px = MinX + (x + 0.5f) * Cell;
                float pz = MinZ + (z + 0.5f) * Cell;
                bool blocked = false;
                foreach (var w in walls)
                {
                    if (Mathf.Abs(px - w.center.x) <= w.size.x * 0.5f + margin &&
                        Mathf.Abs(pz - w.center.z) <= w.size.z * 0.5f + margin)
                    {
                        blocked = true;
                        break;
                    }
                }
                _blocked[x, z] = blocked;
            }
        }
        _built = true;
    }

    static int Cx(float x) { return Mathf.Clamp(Mathf.FloorToInt((x - MinX) / Cell), 0, W - 1); }
    static int Cz(float z) { return Mathf.Clamp(Mathf.FloorToInt((z - MinZ) / Cell), 0, H - 1); }
    static Vector3 Center(int x, int z) { return new Vector3(MinX + (x + 0.5f) * Cell, 0f, MinZ + (z + 0.5f) * Cell); }

    static Vector2Int Nearest(int x, int z)
    {
        if (!_blocked[x, z]) return new Vector2Int(x, z);
        for (int r = 1; r <= 4; r++)
            for (int dx = -r; dx <= r; dx++)
                for (int dz = -r; dz <= r; dz++)
                {
                    int nx = x + dx, nz = z + dz;
                    if (nx < 0 || nz < 0 || nx >= W || nz >= H) continue;
                    if (!_blocked[nx, nz]) return new Vector2Int(nx, nz);
                }
        return new Vector2Int(-1, -1);
    }

    static float Heuristic(int x, int z, Vector2Int goal)
    {
        float dx = Mathf.Abs(x - goal.x), dz = Mathf.Abs(z - goal.y);
        return (dx + dz) + (1.414f - 2f) * Mathf.Min(dx, dz);
    }

    /// Επιστρέφει λίστα σημείων από τη θέση "from" ως τη "to". Κενή λίστα αν δεν υπάρχει δρόμος.
    public static List<Vector3> FindPath(Vector3 from, Vector3 to)
    {
        var result = new List<Vector3>();
        if (!_built) return result;

        var start = Nearest(Cx(from.x), Cz(from.z));
        var goal = Nearest(Cx(to.x), Cz(to.z));
        if (start.x < 0 || goal.x < 0) return result;

        var g = new float[W, H];
        var f = new float[W, H];
        var closed = new bool[W, H];
        var parent = new Vector2Int[W, H];
        for (int x = 0; x < W; x++)
            for (int z = 0; z < H; z++)
            {
                g[x, z] = float.MaxValue;
                parent[x, z] = new Vector2Int(-1, -1);
            }

        var open = new SortedSet<(float f, int id)>();
        g[start.x, start.y] = 0f;
        f[start.x, start.y] = Heuristic(start.x, start.y, goal);
        open.Add((f[start.x, start.y], start.y * W + start.x));

        while (open.Count > 0)
        {
            var cur = open.Min;
            open.Remove(cur);
            int cx = cur.id % W, cz = cur.id / W;
            if (closed[cx, cz]) continue;
            closed[cx, cz] = true;
            if (cx == goal.x && cz == goal.y) break;

            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dz = -1; dz <= 1; dz++)
                {
                    if (dx == 0 && dz == 0) continue;
                    int nx = cx + dx, nz = cz + dz;
                    if (nx < 0 || nz < 0 || nx >= W || nz >= H) continue;
                    if (_blocked[nx, nz] || closed[nx, nz]) continue;
                    if (dx != 0 && dz != 0 && (_blocked[cx + dx, cz] || _blocked[cx, cz + dz])) continue;

                    float ng = g[cx, cz] + ((dx != 0 && dz != 0) ? 1.414f : 1f);
                    if (ng < g[nx, nz])
                    {
                        int nid = nz * W + nx;
                        if (g[nx, nz] != float.MaxValue) open.Remove((f[nx, nz], nid));
                        g[nx, nz] = ng;
                        parent[nx, nz] = new Vector2Int(cx, cz);
                        f[nx, nz] = ng + Heuristic(nx, nz, goal);
                        open.Add((f[nx, nz], nid));
                    }
                }
            }
        }

        if (!closed[goal.x, goal.y]) return result;   // δεν βρέθηκε δρόμος

        var cell = goal;
        while (!(cell.x == start.x && cell.y == start.y))
        {
            result.Add(Center(cell.x, cell.y));
            cell = parent[cell.x, cell.y];
            if (cell.x < 0) { result.Clear(); return result; }
        }
        result.Add(Center(start.x, start.y));
        result.Reverse();
        result[result.Count - 1] = new Vector3(to.x, 0f, to.z);
        return result;
    }
}
