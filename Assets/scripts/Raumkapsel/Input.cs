using UnityEngine;
//using UnityEngine.Rendering;
using UnityEngine.XR;

namespace Raumkapsel.VR {

    using Hand = UnityEngine.XR.XRNode;

    public static class Configuration {
        public static bool IsVrActive() {
            return (Application.platform == RuntimePlatform.Android);
        }
    }

    [DefaultExecutionOrder(-100)]
    public class Input : MonoBehaviour {

        private static Input _instance;

        public static Hand LeftHand = XRNode.LeftHand;
        public static Hand RightHand = XRNode.RightHand;
        private static float leftFeedbackUntil;
        private static float rightFeedbackUntil;
        private static bool leftFlightFeedback;
        private static bool rightFlightFeedback;

        public static void Pulse(Hand hand, float amplitude, float duration, bool flight = false) {
            if (!Configuration.IsVrActive())
                return;
            ref float feedbackUntil = ref (hand == LeftHand ? ref leftFeedbackUntil : ref rightFeedbackUntil);
            ref bool flightFeedback = ref (hand == LeftHand ? ref leftFlightFeedback : ref rightFlightFeedback);
            float now = Time.unscaledTime;
            if (flight && !flightFeedback && now < feedbackUntil)
                return;
            var device = InputDevices.GetDeviceAtXRNode(hand);
            if (device.TryGetHapticCapabilities(out var capabilities) && capabilities.supportsImpulse &&
                device.SendHapticImpulse(0, amplitude, duration)) {
                feedbackUntil = now + duration;
                flightFeedback = flight;
            }
        }

        public static void StopFlightHaptics(Hand hand) {
            ref bool active = ref (hand == LeftHand ? ref leftFlightFeedback : ref rightFlightFeedback);
            if (!active)
                return;
            InputDevices.GetDeviceAtXRNode(hand).StopHaptics();
            active = false;
            if (hand == LeftHand)
                leftFeedbackUntil = 0f;
            else
                rightFeedbackUntil = 0f;
        }

        struct ControllerState {
            public enum ButtonState {
                Up, Pressed, Released, Down,
            }
            public Vector3 position;
            public bool hasPosition;
            public Vector3 delta;
            public Vector2 axis;
            public bool stickClick;
            public bool stickClickPressed;
            public float trigger;
            public bool triggerButton;
            public bool triggerPressed;
            public bool gripButton;
            public ButtonState gripButtonState;

            public bool primaryButton;
            public ButtonState primaryButtonState;
            public bool secondaryButton;
            public ButtonState secondaryButtonState;

            // joystick as buttons
            public ButtonState stickButtonLeft;
            public ButtonState stickButtonRight;
        }

        private static ControllerState _leftControllerState;
        private static ControllerState _rightControllerState;
        private const float GripHoldDelay = 0.22f;
        private static float rightGripPressedAt;
        private static bool rightGripHeld;
        public static bool RightGripTapped { get; private set; }
        public static bool RightGripHoldStarted { get; private set; }
        public static bool RightGripHoldReleased { get; private set; }

        void Start() {
            Debug.Assert(_instance == null);
            _instance = this;

            Debug.Log("VR Input is " + (Configuration.IsVrActive() ? "active" : "inactive"));
        }

        public static Vector3 GetHandDelta(Hand hand) {
            return hand == LeftHand ? _leftControllerState.delta : _rightControllerState.delta;
        }
        public static bool TryGetHandPosition(Hand hand, out Vector3 position) {
            var state = hand == LeftHand ? _leftControllerState : _rightControllerState;
            position = state.position;
            return state.hasPosition;
        }
        public static Vector3 GetLeftHandDelta() => _leftControllerState.delta;
        public static Vector3 GetRightHandDelta() => _rightControllerState.delta;

        public static Vector2 GetLeftAxis() => _leftControllerState.axis;
        public static Vector2 GetRightAxis() => _rightControllerState.axis;
        public static bool GetLeftStickClick() => _leftControllerState.stickClick;
        public static bool GetRightStickClickPressed() => _rightControllerState.stickClickPressed;
        public static bool GetRightTriggerPressed() => _rightControllerState.triggerPressed;
        public static bool GetLeftTriggerPressed() => _leftControllerState.triggerPressed;

        public static bool GetLeftTrigger() => _leftControllerState.triggerButton;
        public static bool GetRightTrigger() => _rightControllerState.triggerButton;
        public static float GetLeftTriggerAmount() => _leftControllerState.trigger;
        public static float GetRightTriggerAmount() => _rightControllerState.trigger;

        public static bool GetLeftGrip() => _leftControllerState.gripButton;
        public static bool GetRightGrip() => _rightControllerState.gripButton;

        public static bool GetLeftGripReleased() => _leftControllerState.gripButtonState == ControllerState.ButtonState.Released;
        public static bool GetRightGripReleased() => _rightControllerState.gripButtonState == ControllerState.ButtonState.Released;

        public static bool GetLeftGripPressed() => _leftControllerState.gripButtonState == ControllerState.ButtonState.Pressed;
        public static bool GetRightGripPressed() => _rightControllerState.gripButtonState == ControllerState.ButtonState.Pressed;


        public static bool GetLeftPrimaryButton() => _leftControllerState.primaryButton;
        public static bool GetLeftSecondaryButton() => _leftControllerState.secondaryButton;

        public static bool GetRightPrimaryButton() => _rightControllerState.primaryButton;
        public static bool GetRightSecondaryButton() => _rightControllerState.secondaryButton;

