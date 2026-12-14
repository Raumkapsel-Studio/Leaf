using UnityEngine;
using System.Linq;

namespace Leave {

    public enum Tool {
        _Min,
        EmptyStart,
        //Uv,
        Staub,
        Blitz,
        Arms,
        //Sett,
        EmptyEnd,
        _Max,
    }

    [DefaultExecutionOrder(-50)]
    public class Tools : MonoBehaviour {
        private static Tools _instance;

        [SerializeField] private AudioSource _toolSwitchSource;
        [SerializeField] private AlmaFollow _alma;
        [SerializeField] private SelectTools _selection;
        [SerializeField] private FlightLesson _flightLesson;
        [SerializeField] private LevelRoom _levelRoom;

        private int _currentTool = (int)Tool.EmptyStart;
        private int _nextTool = (int)Tool.EmptyStart;
        private enum MenuPage { Closed, Main, Tools, Progress, Levels, Options, RepairAlert }
        private MenuPage _page;
        private int _row;
        private ShipHeadlamp _headlamp;
        private BrokenStation[] _repairStations;
        private ShowHinweis[] _knowledgePoints;
        private double _missionStartedAt;
        private double _lessonStartedAt;
        private double _roomOpenedAt;
        private int _elapsedSeconds;
        private int _repaired;
        private int _knowledgeFound;
        private bool _missionComplete;
        private BrokenStation _nearbyRepair;
        private MenuPage _pageBeforeAlert;
        private int _rowBeforeAlert;
        private const float AlertRange = 7f;
        private const float AlertExitRange = 9f;
        private static readonly string[] MainEntries = { "Werkzeuge", "Spielstand", "Level", "Optionen" };
        private static readonly string[] AlertEntries = { "Menü öffnen" };
        private static readonly string[] LevelEntries = {
            "00  Flugstunde", "01  Subatomar", "02  Atomar", "03  Molekular",
            "04  Mikroskopisch – Zellulär", "05  Blattgewebe", "06  Makroskopisch", "Zurück"
        };
        private const int CurrentLevelRow = 3;
        private static readonly string[] ToolEntries = { "Kein Werkzeug", "Staub", "Blitz", "Greifarme", "Zurück" };
        private static readonly Tool[] ToolChoices = { Tool.EmptyStart, Tool.Staub, Tool.Blitz, Tool.Arms };

        // allows polling for single frame tool change event
        public static bool GetToolPressed(Tool tool) => _instance != null &&
            _instance._currentTool != _instance._nextTool && (Tool)_instance._nextTool == tool;

        private void Start() {
            Debug.Assert(_instance == null, "Multiple Tools instances detected!");
            _instance = this;
            _headlamp = GetComponentInChildren<ShipHeadlamp>();
            if (Raumkapsel.VR.Configuration.IsVrActive()) {
                _repairStations = FindObjectsByType<BrokenStation>(FindObjectsSortMode.None)
                    .Where(station => station.isActiveAndEnabled && station.IsRepairable).ToArray();
                _knowledgePoints = FindObjectsByType<ShowHinweis>(FindObjectsSortMode.None)
                    .Where(point => point.isActiveAndEnabled && point.IsKnowledgePoint).ToArray();
                _missionStartedAt = Time.unscaledTimeAsDouble;
            }
        }

        private void LateUpdate() {
            if (Raumkapsel.VR.Configuration.IsVrActive() && !_enteredGame && !_levelRoom.IsOpen)
                OpenLevelRoom();
        }

        private bool _enteredGame;

        private void OpenLevelRoom() {
            CloseMenu(hideInformation: true);
            _alma.ShowKnowledge(false);
            _roomOpenedAt = Time.unscaledTimeAsDouble;
            _levelRoom.Show(level => {
                _enteredGame = true;
                if (!_flightLesson.IsActive)
                    _missionStartedAt += Time.unscaledTimeAsDouble - _roomOpenedAt;
                SelectLevel(level);
            });
        }

        private void SelectLevel(int level) {
            if (level == 0 && !_flightLesson.IsActive) {
                _lessonStartedAt = Time.unscaledTimeAsDouble;
                _nearbyRepair = null;
                _flightLesson.Begin();
            } else if (level == CurrentLevelRow && _flightLesson.IsActive) {
                _flightLesson.End();
                _missionStartedAt += Time.unscaledTimeAsDouble - _lessonStartedAt;
            }
        }

