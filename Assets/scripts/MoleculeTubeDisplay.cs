using UnityEngine;

[DefaultExecutionOrder(5)]
public sealed class MoleculeTubeDisplay : MonoBehaviour
{
    [SerializeField] private Shader tubeShader;
    [SerializeField] private Material animatedLineMaterial;
    private Mesh cylinder;
    private Material material;

    private void Start()
    {
        if (tubeShader == null)
            return;
        cylinder = CreateCylinder();
        material = new Material(tubeShader) { enableInstancing = true };
        if (animatedLineMaterial != null)
        {
            material.mainTexture = animatedLineMaterial.mainTexture;
            material.SetFloat("_ScrollSpeed", animatedLineMaterial.GetFloat("_ScrollSpeed"));
        }
        foreach (var line in FindObjectsByType<LineRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (line.gameObject.scene != gameObject.scene || !line.enabled ||
                line.positionCount != 2 || !IsMoleculeBond(line))
                continue;
            line.gameObject.AddComponent<MoleculeTube>().Initialize(line, cylinder, material);
        }
    }

    private bool IsMoleculeBond(LineRenderer line)
    {
        if (line.transform.IsChildOf(transform) || line.GetComponentInParent<BrokenStation>() != null)
            return true;
        for (Transform ancestor = line.transform.parent; ancestor != null; ancestor = ancestor.parent)
        {
            if (ancestor.name == "connections")
                return true;
        }
        return false;
    }

    private void OnDestroy()
    {
        Destroy(cylinder);
        Destroy(material);
    }

    private static Mesh CreateCylinder()
    {
        const int sides = 12;
        var vertices = new Vector3[(sides + 1) * 2];
        var uv = new Vector2[vertices.Length];
        var triangles = new int[sides * 6];

        for (int side = 0; side <= sides; side++)
        {
            float angle = side * Mathf.PI * 2f / sides;
            var outward = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * 0.5f;
            int current = side * 2;
            vertices[current] = outward + Vector3.back * 0.5f;
            vertices[current + 1] = outward + Vector3.forward * 0.5f;
            float around = (float)side / sides;
            uv[current] = new Vector2(0f, around);
            uv[current + 1] = new Vector2(1f, around);
            if (side == sides)
                break;

            int next = current + 2;
            int t = side * 6;
            triangles[t] = current;
            triangles[t + 1] = next;
            triangles[t + 2] = current + 1;
            triangles[t + 3] = next;
            triangles[t + 4] = next + 1;
            triangles[t + 5] = current + 1;
        }

        return new Mesh
        {
            name = "Molecule tube cylinder",
            vertices = vertices,
            uv = uv,
            triangles = triangles
        };
    }
}
