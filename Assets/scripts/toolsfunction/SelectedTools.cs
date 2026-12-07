using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public class SelectTools : MonoBehaviour
{
    [Header("Buttons Setup")]
    [SerializeField] private  List<Button> buttons = new List<Button>();

    [Header("Scale Settings")]
    public float normalScale = 1f;
    public float selectedScale = 1.2f;

    private Button currentSelected;
    private AlmaFollow alma;
    private Outline previewOutline;


    void Start()
    {
        alma = GetComponentInParent<AlmaFollow>();
        foreach (Button btn in buttons)
        {
            Button capturedBtn = btn;
            btn.onClick.AddListener(() => OnButtonClicked(capturedBtn));
        }
    }

    void OnButtonClicked(Button clickedBtn)
    {
        if (alma != null)
            alma.ShowTools();

        if (currentSelected == clickedBtn)
        {
            StartCoroutine(ScaleSmooth(clickedBtn.transform, normalScale));
            currentSelected = null;
            return;
        }

        foreach (Button btn in buttons)
        {
            if (btn != clickedBtn)
            {
                StartCoroutine(ScaleSmooth(btn.transform, normalScale));
            }
        }

        StartCoroutine(ScaleSmooth(clickedBtn.transform, selectedScale));
        currentSelected = clickedBtn;
    }

    public void SelectedButton(Button currentButton) {
        if (currentButton == currentSelected) return;
        StopAllCoroutines();

        //if (currentSelected == currentButton)
        //{
        //    StartCoroutine(ScaleSmooth(currentButton.transform, normalScale));
        //    currentSelected = null;
        //    return;
        //}

        foreach (Button btn in buttons) {
            if (btn != currentButton)
                StartCoroutine(ScaleSmooth(btn.transform, normalScale));
            else 
                StartCoroutine(ScaleSmooth(btn.transform, selectedScale));
        }

        currentSelected = currentButton;
    }

    public void PreviewTool(Leave.Tool tool)
    {
        StopAllCoroutines();
        RemovePreviewOutline();
        foreach (Button button in buttons)
        {
            bool matches = tool switch
            {
                Leave.Tool.Staub => button.GetComponent<ToolStaub>() != null,
                Leave.Tool.Blitz => button.GetComponent<ToolBlitz>() != null,
                Leave.Tool.Arms => button.GetComponent<ToolConnect>() != null,
                _ => false
            };
            StartCoroutine(ScaleSmooth(button.transform, matches ? selectedScale : normalScale));
            if (!matches)
                continue;

            previewOutline = button.gameObject.AddComponent<Outline>();
            previewOutline.effectColor = new Color(0.2f, 0.9f, 1f);
            previewOutline.effectDistance = new Vector2(4f, -4f);
        }
    }

    public void ClearPreview()
    {
        StopAllCoroutines();
        RemovePreviewOutline();
        foreach (Button button in buttons)
            StartCoroutine(ScaleSmooth(button.transform, button == currentSelected ? selectedScale : normalScale));
    }

    private void RemovePreviewOutline()
    {
        if (previewOutline != null)
        {
            previewOutline.enabled = false;
            Destroy(previewOutline);
            previewOutline = null;
        }
    }


    IEnumerator ScaleSmooth(Transform target, float scale)
    {
        Vector3 start = target.localScale;
        Vector3 end = Vector3.one * scale;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime * 8f;
            target.localScale = Vector3.Lerp(start, end, t);
            yield return null;
        }
    }
}
