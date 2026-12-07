using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Light))]
public sealed class ShipHeadlamp : MonoBehaviour
{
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
        if (!Raumkapsel.VR.Input.GetLeftSecondaryButtonPressed())
            return;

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
