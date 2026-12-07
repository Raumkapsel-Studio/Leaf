using UnityEngine;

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

        private int _currentTool = (int)Tool.EmptyStart;
        private int _nextTool = (int)Tool.EmptyStart;
        private int _previewTool = (int)Tool.EmptyStart;
        private bool _hasPreview;

        // allows polling for single frame tool change event
        public static bool GetToolPressed(Tool tool) => _instance != null &&
            _instance._currentTool != _instance._nextTool && (Tool)_instance._nextTool == tool;

        private void Start() {
            Debug.Assert(_instance == null, "Multiple Tools instances detected!");
            _instance = this;
        }

        private void Update() {
            _currentTool = _nextTool;

            int step = (InputControls.ToolCycleForward() ? 1 : 0) -
                (InputControls.ToolCycleBackward() ? 1 : 0);
            if (Raumkapsel.VR.Configuration.IsVrActive())
            {
                if (_alma != null && _alma.IsRepairDisplayActive)
                    return;
                if (step != 0)
                {
                    _previewTool = Mathf.Clamp(_previewTool + step, (int)Tool.EmptyStart, (int)Tool.EmptyEnd);
                    _hasPreview = true;
                    _alma?.ShowTools();
                    _selection?.PreviewTool((Tool)_previewTool);
                }
                if (!_hasPreview || !Raumkapsel.VR.Input.GetRightTriggerPressed())
                    return;
                _hasPreview = false;
                _selection?.ClearPreview();
                _nextTool = _previewTool;
            }
            else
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
    }
}
