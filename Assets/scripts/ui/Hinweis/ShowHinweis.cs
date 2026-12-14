using UnityEngine;
using System.Collections;
using UnityEngine.UI;


public class ShowHinweis : DistanceCheck
{
    [SerializeField] private HinweisManager hinweismanager;
    [SerializeField] private HinweisDetail hinweiscode;

    [SerializeField] private AlmaFollow _alma;


    public bool IsDiscovered { get; private set; }
    public bool IsKnowledgePoint => hinweiscode != null && hinweismanager != null && _alma != null;
    private BatteryManager batterymanager;
    public void PlayDiscoveryWave() => StartCoroutine(DiscoveryWave());


    private void Start()
    {
        
        batterymanager = FindAnyObjectByType<BatteryManager>();
    }

    protected override void OnEnterRadius()
    {
        if (!IsKnowledgePoint)
            return;
        hinweismanager.AssignTexts(hinweiscode.HinweisTxt);
        hinweiscode.UnlockAchivement();

        if (!IsDiscovered)
        {
            IsDiscovered = true;
            batterymanager?.GetHinweisEnergy();
            PlayDiscoveryWave();
        }

        _alma.ShowKnowledge(true);
    }

    protected override void OnExitRadius()
    {
        if (!IsKnowledgePoint)
            return;
        hinweismanager.Reset();
        _alma.ShowKnowledge(false);
    }

    private IEnumerator DiscoveryWave()
    {
        var wave = new GameObject("Entdeckungswelle");
        wave.layer = gameObject.layer;
        wave.transform.SetParent(transform, false);
        wave.transform.position = transform.position;
        Camera viewer = Camera.main;
        if (viewer != null)
            wave.transform.rotation = viewer.transform.rotation;
        var ring = wave.AddComponent<LineRenderer>();
        ring.sharedMaterial = Graphic.defaultGraphicMaterial;
        ring.alignment = LineAlignment.TransformZ;
        ring.useWorldSpace = true;
        ring.loop = true;
        ring.positionCount = 64;

        var points = new Vector3[ring.positionCount];
        const float duration = 0.62f;
        for (float time = 0f; time < duration; time += Time.unscaledDeltaTime)
        {
            float t = time / duration;
            float ease = 1f - (1f - t) * (1f - t);
            float reach = Mathf.Lerp(0.55f, Mathf.Max(4f, radius * 1.8f), ease);
            Color color = Color.Lerp(new Color(1f, 0.93f, 1f), new Color(1f, 0.26f, 0.66f), t);
            color.a = (1f - t) * (1f - t);
            ring.startColor = ring.endColor = color;
            ring.widthMultiplier = Mathf.Lerp(0.24f, 0.035f, ease);
            for (int i = 0; i < points.Length; i++)
            {
                float angle = i * 2f * Mathf.PI / points.Length;
                points[i] = wave.transform.position +
                    (wave.transform.right * Mathf.Cos(angle) + wave.transform.up * Mathf.Sin(angle)) * reach;
            }
            ring.SetPositions(points);
            yield return null;
        }
        Destroy(wave);
    }

    protected override void OnInsideRadiusUpdate()
    {
        //Debug.Log("Inside...");
    }

}
