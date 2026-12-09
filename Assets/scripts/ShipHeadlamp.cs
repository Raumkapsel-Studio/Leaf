using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Light))]
public sealed class ShipHeadlamp : MonoBehaviour
{
    private static readonly int SpotOrigin = Shader.PropertyToID("_LeafSpotOrigin");
    private static readonly int SpotDirection = Shader.PropertyToID("_LeafSpotDirection");
    private static readonly int SpotShape = Shader.PropertyToID("_LeafSpotShape");
    private static readonly int SpotColor = Shader.PropertyToID("_LeafSpotColor");
    [SerializeField] private Shader beamShader;

    private Light headlamp;
    private MeshRenderer beamRenderer;
    private Mesh beamMesh;
    private Material beamMaterial;

    private void Awake()
    {
        headlamp = GetComponent<Light>();
        if (beamShader == null)
            return;

        var beam = new GameObject("Headlamp mist");
        beam.layer = gameObject.layer;
        beam.transform.SetParent(transform, false);
        Vector3 scale = transform.lossyScale;
        beam.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);

        beamMesh = CreateBeamMesh(headlamp.range * 0.5f, headlamp.spotAngle);
        beam.AddComponent<MeshFilter>().sharedMesh = beamMesh;
        beamMaterial = new Material(beamShader);
        beamMaterial.SetColor("_BeamColor", headlamp.color);
        beamRenderer = beam.AddComponent<MeshRenderer>();
        beamRenderer.sharedMaterial = beamMaterial;
        beamRenderer.shadowCastingMode = ShadowCastingMode.Off;
        beamRenderer.receiveShadows = false;
        beamRenderer.enabled = headlamp.enabled;
    }

    private void Update()
    {
        if (Raumkapsel.VR.Input.GetLeftPrimaryButtonPressed())
            Toggle();
    }

    private void LateUpdate()
    {
        Vector3 origin = transform.position;
        Vector3 direction = transform.forward;
        float outer = Mathf.Cos(headlamp.spotAngle * 0.5f * Mathf.Deg2Rad);
        float inner = Mathf.Cos(headlamp.innerSpotAngle * 0.5f * Mathf.Deg2Rad);
        Shader.SetGlobalVector(SpotOrigin, new Vector4(origin.x, origin.y, origin.z, 1f / headlamp.range));
        Shader.SetGlobalVector(SpotDirection, new Vector4(direction.x, direction.y, direction.z, outer));
        Shader.SetGlobalVector(SpotShape, new Vector4(inner, headlamp.enabled ? headlamp.intensity : 0f, 0f, 0f));
        Shader.SetGlobalColor(SpotColor, headlamp.color);
    }

    private void OnDisable()
    {
        Shader.SetGlobalVector(SpotShape, Vector4.zero);
    }

    public bool IsOn => headlamp.enabled;

    public void Toggle()
    {
        headlamp.enabled = !headlamp.enabled;
        if (beamRenderer != null)
            beamRenderer.enabled = headlamp.enabled;
    }

    private void OnDestroy()
    {
        Destroy(beamMesh);
        Destroy(beamMaterial);
    }

    private static Mesh CreateBeamMesh(float length, float angle)
    {
        const int sides = 32;
        const float aperture = 0.10f;
        float slope = Mathf.Tan(0.5f * angle * Mathf.Deg2Rad);
        var vertices = new Vector3[sides * 2];
        var normals = new Vector3[vertices.Length];
        var uv = new Vector2[vertices.Length];
        var triangles = new int[sides * 6];
        for (int side = 0; side < sides; side++)
        {
            float azimuth = side * Mathf.PI * 2f / sides;
            var radial = new Vector3(Mathf.Cos(azimuth), Mathf.Sin(azimuth), 0);
            int near = side * 2;
            int far = near + 1;
            int next = (side + 1) % sides * 2;

            vertices[near] = radial * aperture;
            vertices[far] = radial * (aperture + length * slope) + Vector3.forward * length;
            normals[near] = normals[far] = (radial - Vector3.forward * slope).normalized;
            uv[far] = Vector2.up;

            int triangle = side * 6;
            triangles[triangle] = near;
            triangles[triangle + 1] = next;
            triangles[triangle + 2] = far;
            triangles[triangle + 3] = next;
            triangles[triangle + 4] = next + 1;
            triangles[triangle + 5] = far;
        }

        return new Mesh
        {
            name = "Headlamp beam",
            vertices = vertices,
            normals = normals,
            uv = uv,
            triangles = triangles
        };
    }
}
