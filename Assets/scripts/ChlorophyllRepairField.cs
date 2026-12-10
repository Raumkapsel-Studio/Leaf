using System.Linq;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(10)]
public sealed class ChlorophyllRepairField : MonoBehaviour
{
    private static readonly int ColorProperty = Shader.PropertyToID("_Color");
    private static readonly int BaseColorProperty = Shader.PropertyToID("_BaseColor");
    private Cluster[] clusters;

    private void Start()
    {
        clusters = transform.Cast<Transform>().Select(child => new Cluster(child)).ToArray();
    }

    private void OnDestroy()
    {
        if (clusters == null)
            return;
        foreach (var cluster in clusters)
            cluster.Unsubscribe();
    }

    private void Update()
    {
        if (clusters == null)
            return;
        foreach (var cluster in clusters)
            cluster.UpdateWave(Time.time);
    }

    private sealed class Cluster
    {
        private readonly BrokenStation[] stations;
        private readonly ChlorophyllBondGraph graph;
        private readonly ChlorophyllBondGraph.Bond seed;
        private readonly (Renderer renderer, int node)[] atoms;
        private readonly HashSet<Renderer> scheduled = new();
        private readonly List<(Renderer renderer, float start)> wave = new();
        private readonly MaterialPropertyBlock properties = new();
        private const float StepDelay = 0.22f;
        private const float FadeTime = 0.9f;
        private float waveEnd;

        public Cluster(Transform root)
        {
            graph = new ChlorophyllBondGraph(root);
            var breaks = graph.Bonds.Where(bond => bond.Repair != null).ToArray();
            stations = breaks.Select(bond => bond.Repair).ToArray();
            atoms = root.GetComponentsInChildren<MeshRenderer>()
                .Where(renderer => renderer.enabled && renderer.GetComponentInParent<BrokenStation>() == null)
                .Select(renderer => ((Renderer)renderer, graph.ClosestNode(renderer.transform.position))).ToArray();
            if (stations.Length == 0)
                return;

            var firstBreak = breaks[0];
            int source = graph.Reach(firstBreak.A, Intact).Count >= graph.Reach(firstBreak.B, Intact).Count
                ? firstBreak.A : firstBreak.B;
            seed = graph.At(source).FirstOrDefault(Intact);
            foreach (var station in stations)
                station.Repaired += RefreshColor;
            foreach (var bond in graph.Bonds)
                Tint(bond.Renderer, bond == seed ? 1f : 0f, properties);
            foreach (var (renderer, _) in atoms)
                Tint(renderer, 0f, properties);
            if (seed != null)
                scheduled.Add(seed.Renderer);
            RefreshColor();
        }

        public void Unsubscribe()
        {
            foreach (var station in stations)
                station.Repaired -= RefreshColor;
        }

        private void RefreshColor()
        {
            HashSet<int> reached = seed == null ? new() : graph.Reach(seed.A, bond => Intact(bond) || bond.Repair.IsJoined);
            bool carriesRepair = graph.Bonds.Any(bond => bond.Repair != null && bond.Repair.IsJoined &&
                reached.Contains(bond.A) && reached.Contains(bond.B));
            if (!carriesRepair)
                return;

            var depth = new Dictionary<int, int> { [seed.A] = 0, [seed.B] = 0 };
            var frontier = new Queue<int>(depth.Keys);
            while (frontier.TryDequeue(out int current))
            {
                foreach (var bond in graph.At(current))
                {
                    if (!Intact(bond) && !bond.Repair.IsJoined)
                        continue;
                    int next = bond.Other(current);
                    if (depth.TryAdd(next, depth[current] + 1))
                        frontier.Enqueue(next);
                }
            }

            var additions = new List<(Renderer renderer, int depth)>();
            foreach (var bond in graph.Bonds)
                if ((Intact(bond) || bond.Repair.IsJoined) &&
                    depth.TryGetValue(bond.A, out int a) && depth.TryGetValue(bond.B, out int b) &&
                    scheduled.Add(bond.Renderer))
                    additions.Add((bond.Renderer, Mathf.Min(a, b)));
            foreach (var (renderer, node) in atoms)
                if (depth.TryGetValue(node, out int steps) && scheduled.Add(renderer))
                    additions.Add((renderer, steps));
            if (additions.Count == 0)
                return;

            int first = additions.Min(item => item.depth);
            float start = Mathf.Max(Time.time, waveEnd);
            foreach (var item in additions)
            {
                float arrival = start + (item.depth - first) * StepDelay;
                wave.Add((item.renderer, arrival));
                waveEnd = Mathf.Max(waveEnd, arrival + FadeTime);
            }
        }

        public void UpdateWave(float now)
        {
            for (int i = wave.Count - 1; i >= 0; i--)
            {
                var (renderer, start) = wave[i];
                if (now < start)
                    continue;
                float progress = Mathf.Clamp01((now - start) / FadeTime);
                Tint(renderer, Mathf.SmoothStep(0f, 1f, progress), properties);
                if (progress >= 1f)
                    wave.RemoveAt(i);
            }
        }

        private static bool Intact(ChlorophyllBondGraph.Bond bond) => bond.Repair == null;

        private static void Tint(Renderer renderer, float progress, MaterialPropertyBlock properties)
        {
            var material = renderer.sharedMaterial;
            if (material == null)
                return;
            int property = material.HasProperty(BaseColorProperty) ? BaseColorProperty : ColorProperty;
            if (!material.HasProperty(property))
                return;
            Color tint = Color.Lerp(LineMergeAnimation.BrokenColor, LineMergeAnimation.RepairedColor, progress);
            tint.a = material.GetColor(property).a;
            renderer.GetPropertyBlock(properties);
            properties.SetColor(property, tint);
            renderer.SetPropertyBlock(properties);
            MoleculeTube.RefreshColor(renderer);
        }
    }
}
