using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class AlmaFollow : MonoBehaviour
{
    [SerializeField] private Transform _target;
    [SerializeField] private GameObject _projection;
    [SerializeField] private GameObject _almaVisual;
    [SerializeField] private GameObject[] _informationPanels;
    [SerializeField] private GameObject _toolPanel;
    [SerializeField] private float _toolDisplaySeconds = 3.25f;

    private enum Display { Hidden, Information, Tools, Menu, Repair }

    private Vector3 _targetOnscreenPosition;
    private Vector3 _targetOffscreenPosition;
    private bool _informationRequested;
    private bool _repairRequested;
    private float _toolDisplayUntil;
    private Display _display;
    private CanvasGroup _toolGroup;
    private CanvasGroup[] _informationGroups;
    private float[] _informationAlpha;
    private GameObject _menu;
    private Text _menuTitle;
    private Text _menuDetail;
    private readonly Text[] _menuRows = new Text[5];
    private bool _menuRequested;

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
    public bool IsShowingInformation => _display == Display.Information;

    public void ShowMenu(string title, string detail, string[] entries, int selected, bool warning = false)
    {
        if (_menu == null)
            CreateMenu();

        _menuTitle.text = title;
        _menuTitle.color = warning ? new Color(1f, 0.39f, 0.34f) : Color.white;
        _menuDetail.text = detail ?? string.Empty;
        for (int i = 0; i < _menuRows.Length; i++)
        {
            Text row = _menuRows[i];
            row.gameObject.SetActive(i < entries.Length);
            if (i >= entries.Length)
                continue;
            row.text = i == selected ? "›  " + entries[i] : "    " + entries[i];
            row.color = i == selected ? new Color(0.35f, 0.96f, 1f) : Color.white;
        }
        _menuRequested = true;
        RefreshDisplay();
    }

    public void CloseMenu()
    {
        _menuRequested = false;
        RefreshDisplay();
    }

    private void CreateMenu()
    {
        var toolRect = (RectTransform)_toolPanel.transform;
        _menu = new GameObject("ALMA-Menü", typeof(RectTransform), typeof(Image));
        _menu.layer = _toolPanel.layer;
        var rect = (RectTransform)_menu.transform;
        rect.SetParent(toolRect.parent, false);
        rect.localPosition = toolRect.localPosition;
        rect.localRotation = toolRect.localRotation;
        rect.localScale = toolRect.localScale * 2f;
        rect.sizeDelta = new Vector2(560f, 400f);
        var background = _menu.GetComponent<Image>();
        background.color = new Color(0.035f, 0.09f, 0.14f, 0.98f);
        background.raycastTarget = false;

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        _menuTitle = AddLabel(rect, font, 38, 163f);
        _menuDetail = AddLabel(rect, font, 24, 115f);
        for (int i = 0; i < _menuRows.Length; i++)
            _menuRows[i] = AddLabel(rect, font, 30, 65f - i * 44f);
        AddLabel(rect, font, 21, -169f).text = "A/B  Blättern   Trigger  OK   Rechter Grip  Schließen";
        _menu.SetActive(false);
    }

    private static Text AddLabel(RectTransform parent, Font font, int size, float y)
    {
        var label = new GameObject("Menütext", typeof(RectTransform), typeof(Text));
        label.layer = parent.gameObject.layer;
        var rect = (RectTransform)label.transform;
        rect.SetParent(parent, false);
        rect.sizeDelta = new Vector2(500f, 48f);
        rect.anchoredPosition = new Vector2(0f, y);
        var text = label.GetComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.alignment = TextAnchor.MiddleLeft;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }

    private void RefreshDisplay()
    {
        Display wanted = _repairRequested ? Display.Repair :
            _menuRequested ? Display.Menu :
            Time.time < _toolDisplayUntil ? Display.Tools :
            _informationRequested ? Display.Information : Display.Hidden;
        if (_display == wanted)
            return;

        bool wasOverlay = _display is Display.Tools or Display.Repair or Display.Menu;
        bool showOverlay = wanted is Display.Tools or Display.Repair or Display.Menu;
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
        if (_menu != null)
            _menu.SetActive(wanted == Display.Menu && _projection.activeSelf);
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
        if (_menu != null)
            _menu.SetActive(onscreen && _display == Display.Menu);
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