        private void Update() {
            _currentTool = _nextTool;

            int step = (InputControls.ToolCycleForward() ? 1 : 0) -
                (InputControls.ToolCycleBackward() ? 1 : 0);
            if (Raumkapsel.VR.Configuration.IsVrActive()) {
                if (_levelRoom.IsOpen)
                    return;
                if (!_flightLesson.IsActive)
                    UpdateMissionProgress();
                UpdateVrMenu(step);
            } else
            {
                if (step == 0)
                    return;
                _nextTool = Mathf.Clamp(_currentTool + step, (int)Tool.EmptyStart, (int)Tool.EmptyEnd);
                _alma?.ShowTools();
            }
            if (_nextTool == _currentTool)
                return;

            if (_toolSwitchSource != null)
                _toolSwitchSource.Play();
            if ((_nextTool == (int)Tool.EmptyStart || _nextTool == (int)Tool.EmptyEnd) && _selection != null)
                _selection.SelectedButton(null);
        }

        private void UpdateMissionProgress() {
            if (_missionComplete)
                return;
            int repaired = 0;
            int knowledgeFound = 0;
            foreach (var station in _repairStations)
                if (station.IsJoined)
                    repaired++;
            foreach (var point in _knowledgePoints)
                if (point.IsDiscovered)
                    knowledgeFound++;

            int seconds = (int)(Time.unscaledTimeAsDouble - _missionStartedAt);
            _missionComplete = _repairStations.Length > 0 && _knowledgePoints.Length > 0 &&
                repaired == _repairStations.Length && knowledgeFound == _knowledgePoints.Length;
            bool changed = seconds != _elapsedSeconds || repaired != _repaired || knowledgeFound != _knowledgeFound;
            _elapsedSeconds = seconds;
            _repaired = repaired;
            _knowledgeFound = knowledgeFound;
            if (_page == MenuPage.Progress && (changed || _missionComplete))
                RefreshMenu();
        }

        private void UpdateVrMenu(int step) {
            if (_alma == null)
                return;
            if (!_flightLesson.IsActive)
                UpdateRepairAlert();
            if (_alma.IsShowingBoostLoad)
                return;
            bool confirm = Raumkapsel.VR.Input.GetRightTriggerPressed();
            if (_alma.IsShowingKnowledge) {
                if (confirm || Raumkapsel.VR.Input.RightGripTapped) {
                    if (confirm && (_page is MenuPage.Closed or MenuPage.RepairAlert))
                        OpenPage(MenuPage.Main);
                    _alma.ShowKnowledge(false);
                }
                return;
            }
            if (Raumkapsel.VR.Input.RightGripTapped) {
                if (_page != MenuPage.Closed) {
                    CloseMenu(hideInformation: true);
                } else if (_alma.IsShowingInformation) {
                    _alma.RequestLeaveView();
                } else {
                    OpenPage(MenuPage.Main);
                }
                return;
            }
            if (_page is MenuPage.Closed or MenuPage.RepairAlert) {
                if (confirm)
                    OpenPage(MenuPage.Main);
                return;
            }

            if (step != 0) {
                int count = _page switch {
                    MenuPage.Main => MainEntries.Length,
                    MenuPage.Tools => ToolEntries.Length,
                    MenuPage.Options => _headlamp != null ? 3 : 2,
                    MenuPage.Levels => LevelEntries.Length,
                    _ => 1
                };
                _row = (_row + step + count) % count;
                RefreshMenu();
            }
            if (!confirm)
                return;

            switch (_page) {
                case MenuPage.Main:
                    var page = (MenuPage)((int)MenuPage.Tools + _row);
                    OpenPage(page, page == MenuPage.Levels && !_flightLesson.IsActive ? CurrentLevelRow : 0);
                    break;
                case MenuPage.Tools when _row < ToolChoices.Length:
                    _nextTool = (int)ToolChoices[_row];
                    CloseMenu();
                    break;
                case MenuPage.Options when _row == 0:
                    OpenLevelRoom();
                    break;
                case MenuPage.Options when _headlamp != null && _row == 1:
                    _headlamp.Toggle();
                    RefreshMenu();
                    break;
                case MenuPage.Levels when _row == LevelEntries.Length - 1:
                    OpenPage(MenuPage.Main, (int)MenuPage.Levels - (int)MenuPage.Tools);
                    break;
                case MenuPage.Levels when LevelRoom.Available(_row):
                    CloseMenu();
                    SelectLevel(_row);
                    break;
                case MenuPage.Levels:
                    break;
                default:
                    int mainRow = (int)_page - (int)MenuPage.Tools;
                    OpenPage(MenuPage.Main, mainRow);
                    break;
            }
        }

