using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class InputControls : MonoBehaviour {
    
    public static float NavigateHorizontal() {
        if (Raumkapsel.VR.Configuration.IsVrActive())
            return Raumkapsel.VR.Input.GetLeftAxis().x;
        else
            return Input.GetKey(KeyCode.A) ? -1.0f : Input.GetKey(KeyCode.D) ? 1.0f : 0.0f; 
    }

    public static float NavigateVertical() {
        if (Raumkapsel.VR.Configuration.IsVrActive())
            return Raumkapsel.VR.Input.GetLeftAxis().y;
        else
            return Input.GetKey(KeyCode.S) ? -1.0f : Input.GetKey(KeyCode.W) ? 1.0f : 0.0f;
    }

    public static float ZoomView() {
        if (Raumkapsel.VR.Configuration.IsVrActive())
            return Raumkapsel.VR.Input.GetRightAxis().y;
        else
            return Input.GetKey(KeyCode.DownArrow) ? -1.0f : Input.GetKey(KeyCode.UpArrow) ? 1.0f : 0.0f;
    }

    public static float ViewRotation() {
        if (Raumkapsel.VR.Configuration.IsVrActive())
            return Raumkapsel.VR.Input.GetRightAxis().x;
        else
            return Input.GetKey(KeyCode.Q) ? -1.0f : Input.GetKey(KeyCode.E) ? 1.0f : 0.0f;
    }

    public static float Move() {
        if (Raumkapsel.VR.Configuration.IsVrActive())
            return Raumkapsel.VR.Input.GetLeftTrigger() ? 1.0f : 0.0f;
        else
            return Input.GetKey(KeyCode.Space) ? 1.0f : 0.0f;
    }

    public static bool InvertMove() {
        return Input.GetKey(KeyCode.LeftShift);
    }

    public static bool GetConnectAction() {
        if (Raumkapsel.VR.Configuration.IsVrActive())
            return Raumkapsel.VR.Input.GetRightPrimaryButton() || Raumkapsel.VR.Input.GetRightSecondaryButton();
        else
            return Input.GetKey(KeyCode.C);
    }

    public static bool ToolCycleForward() {
        if (Raumkapsel.VR.Configuration.IsVrActive())
            return Raumkapsel.VR.Input.GetLeftPrimaryButtonPressed();
        else
            return Input.GetKeyDown(KeyCode.P);
    }

    public static bool ToolCycleBackward() {
        if (Raumkapsel.VR.Configuration.IsVrActive())
            return Raumkapsel.VR.Input.GetLeftSecondaryButtonPressed();
        else
            return Input.GetKeyDown(KeyCode.O);
    }

    public static bool ToggleInfoPanel() {
        return Input.GetKeyDown(KeyCode.Tab);
    }
}
