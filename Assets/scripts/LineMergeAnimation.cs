using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;


public class LineMergeAnimation : MonoBehaviour {
    public static readonly Color BrokenColor = new(1f, 0.79f, 0.14f);
    public static readonly Color RepairedColor = new(0.22f, 1f, 0.26f);

    [SerializeField] private Renderer[] materialsToAnimate;

    private bool _isMerging = false;

    [SerializeField, FormerlySerializedAs("curve")] private AnimationCurve _connectAnimationCurve;

    [Header("Color Settings")]
    [SerializeField, FormerlySerializedAs("finallineColor")] private Color _finalLineColor;
    [SerializeField, FormerlySerializedAs("finalmoleColor")] private Color _finalMoleColor;

    [ContextMenu("Test Merge Animation")]
    public void play() => Play(false);

    public void Play(bool direct) {
        if (!_isMerging)
            StartCoroutine(_doMergeAnimation(direct));
    }

    public void ShowBrokenColors() {
        var station = GetComponent<BrokenStation>();
        station.lineA.renderer().material.color = BrokenColor;
        station.lineB.renderer().material.color = BrokenColor;
        foreach (var renderer in materialsToAnimate) {
            if (renderer != null)
                renderer.material.color = BrokenColor;
        }
    }

    private IEnumerator _doMergeAnimation(bool direct) {
        _isMerging = true;

        BrokenStation brokenStation = GetComponent<BrokenStation>();

        // first find center, 0.5 way between lineA start and lineB start
        Vector3 target = brokenStation.mergedLine.center();
        Vector3 lineAFrom = brokenStation.lineA.end.position;
        Vector3 lineBFrom = brokenStation.lineB.end.position;

        float time = 0.0f;
        float duration = direct ? 0.12f : 1.9f;

        var rendererA = brokenStation.lineA.renderer();
        var rendererB = brokenStation.lineB.renderer();
        Color start = rendererA.material.color;

        while (time <= duration) {
            time += Time.deltaTime;
            float nrm = Mathf.Clamp01(time / duration);

            // apply back easing for nicer animation
            float easedNrm = direct ? Mathf.SmoothStep(0f, 1f, nrm) : _connectAnimationCurve.Evaluate(nrm);
            brokenStation.lineA.end.position = Vector3.LerpUnclamped(lineAFrom, target, easedNrm);
            brokenStation.lineB.end.position = Vector3.LerpUnclamped(lineBFrom, target, easedNrm);

            brokenStation.lineA.GetComponent<Line>().applyPositions();
            brokenStation.lineB.GetComponent<Line>().applyPositions();

            // also animate color of line materials
            rendererA.material.color = Color.Lerp(start, _finalLineColor, nrm);
            rendererB.material.color = Color.Lerp(start, _finalLineColor, nrm);
            MoleculeTube.RefreshColor(rendererA);
            MoleculeTube.RefreshColor(rendererB);

            yield return new WaitForEndOfFrame();
        }


        yield return new WaitForSeconds(0.033f);

        // this also enables the merged line particles, set the edge orientation correctly
        var joined = brokenStation.mergedLine.renderer();
        joined.material.color = _finalLineColor;
        MoleculeTube.RefreshColor(joined);
        brokenStation.setRepairedConnection();

        // set the particle position to match line center
        ParticleSystem ps = brokenStation.mergedLine.GetComponentInChildren<ParticleSystem>();
        if (ps != null)
            ps.transform.position = target;

        // only thing left is to interpolate remaining molecule parts to final color
        Renderer[] affected = materialsToAnimate.Where(renderer => renderer != null).ToArray();
        Material[] materials = affected.Select(renderer => renderer.material).ToArray();
        if (materials.Length == 0)
            yield break;
        Color[] originalColors = materials.Select(material => material.color).ToArray();
        float[] distances = affected.Select(renderer => Vector3.Distance(renderer.bounds.center, target)).ToArray();
        float farthest = Mathf.Max(0.01f, distances.Max());

        time = 0.0f;
        const float waveTravel = 3.2f;
        const float fadeDuration = 1.15f;
        while (time <= waveTravel + fadeDuration) {
            time += Time.deltaTime;

            for (int i = 0; i < materials.Length; i++) {
                float delay = waveTravel * distances[i] / farthest;
                float nrm = Mathf.Clamp01((time - delay) / fadeDuration);
                materials[i].color = Color.Lerp(originalColors[i], _finalMoleColor, Raumkapsel.Ease.CubicInOut(nrm));
                MoleculeTube.RefreshColor(affected[i]);
            }

            yield return new WaitForEndOfFrame();
        }

        // just some more waiting time TODO: remove?
        yield return new WaitForSeconds(2.5f);
    }
}
