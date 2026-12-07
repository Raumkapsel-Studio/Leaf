using System.Collections;
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;         // 玩家或跟随目标
    public float distance = 5f;      // 相机与目标的距离
    public float height = 2f;        // 相机高度
    public float rotateSpeed = 80f;  // Q/E旋转速度
    public float smoothSpeed = 5f;   // 平滑跟随速度


    [Header("Focus Settings")]
    public float focusHeightOffset = 4f;      // 聚焦时额外抬高高度
    public float focusSmoothMultiplier = 1.5f;
    public float focusDistance = 3f;          // 聚焦时的相机距离
    public float focusPitch = 60f;            // 聚焦时固定俯视角

    private float currentAngle = 0f;
    private bool isFocusing = false;
    private bool vrViewInitialized;
    private bool recenterHeld;
    private bool recentering;
    private bool recenterRequested;
    private Vector3 followedPosition;
    private enum SnapView { Default, Left, Right, Front, Rear }
    private SnapView requestedView;
    private SnapView activeView;
    private Quaternion viewHeading;
    [SerializeField] private Transform cockpitSeat;
    [SerializeField] private ToolConnect repairTool;
    private bool inCockpit;
    private Vector3 cockpitHeadOffset;
    private Quaternion fixedHeading;
    private GameObject fadeSurface;
    private Material fadeMaterial;


    [Header("Zoom Settings")]
    public float zoomSpeed = 10f;
    public float minDistance = 21f;
    public float maxDistance = 34f;


    void LateUpdate()
    {
        if (target == null) return;

        if (Raumkapsel.VR.Configuration.IsVrActive())
        {
            UpdateVrView();
            return;
        }

        currentAngle += InputControls.ViewRotation() * rotateSpeed * Time.deltaTime;

        // 只绕 Y 轴旋转
        Quaternion rotation = Quaternion.Euler(0, currentAngle, 0);

        if (!isFocusing)
        {
            // ---------- 普通跟随模式 ----------
            // 计算相机目标位置  
            Vector3 desiredPosition = target.position + rotation * new Vector3(0, height, -distance);

            // 平滑移动
            transform.position = Vector3.Lerp(transform.position, desiredPosition, Time.deltaTime * smoothSpeed);

            // 让相机朝向目标
            transform.LookAt(target.position + Vector3.up * height * 0.5f);

            // --- 鼠标滚轮控制相机距离 ---
            float scroll = InputControls.ZoomView() * (Time.deltaTime * 4.0f);
            if (Mathf.Abs(scroll) > 0.01f)
            {
                distance -= scroll * zoomSpeed;
                distance = Mathf.Clamp(distance, minDistance, maxDistance);
            }
        }
        else
        {
            // ---------- 聚焦模式 ----------
            // 你可以在类里增加这两个参数：
            // public float focusDistance = 3f;
            // public float focusPitch = 60f;

            // 使用 rotation 围绕 target 旋转，但比普通模式更近、更高
            Vector3 focusOffset = new Vector3(0, height + focusHeightOffset, -focusDistance);
            Vector3 focusPos = target.position + rotation * focusOffset;

            // 平滑靠近焦点位置
            transform.position = Vector3.Lerp(
                transform.position,
                focusPos,
                Time.deltaTime * smoothSpeed * focusSmoothMultiplier
            );

            // 固定一个俯视角度（例如 60 度），绕 Y 轴用 currentAngle，这样 Q/E 仍然生效
            float pitch = focusPitch; // 比如 60f
            Quaternion targetRot = Quaternion.Euler(pitch, currentAngle, 0f);

            transform.rotation = Quaternion.Lerp(
                transform.rotation,
                targetRot,
                Time.deltaTime * smoothSpeed * focusSmoothMultiplier
            );
        }
    }

    private void UpdateVrView()
    {
        if (!vrViewInitialized)
        {
            Vector3 heading = Vector3.ProjectOnPlane(target.forward, Vector3.up);
            fixedHeading = heading.sqrMagnitude > 0.01f
                ? Quaternion.LookRotation(heading, Vector3.up)
                : Quaternion.identity;
            distance = Mathf.Clamp(distance, minDistance, maxDistance);
            PlaceFixedView();
            vrViewInitialized = true;
            recenterHeld = Raumkapsel.VR.Input.GetLeftStickClick();
            return;
        }

        if (inCockpit && cockpitSeat != null)
        {
            ApplyCockpitView();
        }
        else
        {
            float follow = 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime);
            followedPosition = Vector3.Lerp(followedPosition, target.position, follow);
            ApplyVrView();
        }

        if (inCockpit || WantsCockpit)
            requestedView = SnapView.Default;
        else
            UpdateSnapRequest();

        bool pressed = Raumkapsel.VR.Input.GetLeftStickClick();
        recenterRequested |= pressed && !recenterHeld && !inCockpit;
        if ((WantsCockpit != inCockpit || recenterRequested ||
            (!inCockpit && requestedView != activeView)) && !recentering && EnsureFadeSurface())
            StartCoroutine(TransitionVrView());
        recenterHeld = pressed;
    }

    private bool WantsCockpit => cockpitSeat != null && repairTool != null && repairTool.ArmsDeployed;

    private void ApplyCockpitView()
    {
        Quaternion heading = Quaternion.Euler(0f, target.eulerAngles.y, 0f);
        transform.SetPositionAndRotation(cockpitSeat.position - heading * cockpitHeadOffset, heading);
    }

    private void PlaceFixedView()
    {
        followedPosition = target.position;
        activeView = SnapView.Default;
        viewHeading = fixedHeading;
        ApplyVrView();
    }

    private void UpdateSnapRequest()
    {
        Vector2 stick = InputControls.ViewStick();
        float strength = Mathf.Max(Mathf.Abs(stick.x), Mathf.Abs(stick.y));
        if (strength <= 0.42f)
        {
            requestedView = SnapView.Default;
        }
        else if (strength >= 0.65f && requestedView == SnapView.Default)
        {
            requestedView = Mathf.Abs(stick.x) > Mathf.Abs(stick.y)
                ? (stick.x > 0f ? SnapView.Right : SnapView.Left)
                : (stick.y > 0f ? SnapView.Front : SnapView.Rear);
        }
    }

    private void ApplySnapDirection()
    {
        activeView = requestedView;
        float offset = activeView switch
        {
            SnapView.Left => 90f,
            SnapView.Right => -90f,
            SnapView.Front => 180f,
            _ => 0f
        };
        viewHeading = activeView == SnapView.Default ? fixedHeading :
            Quaternion.Euler(0f, target.eulerAngles.y + offset, 0f);
    }

    private void ApplyVrView()
    {
        Vector3 offset = viewHeading * (Vector3.back * distance) + Vector3.up * height;
        Quaternion look = Quaternion.LookRotation(Vector3.up * (height * 0.5f) - offset, Vector3.up);
        transform.SetPositionAndRotation(followedPosition + offset, look);
    }

    private bool EnsureFadeSurface()
    {
        if (fadeSurface != null)
            return true;

        var viewer = Camera.main;
        var shader = Resources.Load<Shader>("LeafViewFade");
        if (viewer == null || shader == null)
            return false;

        fadeMaterial = new Material(shader);
        fadeSurface = GameObject.CreatePrimitive(PrimitiveType.Quad);
        fadeSurface.name = "VR viewport fade";
        fadeSurface.SetActive(false);
        fadeSurface.transform.SetParent(viewer.transform, false);
        fadeSurface.transform.localPosition = Vector3.forward * (viewer.nearClipPlane + 0.15f);
        fadeSurface.transform.localScale = Vector3.one * 8f;
        fadeSurface.GetComponent<Renderer>().sharedMaterial = fadeMaterial;
        Destroy(fadeSurface.GetComponent<Collider>());
        return true;
    }

    private IEnumerator TransitionVrView()
    {
        recentering = true;
        fadeMaterial.SetFloat("_Opacity", 0f);
        fadeSurface.SetActive(true);
        yield return FadeView(0f, 1f);
        yield return null;
        if (target != null)
        {
            bool wasInCockpit = inCockpit;
            inCockpit = WantsCockpit;
            if (inCockpit)
            {
                if (!wasInCockpit)
                    cockpitHeadOffset = transform.InverseTransformPoint(fadeSurface.transform.parent.position);
                ApplyCockpitView();
            }
            else
            {
                followedPosition = target.position;
                if (recenterRequested)
                    PlaceFixedView();
                else
                {
                    ApplySnapDirection();
                    ApplyVrView();
                }
            }
        }
        recenterRequested = false;
        yield return null;
        yield return FadeView(1f, 0f);
        fadeSurface.SetActive(false);
        recentering = false;
    }

    private IEnumerator FadeView(float from, float to)
    {
        const float duration = 0.18f;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            fadeMaterial.SetFloat("_Opacity", Mathf.Lerp(from, to, elapsed / duration));
            yield return null;
        }
        fadeMaterial.SetFloat("_Opacity", to);
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        if (fadeSurface != null)
            fadeSurface.SetActive(false);
        recentering = false;
    }

    private void OnDestroy()
    {
        Destroy(fadeSurface);
        Destroy(fadeMaterial);
    }

    public void FocusMode()
    {
        isFocusing = true;
    }

    public void ExitFocusMode()
    {
        isFocusing = false;
    }

    public void ToggleFocusMode()
    {
        isFocusing = !isFocusing;
    }
}
