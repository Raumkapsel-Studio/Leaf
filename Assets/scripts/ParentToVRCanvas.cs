using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ParentToVRCanvas : MonoBehaviour {
    [SerializeField] private Transform _vrCanvas;

    [SerializeField] private Vector3 _localPosition;
    [SerializeField] private Vector3 _localScale;

    private void Start() {
        transform.parent = _vrCanvas;
        GetComponent<RectTransform>().localPosition = _localPosition;
        transform.localScale = _localScale;
    }
}