        public static bool GetLeftPrimaryButtonPressed() => _leftControllerState.primaryButtonState == ControllerState.ButtonState.Pressed;
        public static bool GetLeftSecondaryButtonPressed() => _leftControllerState.secondaryButtonState == ControllerState.ButtonState.Pressed;

        public static bool GetRightPrimaryButtonPressed() => _rightControllerState.primaryButtonState == ControllerState.ButtonState.Pressed;
        public static bool GetRightSecondaryButtonPressed() => _rightControllerState.secondaryButtonState == ControllerState.ButtonState.Pressed;

        public static bool GetLeftStickButtonLeftPressed() => _leftControllerState.stickButtonLeft == ControllerState.ButtonState.Pressed;
        public static bool GetLeftStickButtonRightPressed() => _leftControllerState.stickButtonRight == ControllerState.ButtonState.Pressed;
        public static bool GetRightStickButtonLeftPressed() => _rightControllerState.stickButtonLeft == ControllerState.ButtonState.Pressed;
        public static bool GetRightStickButtonRightPressed() => _rightControllerState.stickButtonRight == ControllerState.ButtonState.Pressed;


        private void Update() {
            InputDevice rightHand = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            InputDevice leftHand = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);

            updateState(leftHand, ref _leftControllerState);
            updateState(rightHand, ref _rightControllerState);
            UpdateRightGripGesture(rightHand.isValid);
        }

        private static void UpdateRightGripGesture(bool valid) {
            RightGripTapped = false;
            RightGripHoldStarted = false;
            RightGripHoldReleased = false;
            if (!valid) {
                RightGripHoldReleased = rightGripHeld;
                rightGripHeld = false;
                return;
            }

            if (GetRightGripPressed())
                rightGripPressedAt = Time.unscaledTime;
            if (GetRightGripReleased()) {
                RightGripTapped = !rightGripHeld;
                RightGripHoldReleased = rightGripHeld;
                rightGripHeld = false;
            } else if (GetRightGrip() && !rightGripHeld &&
                Time.unscaledTime - rightGripPressedAt >= GripHoldDelay) {
                rightGripHeld = true;
                RightGripHoldStarted = true;
            }
        }

        private void updateState(InputDevice hand, ref ControllerState prev) {
            ControllerState state = new ControllerState();
            bool tracking = !hand.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) || tracked;
            state.hasPosition = hand.TryGetFeatureValue(CommonUsages.devicePosition, out state.position) && tracking;
            if (state.hasPosition && prev.hasPosition)
                state.delta = state.position - prev.position;
            state.triggerButton = ReadButton(hand, CommonUsages.triggerButton, CommonUsages.trigger);
            state.triggerPressed = state.triggerButton && !prev.triggerButton;
            state.trigger = hand.TryGetFeatureValue(CommonUsages.trigger, out float trigger)
                ? Mathf.Clamp01(trigger)
                : state.triggerButton ? 1f : 0f;
            state.gripButton = ReadButton(hand, CommonUsages.gripButton, CommonUsages.grip);
            state.gripButtonState = state.gripButton && !prev.gripButton ? ControllerState.ButtonState.Pressed :
                              !state.gripButton & prev.gripButton ? ControllerState.ButtonState.Released :
                              state.gripButton ? ControllerState.ButtonState.Down :
                              ControllerState.ButtonState.Up;
            
            state.primaryButton = hand.TryGetFeatureValue(CommonUsages.primaryButton, out bool primary) && primary;
            state.primaryButtonState = state.primaryButton && !prev.primaryButton ? ControllerState.ButtonState.Pressed :
                               !state.primaryButton & prev.primaryButton ? ControllerState.ButtonState.Released :
                               state.primaryButton ? ControllerState.ButtonState.Down :
                               ControllerState.ButtonState.Up;

            state.secondaryButton = hand.TryGetFeatureValue(CommonUsages.secondaryButton, out bool secondary) && secondary;
            state.secondaryButtonState = state.secondaryButton && !prev.secondaryButton ? ControllerState.ButtonState.Pressed :
                                 !state.secondaryButton & prev.secondaryButton ? ControllerState.ButtonState.Released :
                                 state.secondaryButton ? ControllerState.ButtonState.Down :
                                 ControllerState.ButtonState.Up;

            state.axis = hand.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 axis) ? axis : Vector2.zero;
            state.stickClick = hand.TryGetFeatureValue(CommonUsages.primary2DAxisClick, out bool clicked) && clicked;
            state.stickClickPressed = state.stickClick && !prev.stickClick;

            // compute stick axis as buttons
            state.stickButtonRight = ReadStickDirection(state.axis.x, prev.stickButtonRight);
            state.stickButtonLeft = ReadStickDirection(-state.axis.x, prev.stickButtonLeft);

            prev = state;
        }

        private static ControllerState.ButtonState ReadStickDirection(float value, ControllerState.ButtonState previous) {
            bool held = previous == ControllerState.ButtonState.Pressed || previous == ControllerState.ButtonState.Down;
            if (held)
                return value > 0.30f ? ControllerState.ButtonState.Down : ControllerState.ButtonState.Up;
            return value >= 0.65f ? ControllerState.ButtonState.Pressed : ControllerState.ButtonState.Up;
        }

        private static bool ReadButton(InputDevice hand, InputFeatureUsage<bool> button, InputFeatureUsage<float> axis) {
            if (hand.TryGetFeatureValue(button, out bool pressed))
                return pressed;

            return hand.TryGetFeatureValue(axis, out float value) && value >= 0.5f;
        }
    }
}