        private void UpdateRepairAlert() {
            Vector3 position = transform.position;
            if (IsOpen(_nearbyRepair) &&
                (_nearbyRepair.transform.position - position).sqrMagnitude <= AlertExitRange * AlertExitRange)
                return;

            var nearest = (BrokenStation)null;
            float closest = AlertRange * AlertRange;
            foreach (var station in _repairStations) {
                if (!IsOpen(station))
                    continue;
                float distance = (station.transform.position - position).sqrMagnitude;
                if (distance > closest)
                    continue;
                nearest = station;
                closest = distance;
            }
            if (_nearbyRepair == nearest)
                return;
            _nearbyRepair = nearest;
            if (nearest == null) {
                if (_page == MenuPage.RepairAlert) {
                    if (_pageBeforeAlert == MenuPage.Closed)
                        CloseMenu();
                    else
                        OpenPage(_pageBeforeAlert, _rowBeforeAlert);
                }
            } else {
                if (_page != MenuPage.RepairAlert) {
                    _pageBeforeAlert = _page;
                    _rowBeforeAlert = _row;
                }
                OpenPage(MenuPage.RepairAlert);
            }
        }

        private static bool IsOpen(BrokenStation station) =>
            station != null && station.isActiveAndEnabled && station.IsRepairable && !station.isFixed();

        private void OpenPage(MenuPage page, int row = 0) {
            _page = page;
            _row = row;
            if (page == MenuPage.Main)
                _flightLesson.OnMenuOpened();
            RefreshMenu();
        }

        private void CloseMenu(bool hideInformation = false) {
            _page = MenuPage.Closed;
            if (hideInformation)
                _alma.RequestLeaveView();
            _alma.CloseMenu();
        }

        private void RefreshMenu() {
            switch (_page) {
                case MenuPage.Main:
                    _alma.ShowMenu("ALMA", null, MainEntries, _row);
                    break;
                case MenuPage.RepairAlert:
                    _alma.ShowMenu("Verbindungsfehler", "Offene Bruchstelle in Reichweite", AlertEntries, 0, warning: true);
                    break;
                case MenuPage.Tools:
                    _alma.ShowMenu("Werkzeuge", null, ToolEntries, _row);
                    break;
                case MenuPage.Progress:
                    if (_flightLesson.IsActive) {
                        _alma.ShowMenu("00 Flugstunde", $"Wissenskugeln   {_flightLesson.Collected} / {_flightLesson.Total}",
                            new[] { "Zurück" }, _row);
                        break;
                    }
                    string clockLabel = _missionComplete ? "Endzeit" : "Zeit";
                    _alma.ShowMenu("Spielstand",
                        $"Bruchstellen   {_repaired} / {_repairStations.Length}\n" +
                        $"Wissenskugeln   {_knowledgeFound} / {_knowledgePoints.Length}\n" +
                        $"{clockLabel}   {_elapsedSeconds / 60:00}:{_elapsedSeconds % 60:00}",
                        new[] { "Zurück" }, _row);
                    break;
                case MenuPage.Options:
                    var entries = _headlamp == null ? new[] { "Hangar", "Zurück" } :
                        new[] { "Hangar", _headlamp.IsOn ? "Scheinwerfer ausschalten" : "Scheinwerfer einschalten", "Zurück" };
                    _alma.ShowMenu("Optionen", null, entries, _row);
                    break;
                case MenuPage.Levels:
                    string status = _row == 0 ? (_flightLesson.IsActive ? "Aktuelles Level" : "Tutorial starten") :
                        _row == CurrentLevelRow ? (_flightLesson.IsActive ? "Zurück zu 03 Molekular" : "Aktuelles Level") :
                        _row == LevelEntries.Length - 1 ? null : "In Vorbereitung";
                    _alma.ShowMenu("Level", status, LevelEntries, _row);
                    break;
            }
        }
    }
}
