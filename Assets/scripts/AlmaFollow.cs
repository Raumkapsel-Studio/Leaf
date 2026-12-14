using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class AlmaFollow : MonoBehaviour
{
    [SerializeField] private Transform _target;
    [SerializeField] private GameObject _projection;
    [SerializeField] private GameObject _almaVisual;
    [SerializeField] private Transform _visibleVoiceRing;
    [SerializeField] private GameObject[] _informationPanels;
    [SerializeField] private GameObject _toolPanel;
    [SerializeField] private float _toolDisplaySeconds = 3.25f;

    private enum Display { Hidden, Information, Knowledge, Tools, Menu, Repair, BoostLoad }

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
    private readonly Text[] _menuRows = new Text[8];
    private bool _menuRequested;
    private bool _errorVoicePending;
    private AudioSource _voiceSource;
    private float[] _voiceSamples;
    private Vector3 _ringRestScale;
    private Quaternion _ringRestRotation;
    private float _ringVoiceLevel;
    private bool _knowledgeRequested;
    private bool _inLevelRoom;

    public void SetRoomPosition(Vector3? position)
    {
        StopAllCoroutines();
        _inLevelRoom = position.HasValue;
        _projection.SetActive(false);
        _almaVisual.SetActive(_inLevelRoom);
        if (position.HasValue)
            transform.position = position.Value;
        else
        {
            _target.localPosition = _targetOffscreenPosition;
            transform.position = _target.position;
            _display = Display.Hidden;
            RefreshDisplay();
        }
    }
    private GameObject _boostPanel;
    private Text _boostPercent;
    private Text _boostStatus;
    private Image _boostBar;
    private bool _boostRequested;
    private int _lastBoostPercent = -1;
    private int _lastBoostSeconds = -1;
    private bool _lastBoosting;

    private void Start()
    {
        _targetOnscreenPosition = _target.localPosition;
        _targetOffscreenPosition = _targetOnscreenPosition + Vector3.down * 15f;
        _target.localPosition = _targetOffscreenPosition;
        _projection.SetActive(false);
        _almaVisual.SetActive(false);
        if (_visibleVoiceRing != null)
        {
            _ringRestScale = _visibleVoiceRing.localScale;
            _ringRestRotation = _visibleVoiceRing.localRotation;
        }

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
    public bool IsShowingKnowledge => _display == Display.Knowledge;
    public bool IsShowingBoostLoad => _display == Display.BoostLoad;

    public void ShowBoostLoad(bool visible, float load, float secondsRemaining, bool boosting)
    {
        if (visible)
        {
            if (_boostPanel == null)
                CreateBoostPanel();
            int percent = Mathf.FloorToInt(load * 100f + 0.0001f);
            int seconds = Mathf.CeilToInt(secondsRemaining);
            if (percent != _lastBoostPercent)
                _boostPercent.text = $"{percent} %";
            if (percent != _lastBoostPercent || seconds != _lastBoostSeconds || boosting != _lastBoosting)
                _boostStatus.text = seconds > 0 ? $"Antrieb gesperrt · {seconds} s" :
                    boosting ? (percent >= 90 ? "Kritisch · Boost loslassen" : "Achtung · Boost überhitzt") :
                    "Boost aus · Antrieb kühlt ab";
            _lastBoostPercent = percent;
            _lastBoostSeconds = seconds;
            _lastBoosting = boosting;
            _boostBar.rectTransform.anchorMax = new Vector2(load, 1f);
            _boostBar.color = seconds > 0 || percent >= 90 ? new Color(1f, 0.31f, 0.26f) :
                new Color(1f, 0.72f, 0.31f);
        }
        if (_boostRequested == visible)
            return;
        _boostRequested = visible;
        RefreshDisplay();
    }

    private void CreateBoostPanel()
    {
        RectTransform panel = CreatePanel("ALMA-Boostanzeige", new Vector2(560f, 310f));
        _boostPanel = panel.gameObject;
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        AddLabel(panel, font, 36, 110f).text = "Power Boost";
        _boostPercent = AddLabel(panel, font, 44, 44f);
        var bar = new GameObject("Auslastung", typeof(RectTransform), typeof(Image));
        bar.layer = panel.gameObject.layer;
        var barRect = (RectTransform)bar.transform;
        barRect.SetParent(panel, false);
        barRect.anchoredPosition = new Vector2(0f, -23f);
        barRect.sizeDelta = new Vector2(500f, 23f);
        bar.GetComponent<Image>().color = new Color(0.20f, 0.25f, 0.33f);
        bar.GetComponent<Image>().raycastTarget = false;
        var fill = new GameObject("Füllstand", typeof(RectTransform), typeof(Image));
        fill.layer = bar.layer;
        var fillRect = (RectTransform)fill.transform;
        fillRect.SetParent(barRect, false);
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        _boostBar = fill.GetComponent<Image>();
        _boostBar.raycastTarget = false;
        _boostStatus = AddLabel(panel, font, 25, -94f);
        _boostPanel.SetActive(false);
    }

    public void ShowKnowledge(bool visible)
    {
        _knowledgeRequested = visible;
        RefreshDisplay();
    }

    public void ShowMenu(string title, string detail, string[] entries, int selected, bool warning = false)
    {
        if (_menu == null)
            CreateMenu();

        _menuTitle.text = title;
        _errorVoicePending = warning;
        _menuTitle.color = warning ? new Color(1f, 0.39f, 0.34f) : Color.white;
        _menuDetail.text = detail ?? string.Empty;
        for (int i = 0; i < _menuRows.Length; i++)
        {
            Text row = _menuRows[i];
            row.gameObject.SetActive(i < entries.Length);
            if (i >= entries.Length)
                continue;
            bool compact = entries.Length > 5;
            row.fontSize = compact ? 25 : 30;
            row.rectTransform.anchoredPosition = new Vector2(0f, compact ? 76f - i * 31f : 54f - i * 44f);
            row.text = i == selected ? "›  " + entries[i] : "    " + entries[i];
            row.color = i == selected ? new Color(0.35f, 0.96f, 1f) : Color.white;
        }
        _menuRequested = true;
        RefreshDisplay();
    }

    public void CloseMenu()
    {
        _errorVoicePending = false;
        _menuRequested = false;
        RefreshDisplay();
    }

    private void CreateMenu()
    {
        var rect = CreatePanel("ALMA-Menü", new Vector2(560f, 400f));
        _menu = rect.gameObject;
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        _menuTitle = AddLabel(rect, font, 38, 163f);
        _menuDetail = AddLabel(rect, font, 22, 111f);
        _menuDetail.rectTransform.sizeDelta = new Vector2(500f, 82f);
        for (int i = 0; i < _menuRows.Length; i++)
            _menuRows[i] = AddLabel(rect, font, 30, 54f - i * 44f);
        AddLabel(rect, font, 21, -169f).text = "A/B  Blättern   Trigger  OK   Rechter Grip  Schließen";
        _menu.SetActive(false);
    }

    private RectTransform CreatePanel(string name, Vector2 size)
    {
        var toolRect = (RectTransform)_toolPanel.transform;
        var panel = new GameObject(name, typeof(RectTransform), typeof(Image));
        panel.layer = _toolPanel.layer;
        var rect = (RectTransform)panel.transform;
        rect.SetParent(toolRect.parent, false);
        rect.localPosition = toolRect.localPosition;
        rect.localRotation = toolRect.localRotation;
        rect.localScale = toolRect.localScale * 2f;
        rect.sizeDelta = size;
        var background = panel.GetComponent<Image>();
        background.color = new Color(0.035f, 0.09f, 0.14f, 0.98f);
        background.raycastTarget = false;

        return rect;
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
        Display wanted = _boostRequested ? Display.BoostLoad :
            _repairRequested ? Display.Repair :
            _knowledgeRequested ? Display.Knowledge :
            _menuRequested ? Display.Menu :
            Time.time < _toolDisplayUntil ? Display.Tools :
            _informationRequested ? Display.Information : Display.Hidden;
        if (_display == wanted)
            return;

        bool wasOverlay = _display is Display.Tools or Display.Repair or Display.Menu or Display.BoostLoad;
        bool showOverlay = wanted is Display.Tools or Display.Repair or Display.Menu or Display.BoostLoad;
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
        if (wanted is Display.Repair or Display.BoostLoad)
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
        if (_boostPanel != null)
            _boostPanel.SetActive(wanted == Display.BoostLoad && _projection.activeSelf);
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
        if (_inLevelRoom)
        {
            FaceViewer();
            return;
        }
        if (_display == Display.Tools && Time.time >= _toolDisplayUntil)
            RefreshDisplay();

        transform.position = Vector3.Lerp(transform.position, _target.position, Time.deltaTime * 14.5f);
        FaceViewer();
        if (_errorVoicePending && _menu != null && _menu.activeInHierarchy && _projection.activeInHierarchy)
            PlayErrorVoice();
        UpdateVoiceRing();
    }

    private void PlayErrorVoice()
    {
        _errorVoicePending = false;
        if (_voiceSource == null)
        {
            _voiceSource = gameObject.AddComponent<AudioSource>();
            _voiceSource.playOnAwake = false;
            _voiceSource.spatialBlend = 0f;
            _voiceSource.clip = Resources.Load<AudioClip>("AlmaError");
            if (_voiceSource.clip != null)
            {
                var clip = _voiceSource.clip;
                _voiceSamples = new float[clip.samples * clip.channels];
                if (!clip.GetData(_voiceSamples, 0))
                    _voiceSamples = null;
            }
            foreach (var ring in _almaVisual.GetComponentsInChildren<Weltenzimmer.LineDrag>(true))
                ring.FollowVoice(_voiceSource);
        }
        if (_voiceSource.clip == null)
            return;

        foreach (var eye in _almaVisual.GetComponentsInChildren<EyeAnimation>())
        {
            if (!eye.isActiveAndEnabled)
                continue;
            eye.Blink();
            break;
        }
        _voiceSource.Play();
    }

    private void UpdateVoiceRing()
    {
        if (_visibleVoiceRing == null || _voiceSource == null)
            return;

        float target = 0f;
        if (_voiceSource.isPlaying && _voiceSamples != null)
        {
            var clip = _voiceSource.clip;
            int start = Mathf.Min(_voiceSamples.Length - 1, _voiceSource.timeSamples * clip.channels);
            int end = Mathf.Min(_voiceSamples.Length, start + clip.frequency * clip.channels / 35);
            float energy = 0f;
            for (int i = start; i < end; i++)
                energy += _voiceSamples[i] * _voiceSamples[i];
            target = Mathf.Clamp01(Mathf.Sqrt(energy / (end - start)) * 6f);
        }
        float response = target > _ringVoiceLevel ? 32f : 15f;
        _ringVoiceLevel = Mathf.Lerp(_ringVoiceLevel, target, 1f - Mathf.Exp(-response * Time.deltaTime));
        _visibleVoiceRing.localScale = _ringRestScale * (1f + 0.30f * _ringVoiceLevel);
        _visibleVoiceRing.localRotation = _ringRestRotation * Quaternion.Euler(10f * _ringVoiceLevel, 0f, 0f);
    }

    private void FaceViewer()
    {
        var viewer = Camera.main;
        if (viewer != null)
            transform.LookAt(viewer.transform);
    }
}
