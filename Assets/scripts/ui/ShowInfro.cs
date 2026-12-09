using UnityEngine;
using UnityEngine.Rendering;


public class ShowInfro : DistanceCheck
{
    [SerializeField] private GameObject Infropannel;
    [SerializeField] private GameObject targetpannel;

    [SerializeField] private AlmaFollow _alma;


    private bool isenergyget;


    private void Start() {
        if (Raumkapsel.VR.Configuration.IsVrActive() &&
            (_alma == null || GetComponentInParent<BrokenStation>() != null)) {
            enabled = false;
            return;
        }
        if (target == null) {
            target = PlayerMovement.GetPlayer();
            Debug.Log( name + " Set player as target.");
        }
    }

    protected override void OnEnterRadius()
    {
        //Debug.Log("A - Enter Radius");

        Infropannel.SetActive(false);
        targetpannel.SetActive(true);

        _alma.RequestEnterView();
    }

    protected override void OnExitRadius()
    {
        //Debug.Log("B - Exit Radius");

        Infropannel.SetActive(false);
        targetpannel.SetActive(false);

        _alma.RequestLeaveView();
    }

    protected override void OnInsideRadiusUpdate()
    {
        //Debug.Log("Inside...");
    }
}
