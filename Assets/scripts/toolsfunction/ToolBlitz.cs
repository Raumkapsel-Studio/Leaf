using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ToolBlitz : MonoBehaviour
{
    [SerializeField] private GameObject blitz;

    [SerializeField] private ToolConnect toolconnect;
    [SerializeField] private ToolStaub toolstaub;

    [SerializeField] private Color hovercolor;


    void Update()
    {
        if (InputControls.WasKeyPressed(Key.Digit3))
        {
            Image img = GetComponent<Image>();
            img.color = hovercolor;
        }

        if (Leave.Tools.GetToolPressed(Leave.Tool.Blitz))
        {
            Image img = GetComponent<Image>();
            img.color = Color.white;

            SelectTools selecttools = GetComponentInParent<SelectTools>();
            selecttools.SelectedButton(GetComponent<Button>());

            BlitzOut();
        }

        if (Leave.Tools.GetToolPressed(Leave.Tool.EmptyStart) || Leave.Tools.GetToolPressed(Leave.Tool.EmptyEnd)) {
            BlitzIn();
        }
    }

    public void BlitzOut()
    {
        toolconnect.ArmIn();
        toolstaub.LegIn();

        blitz.SetActive(!blitz.activeSelf);

        AudioSource armsound = blitz.GetComponent<AudioSource>();
        if(armsound != null)
        {
            armsound.Play();
        }
    }

    public void BlitzIn()
    {
        blitz.SetActive(false);
    }
}
