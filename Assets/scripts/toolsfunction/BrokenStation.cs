using System;
using UnityEngine;

public class BrokenStation : MonoBehaviour {
    [Header("Broken Line Transforms")]
    [SerializeField] private Transform _brokenStart;
    [SerializeField] private Transform _brokenEnd;
    [SerializeField] private Transform _lights;
    [SerializeField, Min(0.01f)] private float snapDistance = 0.35f;
    [SerializeField, Min(1f)] private float maxStretch = 1.65f;

    public Line mergedLine;
    public Line lineA;
    public Line lineB;

    private LineMergeAnimation linemerge;
    private BatteryManager batterymanager;
    private bool isconnected = false;
    private TrggleCheck ownerA;
    private TrggleCheck ownerB;
    private Vector3 restA;
    private Vector3 restB;
    private Vector3 armBaseA;
    private Vector3 armBaseB;
    private float armReachA;
    private float armReachB;
    private float widestHandGap;

    public event Action Repaired;

    public bool IsRepairable => mergedLine != null && lineA != null && lineB != null &&
        _brokenStart != null && _brokenEnd != null;
    public Transform ConnectionStart => _brokenStart;
    public Transform ConnectionEnd => _brokenEnd;
    public bool IsJoined => mergedLine != null && mergedLine.gameObject.activeSelf;

    private void Start() {
        batterymanager = FindAnyObjectByType<BatteryManager>();
        linemerge = GetComponent<LineMergeAnimation>();

        if (!IsRepairable) return;

        // properly sets start+end for broken lines
        applyBrokenConnections();
        restA = lineA.end.localPosition;
        restB = lineB.end.localPosition;

        // start merged line disabled
        mergedLine.gameObject.SetActive(false);

        // start broken parts enabled
        lineA.gameObject.SetActive(true);
        lineB.gameObject.SetActive(true);
        linemerge?.ShowBrokenColors();
    }

    public void setRepairedConnection() {
        mergedLine.gameObject.SetActive(true);
        lineA.gameObject.SetActive(false);
        lineB.gameObject.SetActive(false);
        Repaired?.Invoke();
    }

    public bool isFixed() {
        return isconnected || (mergedLine != null && mergedLine.gameObject.activeSelf);
    }

    public bool CanGrab(Line line) =>
        IsRepairable && !isFixed() && line != null &&
        ((line == lineA && ownerA == null) || (line == lineB && ownerB == null));

    public bool TryGrab(Line line, TrggleCheck hand) {
        if (!CanGrab(line))
            return false;
        if (line == lineA)
            ownerA = hand;
        else
            ownerB = hand;
        return true;
    }

    public void MoveEnd(Line line, Vector3 target, Vector3 armBase, float armReach) {
        if (line == lineA) {
            armBaseA = armBase;
            armReachA = armReach;
        } else {
            armBaseB = armBase;
            armReachB = armReach;
        }
        Vector3 rest = RestPosition(line, line == lineA ? restA : restB);
        float maxLength = Vector3.Distance(line.start.position, rest) * maxStretch;
        line.end.position = line.start.position + Vector3.ClampMagnitude(target - line.start.position, maxLength);
        line.applyPositions();
    }

    public void Release(TrggleCheck hand) {
        if (ownerA == hand) {
            ownerA = null;
            armReachA = 0f;
            widestHandGap = 0f;
            RestoreEnd(lineA, restA);
        }
        if (ownerB == hand) {
            ownerB = null;
            armReachB = 0f;
            widestHandGap = 0f;
            RestoreEnd(lineB, restB);
        }
    }

    private static Vector3 RestPosition(Line line, Vector3 localPosition) =>
        line.end.parent != null ? line.end.parent.TransformPoint(localPosition) : localPosition;

    private void RestoreEnd(Line line, Vector3 rest) {
        if (isFixed())
            return;
        line.end.localPosition = rest;
        line.applyPositions();
    }

    private void LateUpdate() {
        if (ownerA == null || ownerB == null || isFixed())
            return;
        GuideEndsTogether();
        if ((lineA.end.position - lineB.end.position).sqrMagnitude <= snapDistance * snapDistance)
            StartRepair(true);
    }

    private void GuideEndsTogether() {
        if (armReachA <= 0f || armReachB <= 0f ||
            !Raumkapsel.VR.Input.TryGetHandPosition(Raumkapsel.VR.Input.LeftHand, out Vector3 left) ||
            !Raumkapsel.VR.Input.TryGetHandPosition(Raumkapsel.VR.Input.RightHand, out Vector3 right))
            return;

        float gap = Vector3.Distance(left, right);
        widestHandGap = Mathf.Max(widestHandGap, gap);
        float closure = Mathf.Min(Mathf.InverseLerp(0.38f, 0.19f, gap),
            Mathf.InverseLerp(0.035f, 0.10f, widestHandGap - gap));
        if (closure <= 0f)
            return;

        Vector3 seam = mergedLine.center();
        const float guideRange = 1.8f;
        if (Vector3.Distance(lineA.end.position, seam) > guideRange ||
            Vector3.Distance(lineB.end.position, seam) > guideRange ||
            Vector3.Distance(armBaseA, seam) > armReachA ||
            Vector3.Distance(armBaseB, seam) > armReachB)
            return;

        float blend = Mathf.SmoothStep(0f, 1f, closure);
        lineA.end.position = Vector3.Lerp(lineA.end.position, seam, blend);
        lineB.end.position = Vector3.Lerp(lineB.end.position, seam, blend);
        lineA.applyPositions();
        lineB.applyPositions();
    }

    [ContextMenu("Random Break Point")]
    private void applyBrokenConnections() {
        transform.position = Vector3.Lerp(_brokenStart.position, _brokenEnd.position, 0.5f);

        // prepare merged line
        mergedLine.start = _brokenStart;
        mergedLine.end = _brokenEnd;
        mergedLine.applyPositions();

        lineA.start = mergedLine.start;
        lineB.start = mergedLine.end;

        // now set random mid points
        Vector3 breakPointA = Vector3.Lerp(mergedLine.start.position, mergedLine.end.position, 0.35f);
        Vector3 breakPointB = Vector3.Lerp(mergedLine.start.position, mergedLine.end.position, 0.65f);

        lineA.end.position = breakPointA;
        lineB.end.position = breakPointB;

        lineA.applyPositions();
        lineB.applyPositions();

        // set point light position
        _lights.position = mergedLine.center() + Vector3.up;
    }

    public void startRepair() => StartRepair(false);

    private void StartRepair(bool direct) {
        if (isconnected) return;
        isconnected = true;
        if (direct) {
            Raumkapsel.VR.Input.Pulse(Raumkapsel.VR.Input.LeftHand, 0.90f, 0.46f);
            Raumkapsel.VR.Input.Pulse(Raumkapsel.VR.Input.RightHand, 0.90f, 0.46f);
        }

        if (linemerge != null)
            linemerge.Play(direct);
        else
            setRepairedConnection();

        // play success sound
        GetComponent<AudioSource>()?.Play();

        batterymanager?.GetConnectEnergy();
    }
}
