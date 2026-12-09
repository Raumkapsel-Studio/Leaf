using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed class ChlorophyllBondGraph
{
    public sealed class Bond
    {
        public readonly int A;
        public readonly int B;
        public readonly LineRenderer Renderer;
        public readonly BrokenStation Repair;

        public Bond(int a, int b, LineRenderer renderer, BrokenStation repair)
        {
            A = a;
            B = b;
            Renderer = renderer;
            Repair = repair;
        }

        public int Other(int node) => node == A ? B : A;
    }

    public readonly List<Vector3> Nodes = new();
    public readonly List<Bond> Bonds = new();
    private readonly List<List<Bond>> neighbors = new();

    public ChlorophyllBondGraph(Transform root, bool includeHiddenOriginals = false)
    {
        foreach (var renderer in root.GetComponentsInChildren<LineRenderer>())
        {
            if (renderer.positionCount != 2 || (!renderer.enabled && !includeHiddenOriginals) ||
                renderer.GetComponentInParent<BrokenStation>() != null)
                continue;
            Add(End(renderer, 0), End(renderer, 1), renderer, null);
        }
        if (includeHiddenOriginals)
            return;
        foreach (var station in root.GetComponentsInChildren<BrokenStation>())
        {
            if (station.IsRepairable)
                Add(station.ConnectionStart.position, station.ConnectionEnd.position, station.mergedLine.renderer(), station);
        }
    }

    public IReadOnlyList<Bond> At(int node) => neighbors[node];

    public HashSet<int> Reach(int origin, System.Predicate<Bond> canCross)
    {
        var reached = new HashSet<int> { origin };
        var queue = new Queue<int>();
        queue.Enqueue(origin);
        while (queue.TryDequeue(out int node))
        {
            foreach (var bond in neighbors[node])
            {
                int next = bond.Other(node);
                if (canCross(bond) && reached.Add(next))
                    queue.Enqueue(next);
            }
        }
        return reached;
    }

    public int ClosestNode(Vector3 point)
    {
        int nearest = -1;
        float distance = float.PositiveInfinity;
        for (int i = 0; i < Nodes.Count; i++)
        {
            float candidateDistance = (Nodes[i] - point).sqrMagnitude;
            if (candidateDistance >= distance)
                continue;
            distance = candidateDistance;
            nearest = i;
        }
        return nearest;
    }

    private int NodeAt(Vector3 position)
    {
        int node = ClosestNode(position);
        if (node >= 0 && (Nodes[node] - position).sqrMagnitude < 0.12f * 0.12f)
            return node;
        Nodes.Add(position);
        neighbors.Add(new List<Bond>());
        return Nodes.Count - 1;
    }

    private void Add(Vector3 start, Vector3 end, LineRenderer renderer, BrokenStation station)
    {
        int a = NodeAt(start);
        int b = NodeAt(end);
        if (a == b)
            return;
        var bond = new Bond(a, b, renderer, station);
        Bonds.Add(bond);
        neighbors[a].Add(bond);
        neighbors[b].Add(bond);
    }

    public static Vector3 End(LineRenderer line, int index) =>
        line.useWorldSpace ? line.GetPosition(index) : line.transform.TransformPoint(line.GetPosition(index));
}
