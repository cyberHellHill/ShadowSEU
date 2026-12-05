using System.Collections.Generic;
using UnityEngine;

namespace ShadowSEU
{
    // The authored campus is assembled at runtime. Search its actual collision surfaces, including stairs.
    internal sealed class ShadowScoutingRoute
    {
        private const float Cell = .82f;
        private const int NodeLimit = 28000;
        private const int WorkPerFrame = 72;
        private static readonly Vector2Int[] Directions = {
            Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down,
            new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1)
        };

        private sealed class Node
        {
            internal Vector3 point;
            internal Vector2Int cell;
            internal Node parent;
            internal float cost;
        }

        private readonly CharacterController body;
        private readonly Vector3 origin;
        private readonly Vector3 goal;
        private readonly SortedSet<(float score, int index)> frontier = new SortedSet<(float, int)>();
        private readonly Dictionary<Vector3Int, Node> best = new Dictionary<Vector3Int, Node>();
        private readonly List<Node> entries = new List<Node>();
        private readonly List<Vector3> route = new List<Vector3>();
        private bool checkedDirect;

        internal ShadowScoutingRoute(CharacterController body, Vector3 goal)
        {
            this.body = body;
            this.goal = goal;
            origin = body.transform.position;
            Add(new Node { point = origin });
        }

        internal enum State { Searching, Ready, Blocked }

        internal State Advance(List<Vector3> result)
        {
            if (!checkedDirect)
            {
                checkedDirect = true;
                if (ClearWalk(origin, goal, body))
                {
                    result.Add(goal);
                    return State.Ready;
                }
            }

            for (int count = 0; count < WorkPerFrame && frontier.Count > 0; count++)
            {
                var next = frontier.Min;
                frontier.Remove(next);
                Node node = entries[next.index];
                if (best[Key(node)] != node) continue;
                if ((node.point - goal).sqrMagnitude < 2.65f && ClearWalk(node.point, goal, body))
                {
                    CopyRoute(node, result);
                    return State.Ready;
                }
                if (entries.Count >= NodeLimit) return State.Blocked;
                foreach (Vector2Int direction in Directions)
                {
                    Vector2Int cell = node.cell + direction;
                    var point = new Vector3(origin.x + cell.x * Cell, node.point.y, origin.z + cell.y * Cell);
                    if (!TryStand(point, body, out point) || !ClearWalk(node.point, point, body)) continue;
                    var candidate = new Node { point = point, cell = cell, parent = node,
                        cost = node.cost + Vector3.Distance(node.point, point) };
                    if (!best.TryGetValue(Key(candidate), out Node old) || candidate.cost + .005f < old.cost)
                        Add(candidate);
                }
            }
            return frontier.Count == 0 ? State.Blocked : State.Searching;
        }

        private static Vector3Int Key(Node node) => new Vector3Int(node.cell.x, node.cell.y, Mathf.RoundToInt(node.point.y / .18f));

        private void Add(Node node)
        {
            best[Key(node)] = node;
            frontier.Add((node.cost + Vector3.Distance(node.point, goal) * 1.22f, entries.Count));
            entries.Add(node);
        }

        private void CopyRoute(Node node, List<Vector3> result)
        {
            for (; node.parent != null; node = node.parent) route.Add(node.point);
            route.Reverse();
            route.Add(goal);
            Vector3 from = origin;
            for (int first = 0; first < route.Count;)
            {
                int last = Mathf.Min(first + 6, route.Count - 1);
                while (last > first && !ClearWalk(from, route[last], body)) last--;
                from = route[last];
                result.Add(from);
                first = last + 1;
            }
        }

        internal static bool TryStand(Vector3 at, CharacterController body, out Vector3 position)
        {
            position = at;
            if (at.x < CampusReconstruction.MinX || at.x > CampusReconstruction.MaxX ||
                at.z < CampusReconstruction.MinZ || at.z > CampusReconstruction.MaxZ) return false;
            if (!Physics.Raycast(at + Vector3.up * .43f, Vector3.down, out var hit, .95f, 1,
                QueryTriggerInteraction.Ignore) || hit.normal.y < .67f) return false;
            position.y = hit.point.y + body.height * .5f - body.center.y + body.skinWidth;
            return true;
        }

        internal static bool ClearWalk(Vector3 from, Vector3 to, CharacterController body)
        {
            int samples = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(new Vector2(from.x, from.z),
                new Vector2(to.x, to.z)) / .40f));
            Vector3 previous = from;
            for (int step = 1; step <= samples; step++)
            {
                Vector3 at = Vector3.Lerp(from, to, (float)step / samples);
                at.y = previous.y;
                if (!TryStand(at, body, out Vector3 standing) || standing.y - previous.y > body.stepOffset + .04f ||
                    previous.y - standing.y > .40f || !ShadowRoutePlanner.ClearBody(previous, standing, body)) return false;
                previous = standing;
            }
            return Mathf.Abs(previous.y - to.y) < .27f;
        }
    }
}
