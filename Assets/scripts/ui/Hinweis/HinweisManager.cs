using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class HinweisManager : MonoBehaviour
{
    [SerializeField] private GameObject Infropannel;
    [SerializeField] private GameObject hinweispannel;
    [SerializeField] private TMP_Text textTarget;
    private bool vrTextPrepared;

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
        textTarget.text = currenttxt;
        if (Raumkapsel.VR.Configuration.IsVrActive() && !vrTextPrepared)
            PrepareVrText();

        Infropannel.SetActive(false);
        hinweispannel.SetActive(true);
    }

    private void PrepareVrText()
    {
        vrTextPrepared = true;
        RectTransform label = textTarget.rectTransform;
        label.anchoredPosition3D = new Vector3(0f, 0f, -9f);
        label.sizeDelta = new Vector2(456f, 264f);
        textTarget.color = Color.white;
        textTarget.fontSize = 48f;
        textTarget.enableAutoSizing = true;
        textTarget.fontSizeMin = 34f;
        textTarget.fontSizeMax = 48f;

        var backing = new GameObject("Hinweis-Kontrastfläche", typeof(RectTransform), typeof(Image));
        backing.layer = textTarget.gameObject.layer;
        var rect = (RectTransform)backing.transform;
        rect.SetParent(label.parent, false);
        rect.anchoredPosition3D = new Vector3(0f, 0f, -8f);
        rect.sizeDelta = new Vector2(492f, 304f);
        var image = backing.GetComponent<Image>();
        image.color = new Color(0.025f, 0.04f, 0.08f, 0.97f);
        image.raycastTarget = false;
        label.SetAsLastSibling();
    }

    public void Reset()
    {
        textTarget.text = null;

        Infropannel.SetActive(false);
        hinweispannel.SetActive(false);
    }
}
