using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AlmaFollow : MonoBehaviour {
    
    [SerializeField] private Transform _target;
    [SerializeField] private GameObject _projection;

    enum Position {
        Onscreen,
        Offscreen,
    }

    private Vector3 _targetOnscreenPosition;
    private Vector3 _targetOffscreenPosition;

    private void Start() {
        _targetOnscreenPosition = _target.localPosition;
        _targetOffscreenPosition = _targetOnscreenPosition + new Vector3(0f, -25f, 0f);
        _target.localPosition = _targetOffscreenPosition;
        _projection.SetActive(false);
    }

    public void RequestEnterView() {
        StopAllCoroutines();
        StartCoroutine(_doAnimation(Position.Onscreen));
    }

    public void RequestLeaveView() {
        StopAllCoroutines();
        StartCoroutine(_doAnimation(Position.Offscreen));
    }

    private IEnumerator _doAnimation(Position wanted) {
        // moves _target object to specified local position over time

        Vector3 toLocal = wanted == Position.Onscreen ? _targetOnscreenPosition : _targetOffscreenPosition;
        Vector3 fromLocal = _target.localPosition;
        float duration = Vector3.Distance(fromLocal, toLocal) / 10f;
        float time = 0.0f;

        if (wanted == Position.Offscreen)
            _projection.SetActive(false);
        else 
            gameObject.SetActive(true);

        while (time <= duration) {
            time += Time.deltaTime;
            float nrm = time / duration;
        
            _target.localPosition = Vector3.Lerp(fromLocal, toLocal, Raumkapsel.Ease.CubicInOut(nrm));

            yield return new WaitForEndOfFrame();
        }

        if (wanted == Position.Onscreen)
            _projection.SetActive(true);

        gameObject.SetActive(wanted == Position.Onscreen);
    }


    void Update() {
        // lerp actual alma object towards target position
        transform.position = Vector3.Lerp(transform.position, _target.position, Time.deltaTime * 14.5f);    
        transform.LookAt(Camera.main.transform);
    }
}
