using UnityEngine;
using System.Collections;
using UnityEngine.UI;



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
    private float turnSpeed;
    private float flightAcceleration;
    private float climbAcceleration;
    private float turnAcceleration;
    private float nextFlightPulse;
    private const float BoostLoadPerSecond = 0.90f / 4f;
    private const float BoostWarningLoad = 0.70f;
    private const float BoostCoolingDelay = 1.25f;
    private const float BoostCooldownPerSecond = 0.10f;
    private const float OverloadSeconds = 10f;
    private float boostLoad;
    private float boostCoolingDelayRemaining;
    private float overloadRemaining;
    private bool boostNeedsRelease;
    private bool boostWarningVisible;
    private AlmaFollow alma;
    private GameObject vrReverseIcon;

    private static PlayerMovement _player;

    static public Transform GetPlayer() => _player.transform;

    public void Relocate(Vector3 position, Quaternion rotation)
    {
        transform.SetPositionAndRotation(position, rotation);
        flightSpeed = climbSpeed = turnSpeed = 0f;
        flightAcceleration = climbAcceleration = turnAcceleration = 0f;
        SetEnginesRunning(false);
        UpdateFlightHaptics(false);
    }

    private void Start()
    {
        _player = this;
        batterymanager = FindAnyObjectByType<BatteryManager>();
        if (Raumkapsel.VR.Configuration.IsVrActive())
        {
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            alma = FindAnyObjectByType<AlmaFollow>();
        }
    }

    private void Update()
    {
        float deltaTime = Time.deltaTime;
        float throttle;
        float climb = 0f;
        float turn = 0f;
        float boost = 1f;
        bool vr = Raumkapsel.VR.Configuration.IsVrActive();
        if (vr)
        {
            bool triggerHeld = InputControls.VrBoostHeld();
            if (!triggerHeld)
                boostNeedsRelease = false;
            throttle = InputControls.VrThrottle();
            bool toolBrake = IsFlightHeldForTool();
            bool boosting = triggerHeld && !boostNeedsRelease && !toolBrake && throttle != 0f;
            UpdateBoostLoad(boosting, deltaTime);
            if (toolBrake || overloadRemaining > 0f)
            {
                UpdateFlightHaptics(false);
                flightSpeed = 0f;
                climbSpeed = 0f;
                turnSpeed = 0f;
                flightAcceleration = climbAcceleration = turnAcceleration = 0f;
                SetEnginesRunning(false);
                UpdateVrReverseIcon(false);
                return;
            }

            boost = boosting && !boostNeedsRelease ? 2f : 1f;
            Vector2 stick = InputControls.FlightStick();
            climb = stick.y;
            turn = stick.x;
        }
        else
        {
            SteerWithKeyboard(deltaTime);
            throttle = InputControls.KeyboardThrottle();
        }

        float maxSpeed = batterymanager != null && batterymanager.IsLowBattery() ? miniSpeed : forwardSpeed;
        float requestedSpeed = throttle * maxSpeed * boost * (throttle < 0f ? 0.5f : 1f);
        float requestedClimb = climb * verticalSpeed;
        if (vr)
        {
            flightSpeed = EaseSpeed(flightSpeed, requestedSpeed, ref flightAcceleration, 0.52f, 0.37f, deltaTime);
            climbSpeed = EaseSpeed(climbSpeed, requestedClimb, ref climbAcceleration, 0.43f, 0.31f, deltaTime);
            turnSpeed = EaseSpeed(turnSpeed, turn * rotationSpeed, ref turnAcceleration, 0.30f, 0.18f, deltaTime);
            transform.rotation = Quaternion.AngleAxis(turnSpeed * deltaTime, Vector3.up) * transform.rotation;
            UpdateFlightHaptics(boost > 1f && throttle != 0f);
        }
        else
        {
            float response = Mathf.Abs(requestedSpeed) > Mathf.Abs(flightSpeed) && requestedSpeed * flightSpeed >= 0f
                ? 9f : 18f;
            flightSpeed = Mathf.MoveTowards(flightSpeed, requestedSpeed, response * deltaTime);
        }
        transform.position += (transform.forward * flightSpeed + Vector3.up * climbSpeed) * deltaTime;

        SetEnginesRunning(Mathf.Abs(throttle) > 0.01f || Mathf.Abs(climb) > 0.01f);
        if (vr)
            UpdateVrReverseIcon(flightSpeed < -0.01f);
        else if (backwardicon != null)
            backwardicon.SetActive(flightSpeed < -0.01f);
    }

    private void UpdateBoostLoad(bool boosting, float deltaTime)
    {
        if (overloadRemaining > 0f)
        {
            overloadRemaining = Mathf.Max(0f, overloadRemaining - deltaTime);
            if (overloadRemaining == 0f)
                boostLoad = 0f;
        }
        else
        {
            if (boosting)
            {
                boostCoolingDelayRemaining = BoostCoolingDelay;
                boostLoad = Mathf.Clamp01(boostLoad + BoostLoadPerSecond * deltaTime);
            }
            else
            {
                float coolingTime = Mathf.Max(0f, deltaTime - boostCoolingDelayRemaining);
                boostCoolingDelayRemaining = Mathf.Max(0f, boostCoolingDelayRemaining - deltaTime);
                boostLoad = Mathf.Max(0f, boostLoad - BoostCooldownPerSecond * coolingTime);
            }
            if (boostLoad >= 1f)
            {
                overloadRemaining = OverloadSeconds;
                boostNeedsRelease = true;
            }
        }

        boostWarningVisible = boostLoad >= BoostWarningLoad || (boostWarningVisible && boostLoad >= 0.50f);
        if (alma != null)
            alma.ShowBoostLoad(boostWarningVisible, boostLoad, overloadRemaining, boosting);
    }

    private void UpdateFlightHaptics(bool boosting)
    {
        if (!boosting)
        {
            Raumkapsel.VR.Input.StopFlightHaptics(Raumkapsel.VR.Input.LeftHand);
            Raumkapsel.VR.Input.StopFlightHaptics(Raumkapsel.VR.Input.RightHand);
            nextFlightPulse = 0f;
            return;
        }
        if (Time.unscaledTime < nextFlightPulse)
            return;
        nextFlightPulse = Time.unscaledTime + 0.08f;
        Raumkapsel.VR.Input.Pulse(Raumkapsel.VR.Input.LeftHand, 0.24f, 0.16f, flight: true);
        Raumkapsel.VR.Input.Pulse(Raumkapsel.VR.Input.RightHand, 0.24f, 0.16f, flight: true);
    }

    private static float EaseSpeed(float current, float target, ref float acceleration, float rampUp, float coast, float deltaTime)
    {
        bool gainingSpeed = Mathf.Abs(target) > Mathf.Abs(current) && current * target >= 0f;
        float velocity = Mathf.SmoothDamp(current, target, ref acceleration,
            gainingSpeed ? rampUp : coast, Mathf.Infinity, deltaTime);
        if (target != 0f || Mathf.Abs(velocity) > 0.01f)
            return velocity;
        acceleration = 0f;
        return 0f;
    }

    private void UpdateVrReverseIcon(bool reversing)
    {
        if (vrReverseIcon == null && reversing && backwardicon != null && Camera.main != null)
        {
            var source = backwardicon.GetComponentInChildren<Image>(true);
            if (source != null)
            {
                vrReverseIcon = new GameObject("Reverse gear", typeof(RectTransform), typeof(Canvas));
                vrReverseIcon.layer = Camera.main.gameObject.layer;
                vrReverseIcon.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                var panel = (RectTransform)vrReverseIcon.transform;
                panel.SetParent(Camera.main.transform, false);
                panel.localPosition = new Vector3(-0.45f, -0.38f, 2f);
                panel.localScale = Vector3.one * 0.001f;
                panel.sizeDelta = new Vector2(80f, 80f);

                Image icon = Instantiate(source, panel, false);
                icon.gameObject.layer = vrReverseIcon.layer;
                icon.rectTransform.anchorMin = Vector2.zero;
                icon.rectTransform.anchorMax = Vector2.one;
                icon.rectTransform.offsetMin = Vector2.zero;
                icon.rectTransform.offsetMax = Vector2.zero;
                icon.rectTransform.localScale = Vector3.one;
                icon.raycastTarget = false;
            }
        }
        if (vrReverseIcon != null && vrReverseIcon.activeSelf != reversing)
            vrReverseIcon.SetActive(reversing);
    }

    private void OnDestroy()
    {
        UpdateFlightHaptics(false);
        Destroy(vrReverseIcon);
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
            if (overloadRemaining > 0f || IsFlightHeldForTool())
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
