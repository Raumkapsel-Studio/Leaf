using UnityEngine;
using System.Collections;



public class PlayerMovement : MonoBehaviour {
    [SerializeField] private float rotationSpeed = 100f;
    [SerializeField] private float forwardSpeed = 5f;
    [SerializeField] private float verticalSpeed = 4f;
    [SerializeField] private float miniSpeed = 1f;
    [SerializeField] private float tiltAngle = 35f;
    [SerializeField] private float tiltSmooth = 5f;

    [SerializeField] private GameObject backwardicon;
    [SerializeField] private GameObject smoke;
    [SerializeField] private ToolConnect repairTool;

    [Header("Audio Settings")]
    [SerializeField] private AudioSource raumshipsound;

    private BatteryManager batterymanager;

    private bool isMoving = false;
    private float flightSpeed;
    private float climbSpeed;

    private static PlayerMovement _player;

    static public Transform GetPlayer() => _player.transform;

    private void Start()
    {
        _player = this;
        batterymanager = FindAnyObjectByType<BatteryManager>();
        if (Raumkapsel.VR.Configuration.IsVrActive())
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
    }

    private void Update()
    {
        float deltaTime = Time.deltaTime;
        float throttle;
        float climb = 0f;
        bool vr = Raumkapsel.VR.Configuration.IsVrActive();
        if (vr)
        {
            if (IsFlightHeldForTool())
            {
                flightSpeed = 0f;
                climbSpeed = 0f;
                SetEnginesRunning(false);
                if (backwardicon != null)
                    backwardicon.SetActive(false);
                return;
            }

            throttle = InputControls.VrThrottle();
            Vector2 stick = InputControls.FlightStick();
            climb = stick.y;
            float stickTurn = stick.x * rotationSpeed * deltaTime;
            transform.rotation = Quaternion.AngleAxis(stickTurn, Vector3.up) * transform.rotation;
        }
        else
        {
            SteerWithKeyboard(deltaTime);
            throttle = InputControls.KeyboardThrottle();
        }

        float maxSpeed = batterymanager != null && batterymanager.IsLowBattery() ? miniSpeed : forwardSpeed;
        float requestedSpeed = throttle * maxSpeed * (throttle < 0f ? 0.5f : 1f);
        float response = Mathf.Abs(requestedSpeed) > Mathf.Abs(flightSpeed) && requestedSpeed * flightSpeed >= 0f
            ? 9f : 18f;
        if (vr && throttle == 0f)
            response = 32f;
        flightSpeed = Mathf.MoveTowards(flightSpeed, requestedSpeed, response * deltaTime);
        float requestedClimb = climb * verticalSpeed;
        float climbResponse = Mathf.Abs(requestedClimb) > Mathf.Abs(climbSpeed) &&
            requestedClimb * climbSpeed >= 0f ? 9f : 18f;
        climbSpeed = Mathf.MoveTowards(climbSpeed, requestedClimb, climbResponse * deltaTime);
        transform.position += (transform.forward * flightSpeed + Vector3.up * climbSpeed) * deltaTime;

        SetEnginesRunning(Mathf.Abs(throttle) > 0.01f || Mathf.Abs(climb) > 0.01f);
        if (backwardicon != null)
            backwardicon.SetActive(flightSpeed < -0.01f);
    }

    private bool IsFlightHeldForTool() =>
        Raumkapsel.VR.Configuration.IsVrActive() && repairTool != null && repairTool.ArmsDeployed &&
        Raumkapsel.VR.Input.GetLeftGrip();

    private void SteerWithKeyboard(float deltaTime)
    {
        float yaw = transform.localEulerAngles.y + InputControls.NavigateHorizontal() * rotationSpeed * deltaTime;
        float currentPitch = Mathf.DeltaAngle(0f, transform.localEulerAngles.x);
        float targetPitch = -InputControls.NavigateVertical() * tiltAngle;
        float pitch = Mathf.Lerp(currentPitch, targetPitch, 1f - Mathf.Exp(-tiltSmooth * deltaTime));
        transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    private void SetEnginesRunning(bool running)
    {
        if (isMoving == running)
            return;

        isMoving = running;
        if (running)
        {
            raumshipsound?.Play();
            batterymanager?.UseBattery();
        }
        else
        {
            raumshipsound?.Stop();
            batterymanager?.StopBattery();
        }
    }
    public IEnumerator SpeedBoost(float boostDistance, float boostDuration)
    {
        float elapsed = 0f;

        // 记录起点和终点（朝 forward 冲）
        Vector3 start = transform.position;
        Vector3 end = start + transform.forward * boostDistance;


        while (elapsed < boostDuration)
        {
            if (IsFlightHeldForTool())
                yield break;

            elapsed += Time.deltaTime;

            // 平滑移动（可改成 SmoothStep 或曲线）
            float t = elapsed / boostDuration;
            t = Mathf.SmoothStep(0f, 1f, t);

            transform.position = Vector3.Lerp(start, end, t);

            yield return null;
        }

        Debug.Log("Dash finished.");
    }
}
