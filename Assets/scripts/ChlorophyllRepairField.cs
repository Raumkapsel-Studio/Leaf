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

    private sealed class Cluster
    {
        private readonly BrokenStation[] stations;
        private readonly ChlorophyllBondGraph graph;
        private readonly ChlorophyllBondGraph.Bond seed;
        private readonly (Renderer renderer, int node)[] atoms;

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
            var properties = new MaterialPropertyBlock();
            foreach (var bond in graph.Bonds)
                Tint(bond.Renderer, bond == seed ||
                    (carriesRepair && reached.Contains(bond.A) && reached.Contains(bond.B)), properties);
            foreach (var (renderer, node) in atoms)
                Tint(renderer, carriesRepair && reached.Contains(node), properties);
        }

        private static bool Intact(ChlorophyllBondGraph.Bond bond) => bond.Repair == null;

        private static void Tint(Renderer renderer, bool green, MaterialPropertyBlock properties)
        {
            var material = renderer.sharedMaterial;
            if (material == null)
                return;
            int property = material.HasProperty(BaseColorProperty) ? BaseColorProperty : ColorProperty;
            if (!material.HasProperty(property))
                return;
            Color tint = green ? LineMergeAnimation.RepairedColor : LineMergeAnimation.BrokenColor;
            tint.a = material.GetColor(property).a;
            renderer.GetPropertyBlock(properties);
            properties.SetColor(property, tint);
            renderer.SetPropertyBlock(properties);
            MoleculeTube.RefreshColor(renderer);
        }
    }
}
