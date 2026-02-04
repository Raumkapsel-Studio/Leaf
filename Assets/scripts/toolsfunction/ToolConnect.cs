using UnityEngine;
using UnityEngine.UI;

public class ToolConnect : MonoBehaviour
{
    [SerializeField] private GameObject arm;

    [SerializeField] private ToolStaub toolstaub;
    [SerializeField] private ToolBlitz toolblitz;

    [SerializeField] private Color hovercolor;

    private CameraFollow camerafollow;
    private PlayerMovement player;

    private void Start()
    {
        arm.SetActive(false);
        camerafollow = FindAnyObjectByType<CameraFollow>();
        player = FindAnyObjectByType<PlayerMovement>();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha4))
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

        AudioSource armsound = arm.GetComponent<AudioSource>();
        armsound.Play();

        camerafollow.ToggleFocusMode();
        player.MoveChange();
    }

    public void ArmIn()
    {
        arm.SetActive(false);

        camerafollow.ExitFocusMode();
        player.MoveContinue();
    }

    public void ConnectFailed()
    {
        SelectTools selecttools = GetComponentInParent<SelectTools>();
        selecttools.SelectedButton(GetComponent<Button>());

        ArmIn();
    }
}
