using UnityEngine;
using System.Collections.Generic;


public class TrggleCheck : MonoBehaviour
{
    [Header("Connection State")]
    [NonReorderable] public bool handConnect = false;

    private readonly HashSet<Collider> nearbyEnds = new();
    public BrokenStation BrokStat;

    public struct ConnectInfo {
        public bool isConnected;
        public LineRenderer brokenLine;
        public BrokenStation brokenStation;
        public Line strand;
    }

    public ConnectInfo CheckConnect() {
        bool vr = Raumkapsel.VR.Configuration.IsVrActive();
        Line nearest = null;
        BrokenStation nearestStation = null;
        float nearestDistance = float.PositiveInfinity;
        foreach (Collider candidate in nearbyEnds) {
            if (candidate == null || !candidate.enabled || !candidate.gameObject.activeInHierarchy)
                continue;
            var line = candidate.GetComponentInParent<Line>();
            var station = candidate.GetComponentInParent<BrokenStation>();
            if (line == null || line.end == null || station == null || station.isFixed() ||
                (vr && !station.CanGrab(line)))
                continue;
            float distance = (transform.position - line.end.position).sqrMagnitude;
            if (distance >= nearestDistance)
                continue;
            nearestDistance = distance;
            nearest = line;
            nearestStation = station;
        }

        if (nearest == null || (vr && !nearestStation.TryGrab(nearest, this)))
            return default;

        handConnect = true;
        BrokStat = nearestStation;
        return new ConnectInfo {
            isConnected = true, brokenLine = nearest.renderer(), brokenStation = nearestStation, strand = nearest
        };
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Broken"))
            nearbyEnds.Add(other);
    }

    private void OnTriggerStay(Collider other) => OnTriggerEnter(other);

    private void OnTriggerExit(Collider other) => nearbyEnds.Remove(other);

    public void TriggerReset()
    {
        if (BrokStat != null)
            BrokStat.Release(this);
        handConnect = false;
        BrokStat = null;
    }

    private void OnDisable() {
        TriggerReset();
        nearbyEnds.Clear();
    }
}

