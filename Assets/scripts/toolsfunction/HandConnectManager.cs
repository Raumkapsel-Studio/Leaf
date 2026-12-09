using UnityEngine;

public class HandConnectManager : MonoBehaviour
{
    [SerializeField] private TrggleCheck leftcheck;
    [SerializeField] private TrggleCheck rightcheck;

    [SerializeField] private GameObject connectpanel;
    [SerializeField] private AlmaFollow alma;

    private bool connectallowed = false;

    private void Start() {
        if (Raumkapsel.VR.Configuration.IsVrActive())
            enabled = false;
    }

    void Update()  {
        var station = leftcheck.BrokStat;
        if (leftcheck.handConnect && rightcheck.handConnect && station != null && station == rightcheck.BrokStat) {
            if(!connectallowed) {
                connectpanel.GetComponent<ConnectManager>().GetBrokenStation(station);
                if (alma != null)
                    alma.SetRepairDisplay(true);
                connectpanel.SetActive(true);
                connectallowed = true;
            }
        } else {
            ClosePanel();
        }
    }

    private void OnDisable() => ClosePanel();

    private void ClosePanel() {
        if (connectpanel != null && connectpanel.activeSelf)
            connectpanel.SetActive(false);
        if (connectallowed && alma != null)
            alma.SetRepairDisplay(false);
        connectallowed = false;
    }

    public void ConnectpanelReset() {
        ClosePanel();
    }
}
