using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(50)]
public class DragHand : MonoBehaviour {
    enum State {
        Idle,
        Dragging,
        Connected,
        Reset, // move arms back to reset position
    }

    enum Hand {
        Left = 0,
        Right = 1,
    }

    private State _state = State.Idle;
    private TrggleCheck.ConnectInfo _connectionInfo;
    private Vector3 dockedHandPosition;
    private Vector3 dockedArmOffset;
    private bool dockPoseTracked;
    private const float HandMotionScale = 4f;
    private UnityEngine.XR.XRNode Controller => _hand == Hand.Left
        ? Raumkapsel.VR.Input.LeftHand : Raumkapsel.VR.Input.RightHand;

    [SerializeField] private Hand _hand;

    [Header("Circle Settings")]
    [SerializeField] private Transform center; // arm root position
    [SerializeField] private float radius = 3f; // arm length from center

    [Header("Connection State")]
    [SerializeField] private TrggleCheck trigglecheck;

    [Header("Animation")]
    [SerializeField] private Animator handanim;

    [SerializeField] private Vector3 _resetPosition = Vector3.zero;

    private void OnEnable() {
        // reset hand
        _state = State.Idle;
        transform.localPosition = _resetPosition;
        trigglecheck.TriggerReset();
    }

    private void OnDisable() {
        if (trigglecheck != null)
            trigglecheck.TriggerReset();
    }

    void Update() {
        bool vr = Raumkapsel.VR.Configuration.IsVrActive();
        bool gripPressed = _hand == Hand.Left
            ? Raumkapsel.VR.Input.GetLeftGripPressed() : Raumkapsel.VR.Input.RightGripHoldStarted;
        if (vr && gripPressed && _state == State.Connected) {
            trigglecheck.TriggerReset();
            handanim.SetTrigger("IsGrapping");
            _state = State.Dragging;
        }

        if (!trigglecheck.handConnect) {
            var mouse = Mouse.current;
            var mouseButton = _hand == Hand.Left ? mouse?.leftButton : mouse?.rightButton;
            bool down = mouseButton?.wasPressedThisFrame == true || gripPressed;
            bool up = mouseButton?.wasReleasedThisFrame == true ||
                (_hand == Hand.Left ? Raumkapsel.VR.Input.GetLeftGripReleased() : Raumkapsel.VR.Input.RightGripHoldReleased);

            if (down) _state = State.Dragging;
            if (up && _state == State.Dragging) {
                _connectionInfo = trigglecheck.CheckConnect();
                if (_connectionInfo.isConnected) {
                    if (vr) {
                        transform.position = _connectionInfo.strand.end.position;
                        dockedArmOffset = transform.position - center.position;
                        dockPoseTracked = Raumkapsel.VR.Input.TryGetHandPosition(Controller, out dockedHandPosition);
                    }
                    handanim.SetTrigger("IsCatched");
                    Raumkapsel.VR.Input.Pulse(Controller, 0.62f, 0.20f);
                    _state = State.Connected;
                    GetComponent<AudioSource>().Play();
                    if (vr)
                        return;
                }
                else {
                    handanim.SetTrigger("IsGrapping");
                    _state = State.Idle;
                }
            }
        }

        if (_state == State.Dragging) {
            _drag();
        }

        if (_state == State.Connected) {
            LineRenderer line = _connectionInfo.brokenLine;
            if (_connectionInfo.brokenStation == null || _connectionInfo.brokenStation.isFixed() ||
                line == null || line.positionCount < 2) {
                trigglecheck.TriggerReset();
                handanim.SetTrigger("IsGrapping");
                _state = State.Reset;
            } else if (vr) {
                MoveDockedArm();
            } else {
                Vector3 anchor = line.GetPosition(1);
                if (!line.useWorldSpace)
                    anchor = line.transform.TransformPoint(anchor);

                if (Vector3.Distance(center.position, anchor) > radius + 0.15f) {
                    trigglecheck.TriggerReset();
                    handanim.SetTrigger("IsGrapping");
                    _state = State.Reset;
                } else {
                    transform.position = anchor;
                }
            }
        }

        if (_state == State.Reset) {
            transform.localPosition = Vector3.MoveTowards(transform.localPosition, _resetPosition, Time.deltaTime * 1.5f);
            if (Vector3.Distance(transform.localPosition, _resetPosition) < 0.01f) {
                transform.localPosition = _resetPosition;
                _state = State.Idle;
            }
        }
    }

    private void LateUpdate() {
        if (Raumkapsel.VR.Configuration.IsVrActive() && _state == State.Connected &&
            _connectionInfo.strand != null)
            transform.position = _connectionInfo.strand.end.position;
    }

    private void MoveDockedArm() {
        if (!Raumkapsel.VR.Input.TryGetHandPosition(Controller, out Vector3 handPosition)) {
            dockPoseTracked = false;
            return;
        }
        if (!dockPoseTracked) {
            dockedHandPosition = handPosition;
            dockedArmOffset = transform.position - center.position;
            dockPoseTracked = true;
        }

        Vector3 movement = ToWorldHandMotion(handPosition - dockedHandPosition);
        float dockedReach = radius + 0.65f;
        Vector3 target = center.position + Vector3.ClampMagnitude(dockedArmOffset + movement, dockedReach);
        _connectionInfo.brokenStation.MoveEnd(_connectionInfo.strand, target, center.position, dockedReach);
    }

    private static Vector3 ToWorldHandMotion(Vector3 motion) {
        var rig = Camera.main != null ? Camera.main.transform.parent : null;
        return (rig != null ? rig.TransformDirection(motion) : motion) * HandMotionScale;
    }

    private void _drag() {
        Camera cam = Camera.main;
        Vector3 offset = Vector3.zero;

        if (Raumkapsel.VR.Configuration.IsVrActive()) {
            Vector3 delta = ToWorldHandMotion(Raumkapsel.VR.Input.GetHandDelta(Controller));
            Vector3 targetPos = transform.position + delta;
            offset = targetPos - center.position;
        }
        else {
            var mouse = Mouse.current;
            if (mouse == null || cam == null)
                return;

            Vector3 mousePos = mouse.position.ReadValue();
            mousePos.z = Vector3.Distance(cam.transform.position, center.position);
            Vector3 targetPos = cam.ScreenToWorldPoint(mousePos);
            offset = targetPos - center.position;
        }

        if (offset.magnitude > radius)
            offset = offset.normalized * radius;

        transform.position = center.position + offset;
    }

    private void OnDrawGizmosSelected() {
        if (center != null) {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(center.position, radius);
        }
    }
}
