using UnityEngine;

public sealed class MoleculeTube : MonoBehaviour
{
    private static readonly int ColorProperty = Shader.PropertyToID("_Color");
    private static readonly int BaseColorProperty = Shader.PropertyToID("_BaseColor");
    private static readonly int ScrollSpeedProperty = Shader.PropertyToID("_ScrollSpeed");
    private LineRenderer source;
    private MeshRenderer tube;
    private MaterialPropertyBlock properties;
    private float baseDiameter;

    public void Initialize(LineRenderer line, Mesh mesh, Material material)
    {
        source = line;
        baseDiameter = 0.525f * line.widthMultiplier * line.widthCurve.Evaluate(0.5f);
        var visual = new GameObject("Molecule tube", typeof(MeshFilter), typeof(MeshRenderer));
        visual.layer = line.gameObject.layer;
        visual.transform.SetParent(line.transform, false);
        visual.GetComponent<MeshFilter>().sharedMesh = mesh;
        tube = visual.GetComponent<MeshRenderer>();
        tube.sharedMaterial = material;
        tube.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        tube.receiveShadows = false;
        properties = new MaterialPropertyBlock();
        UpdateGeometry();
        UpdateColor();
        source.forceRenderingOff = true;
    }

    public void UpdateGeometry()
    {
        Vector3 start = ChlorophyllBondGraph.End(source, 0);
        Vector3 end = ChlorophyllBondGraph.End(source, 1);
        Vector3 axis = end - start;
        float length = axis.magnitude;
        tube.enabled = source.enabled && length > 0.001f;
        if (!tube.enabled)
            return;

        var visual = tube.transform;
        visual.localScale = Vector3.one;
        visual.SetPositionAndRotation((start + end) * 0.5f, Quaternion.LookRotation(axis));
        Vector3 inherited = visual.lossyScale;
        float diameter = baseDiameter;
        if (!source.useWorldSpace)
            diameter *= Mathf.Abs(source.transform.lossyScale.x);
        visual.localScale = new Vector3(
            diameter / Mathf.Max(0.001f, Mathf.Abs(inherited.x)),
            diameter / Mathf.Max(0.001f, Mathf.Abs(inherited.y)),
            length / Mathf.Max(0.001f, Mathf.Abs(inherited.z)));
    }

    private void UpdateColor()
    {
        Material material = source.sharedMaterial;
        if (material == null)
            return;
        int property = material.HasProperty(BaseColorProperty) ? BaseColorProperty : ColorProperty;
        source.GetPropertyBlock(properties);
        Color color = properties.HasColor(property) ? properties.GetColor(property) :
            material.HasProperty(property) ? material.GetColor(property) : source.startColor;
        properties.Clear();
        properties.SetColor(ColorProperty, color);
        if (material.HasProperty(ScrollSpeedProperty))
            properties.SetFloat(ScrollSpeedProperty, material.GetFloat(ScrollSpeedProperty));
        tube.SetPropertyBlock(properties);
    }

    public static void RefreshColor(Renderer renderer)
    {
        if (renderer.TryGetComponent(out MoleculeTube visual))
            visual.UpdateColor();
    }
}
