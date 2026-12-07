using System.Collections;
using UnityEngine;

public class AlmaFollow : MonoBehaviour
{
    [SerializeField] private Transform _target;
    [SerializeField] private GameObject _projection;
    [SerializeField] private GameObject _almaVisual;
    [SerializeField] private GameObject[] _informationPanels;
    [SerializeField] private GameObject _toolPanel;
    [SerializeField] private float _toolDisplaySeconds = 3.25f;

    private enum Display { Hidden, Information, Tools, Repair }

    private Vector3 _targetOnscreenPosition;
    private Vector3 _targetOffscreenPosition;
    private bool _informationRequested;
    private bool _repairRequested;
    private float _toolDisplayUntil;
    private Display _display;
    private CanvasGroup _toolGroup;
    private CanvasGroup[] _informationGroups;
    private float[] _informationAlpha;

    private void Start()
    {
        _targetOnscreenPosition = _target.localPosition;
        _targetOffscreenPosition = _targetOnscreenPosition + Vector3.down * 15f;
        _target.localPosition = _targetOffscreenPosition;
        _projection.SetActive(false);
        _almaVisual.SetActive(false);

        if (_informationPanels != null)
        {
            _informationGroups = new CanvasGroup[_informationPanels.Length];
            _informationAlpha = new float[_informationPanels.Length];
            for (int i = 0; i < _informationPanels.Length; i++)
                _informationGroups[i] = GetCanvasGroup(_informationPanels[i]);
        }

        if (_toolPanel != null)
        {
            _toolGroup = GetCanvasGroup(_toolPanel);
            SetToolPanelVisible(false);
        }
    }

    public void RequestEnterView()
    {
        _informationRequested = true;
        RefreshDisplay();
    }

    public void RequestLeaveView()
    {
        _informationRequested = false;
        RefreshDisplay();
    }

    public void ShowTools()
    {
        if (_toolGroup == null)
            return;

        _toolDisplayUntil = Time.time + _toolDisplaySeconds;
        RefreshDisplay();
    }

    public void SetRepairDisplay(bool visible)
    {
        _repairRequested = visible;
        RefreshDisplay();
    }

    public bool IsRepairDisplayActive => _repairRequested;

    private void RefreshDisplay()
    {
        Display wanted = _repairRequested ? Display.Repair :
            Time.time < _toolDisplayUntil ? Display.Tools :
            _informationRequested ? Display.Information : Display.Hidden;
        if (_display == wanted)
            return;

        bool wasOverlay = _display == Display.Tools || _display == Display.Repair;
        bool showOverlay = wanted == Display.Tools || wanted == Display.Repair;
        if (_informationGroups != null && wasOverlay != showOverlay)
        {
            for (int i = 0; i < _informationGroups.Length; i++)
            {
                CanvasGroup group = _informationGroups[i];
                if (showOverlay)
                    _informationAlpha[i] = group.alpha;
                group.alpha = showOverlay ? 0f : _informationAlpha[i];
            }
        }

        bool wasHidden = _display == Display.Hidden;
        _display = wanted;
        SetToolPanelVisible(wanted == Display.Tools && _projection.activeSelf);
        if (wanted == Display.Repair)
        {
            StopAllCoroutines();
            _target.localPosition = _targetOnscreenPosition;
            transform.position = _target.position;
            FaceViewer();
            _almaVisual.SetActive(true);
            _projection.SetActive(true);
        }
        else if (wanted == Display.Hidden || wasHidden)
        {
            StopAllCoroutines();
            StartCoroutine(AnimateView(wanted != Display.Hidden));
        }
    }

    private void SetToolPanelVisible(bool visible)
    {
        if (_toolGroup == null)
            return;

        _toolGroup.alpha = visible ? 1f : 0f;
        _toolGroup.interactable = visible;
        _toolGroup.blocksRaycasts = visible;
    }

    private static CanvasGroup GetCanvasGroup(GameObject panel)
    {
        return panel.TryGetComponent(out CanvasGroup group) ? group : panel.AddComponent<CanvasGroup>();
    }

    private IEnumerator AnimateView(bool onscreen)
    {
        Vector3 destination = onscreen ? _targetOnscreenPosition : _targetOffscreenPosition;
        Vector3 start = _target.localPosition;
        float duration = Vector3.Distance(start, destination) / 15f;
        if (onscreen)
            _almaVisual.SetActive(true);
        else
            _projection.SetActive(false);

        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            _target.localPosition = Vector3.Lerp(start, destination, Raumkapsel.Ease.CubicInOut(elapsed / duration));
            yield return null;
        }
        _target.localPosition = destination;
        _projection.SetActive(onscreen);
        SetToolPanelVisible(onscreen && _display == Display.Tools);
        if (!onscreen)
            _almaVisual.SetActive(false);
    }

    private void Update()
    {
        if (_display == Display.Tools && Time.time >= _toolDisplayUntil)
            RefreshDisplay();

        transform.position = Vector3.Lerp(transform.position, _target.position, Time.deltaTime * 14.5f);
        FaceViewer();
    }

    private void FaceViewer()
    {
        var viewer = Camera.main;
        if (viewer != null)
            transform.LookAt(viewer.transform);
    }
}
