using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ToolConnect : MonoBehaviour
{
    [SerializeField] private GameObject arm;

    [SerializeField] private ToolStaub toolstaub;
    [SerializeField] private ToolBlitz toolblitz;

    [SerializeField] private Color hovercolor;

    public bool ArmsDeployed => arm != null && arm.activeInHierarchy;

    private void Start()
    {
        arm.SetActive(false);
    }

    void Update()
    {
        if (InputControls.WasKeyPressed(Key.Digit4))
        {
            Image img = GetComponent<Image>();
            img.color = hovercolor;
        }

        if (Leave.Tools.GetToolPressed(Leave.Tool.Arms))
        {
            Image img = GetComponent<Image>();
            img.color = Color.white;

            SelectTools selecttools = GetComponentInParent<SelectTools>();
            selecttools.SelectedButton(GetComponent<Button>());

            ArmOut();
        }

        if (Leave.Tools.GetToolPressed(Leave.Tool.EmptyStart) || Leave.Tools.GetToolPressed(Leave.Tool.EmptyEnd)) {
            ArmIn();
        }
    }

    public void ArmOut()
    {
        toolstaub.LegIn();
        toolblitz.BlitzIn();

        arm.SetActive(!arm.activeSelf);
    }

    public void ArmIn()
    {
        arm.SetActive(false);
    }

    public void ConnectFailed()
    {
        SelectTools selecttools = GetComponentInParent<SelectTools>();
        selecttools.SelectedButton(GetComponent<Button>());

        ArmIn();
    }
}
