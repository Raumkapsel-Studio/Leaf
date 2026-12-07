using UnityEngine;
using UnityEngine.UI;

public class BatteryManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Slider batterySlider;

    [Header("Settings")]
    [SerializeField] private bool batteryEnabled;
    [SerializeField] private float drainSpeed = 0.2f;
    [SerializeField] private float lineengry = 0.05f;
    [SerializeField] private float hinweisengry = 0.1f;
    [SerializeField] private float connectengry = 0.2f;

    private bool batteryusing = false;

    [Header("Buss")]
    [SerializeField] private GameObject Bussicon;

    private void Awake()
    {
        if (batteryEnabled)
            return;

        if (batterySlider != null)
        {
            if (!batterySlider.TryGetComponent(out CanvasGroup display))
                display = batterySlider.gameObject.AddComponent<CanvasGroup>();
            display.alpha = 0f;
            display.interactable = false;
            display.blocksRaycasts = false;
        }

        if (Bussicon != null)
            Bussicon.SetActive(false);
    }

    void Update()
    {
        if (!batteryEnabled || batterySlider == null)
            return;

        if(batteryusing)
        {
            if (batterySlider == null) return;

            batterySlider.value -= drainSpeed * Time.deltaTime;
            batterySlider.value = Mathf.Clamp01(batterySlider.value);
        }

        checkBatteryBuss();
    }

    public bool IsLowBattery()
    {
        return batteryEnabled && batterySlider != null && batterySlider.value <= 0f;
    }

    public void UseBattery()
    {
        batteryusing = true;
    }

    public void StopBattery()
    {
        batteryusing = false;
    }

    public void GetLineEnergy()
    {
        if (!batteryEnabled || batterySlider == null) return;

        batterySlider.value += lineengry;

        batterySlider.value = Mathf.Clamp01(batterySlider.value);

        Debug.Log("Get Energy" + lineengry);

    }

    public void GetHinweisEnergy()
    {
        if (!batteryEnabled || batterySlider == null) return;

        batterySlider.value += hinweisengry;

        batterySlider.value = Mathf.Clamp01(batterySlider.value);

        Debug.Log("Get Energy" + hinweisengry);
    }

    public void GetConnectEnergy()
    {
        if (!batteryEnabled || batterySlider == null) return;

        batterySlider.value += connectengry;

        batterySlider.value = Mathf.Clamp01(batterySlider.value);

        Debug.Log("Get Energy" + connectengry);
    }

    private void checkBatteryBuss()
    {
        if (Bussicon != null)
            Bussicon.SetActive(batterySlider.value >= 0.9f);
    }
}
