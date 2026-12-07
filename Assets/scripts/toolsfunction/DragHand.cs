using UnityEngine;
using UnityEngine.InputSystem;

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
        if (!trigglecheck.handConnect) {
            var mouse = Mouse.current;
            var mouseButton = _hand == Hand.Left ? mouse?.leftButton : mouse?.rightButton;
            bool down = mouseButton?.wasPressedThisFrame == true ||
                (_hand == Hand.Left ? Raumkapsel.VR.Input.GetLeftGripPressed() : Raumkapsel.VR.Input.GetRightGripPressed());
            bool up = mouseButton?.wasReleasedThisFrame == true ||
                (_hand == Hand.Left ? Raumkapsel.VR.Input.GetLeftGripReleased() : Raumkapsel.VR.Input.GetRightGripReleased());

            if (down) _state = State.Dragging;
            if (up && _state == State.Dragging) {
                _connectionInfo = trigglecheck.CheckConnect();
                if (_connectionInfo.isConnected) {
                    handanim.SetTrigger("IsCatched");
                    _state = State.Connected;
                    GetComponent<AudioSource>().Play();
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
                _state = State.Reset;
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

    private void _drag() {
        Camera cam = Camera.main;
        Vector3 offset = Vector3.zero;

        if (Raumkapsel.VR.Configuration.IsVrActive()) {
            Vector3 delta = Raumkapsel.VR.Input.GetHandDelta(_hand == Hand.Left ? Raumkapsel.VR.Input.LeftHand : Raumkapsel.VR.Input.RightHand);
            if (cam != null && cam.transform.parent != null)
                delta = cam.transform.parent.TransformDirection(delta);
            delta *= 4.0f;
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
