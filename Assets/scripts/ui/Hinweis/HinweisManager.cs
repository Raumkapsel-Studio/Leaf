using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class HinweisManager : MonoBehaviour
{
    [SerializeField] private GameObject Infropannel;
    [SerializeField] private GameObject hinweispannel;
    [SerializeField] private TMP_Text textTarget;
    private Text vrText;

    private string[] messages = new string[7]
    {
        "Hier befindet man sich in der inneren Membran.",
        "Der Durchmesser dieses Ortes beträgt 7,3 Nanometer.",
        "Mehrere Komplexe füllen diesen Ort.",
        "Die Umwandlung von Energie macht diesen Ort zu einem lebensnotwendigen.",
        "Was man sieht, sieht man hier nur einmal ist aber vielfach vorhanden.",
        "Hier wird Energie gesammelt und entsprechend weitergeleitet.",
        "Alles hier kann sich an die umgebenden Bedingungen anpassen."
    };

    void Start()
    {
        
    }

    public void AssignTexts(string currenttxt)
    {
        if (Raumkapsel.VR.Configuration.IsVrActive())
        {
            if (vrText == null)
                PrepareVrText();
            vrText.text = currenttxt.Trim();
        }
        else
            textTarget.text = currenttxt;

        Infropannel.SetActive(false);
        hinweispannel.SetActive(true);
    }

    private void PrepareVrText()
    {
        RectTransform label = textTarget.rectTransform;
        textTarget.enabled = false;

        var backing = new GameObject("Hinweis-Kontrastfläche", typeof(RectTransform), typeof(Image));
        backing.layer = textTarget.gameObject.layer;
        var rect = (RectTransform)backing.transform;
        rect.SetParent(label.parent, false);
        rect.anchoredPosition3D = new Vector3(0f, 0f, -8f);
        rect.sizeDelta = new Vector2(492f, 304f);
        var image = backing.GetComponent<Image>();
        image.color = new Color(0.025f, 0.04f, 0.08f, 0.97f);
        image.raycastTarget = false;
        var textObject = new GameObject("VR-Hinweistext", typeof(RectTransform), typeof(Text));
        textObject.layer = backing.layer;
        var textRect = (RectTransform)textObject.transform;
        textRect.SetParent(rect, false);
        textRect.anchoredPosition3D = new Vector3(0f, 0f, -1f);
        textRect.sizeDelta = new Vector2(432f, 260f);
        vrText = textObject.GetComponent<Text>();
        vrText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        vrText.fontSize = 44;
        vrText.resizeTextForBestFit = true;
        vrText.resizeTextMinSize = 28;
        vrText.resizeTextMaxSize = 44;
        vrText.alignment = TextAnchor.MiddleCenter;
        vrText.color = Color.white;
        vrText.raycastTarget = false;
    }

    public void Reset()
    {
        textTarget.text = null;
        if (vrText != null)
            vrText.text = string.Empty;

        Infropannel.SetActive(false);
        hinweispannel.SetActive(false);
    }
}
