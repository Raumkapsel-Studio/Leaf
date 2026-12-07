using UnityEngine;
using UnityEngine.InputSystem;

public class InputControls : MonoBehaviour {
    private static bool IsKeyPressed(Key key) => Keyboard.current?[key].isPressed ?? false;
    internal static bool WasKeyPressed(Key key) => Keyboard.current?[key].wasPressedThisFrame ?? false;
    
    public static float NavigateHorizontal() {
        return IsKeyPressed(Key.A) ? -1.0f : IsKeyPressed(Key.D) ? 1.0f : 0.0f;
    }

    public static float NavigateVertical() {
        return IsKeyPressed(Key.S) ? -1.0f : IsKeyPressed(Key.W) ? 1.0f : 0.0f;
    }

    public static Vector2 FlightStick() => ReadStick(Raumkapsel.VR.Input.GetRightAxis());

    public static Vector2 ViewStick() => Raumkapsel.VR.Input.GetLeftAxis();

    public static float VrThrottle() {
        float forward = ApplyDeadZone(Raumkapsel.VR.Input.GetLeftTriggerAmount(), 0.05f);
        if (Raumkapsel.VR.Input.GetLeftGrip())
            return forward > 0f ? 0f : -1f;
        return forward;
    }

    private static Vector2 ReadStick(Vector2 stick) => new Vector2(
        ApplyDeadZone(stick.x, 0.15f), ApplyDeadZone(stick.y, 0.15f));

    public static float ZoomView() {
        return IsKeyPressed(Key.DownArrow) ? -1.0f : IsKeyPressed(Key.UpArrow) ? 1.0f : 0.0f;
    }

    public static float ViewRotation() {
        return IsKeyPressed(Key.Q) ? -1.0f : IsKeyPressed(Key.E) ? 1.0f : 0.0f;
    }

    public static float KeyboardThrottle() {
        return IsKeyPressed(Key.Space) ? (InvertMove() ? -1f : 1f) : 0f;
    }

    private static float ApplyDeadZone(float value, float deadZone) =>
        Mathf.Sign(value) * Mathf.InverseLerp(deadZone, 1f, Mathf.Abs(value));

    public static bool InvertMove() {
        return IsKeyPressed(Key.LeftShift);
    }

    public static bool GetConnectAction() {
        if (Raumkapsel.VR.Configuration.IsVrActive())
            return Raumkapsel.VR.Input.GetRightPrimaryButton() || Raumkapsel.VR.Input.GetRightSecondaryButton();
        else
            return IsKeyPressed(Key.C);
    }

    public static bool ToolCycleForward() {
        if (Raumkapsel.VR.Configuration.IsVrActive())
            return Raumkapsel.VR.Input.GetLeftPrimaryButtonPressed();
        else
            return WasKeyPressed(Key.P);
    }

    public static bool ToolCycleBackward() {
        if (Raumkapsel.VR.Configuration.IsVrActive())
            return Raumkapsel.VR.Input.GetLeftSecondaryButtonPressed();
        else
            return WasKeyPressed(Key.O);
    }

    public static bool ToggleInfoPanel() {
        return WasKeyPressed(Key.Tab);
    }
}
