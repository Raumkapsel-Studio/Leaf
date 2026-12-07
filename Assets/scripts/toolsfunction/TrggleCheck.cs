using UnityEngine;


public class TrggleCheck : MonoBehaviour
{
    [Header("Connection State")]
    [NonReorderable] public bool handConnect = false;

    private Collider _brokenCollider;
    public BrokenStation BrokStat;
    private bool isColliding = false;

    public struct ConnectInfo {
        public bool isConnected;
        public LineRenderer brokenLine;
        public BrokenStation brokenStation;
    }

    public ConnectInfo CheckConnect() {
        if (isColliding && _brokenCollider != null) {
            var line = _brokenCollider.GetComponentInParent<LineRenderer>();
            var station = _brokenCollider.GetComponentInParent<BrokenStation>();
            if (line != null && station != null) {
                handConnect = true;
                BrokStat = station;
                return new ConnectInfo { isConnected = true, brokenLine = line, brokenStation = station };
            }
        }

        return new ConnectInfo { isConnected = false, brokenLine = null, brokenStation = null };
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Broken"))
        {
            _brokenCollider = other;
            isColliding = true;
        }
    }


    private void OnTriggerExit(Collider other)
    {
        if (other == _brokenCollider)
        {
            isColliding = false;
        }
    }

    public void TriggerReset()
    {
        isColliding = false;
        _brokenCollider = null;

        handConnect = false;

        BrokStat = null;
    }
}

