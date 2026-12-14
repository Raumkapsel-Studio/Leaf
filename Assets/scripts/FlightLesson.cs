using UnityEngine;
using VRInput = Raumkapsel.VR.Input;

public sealed class FlightLesson : MonoBehaviour
{
    [SerializeField] private GameObject knowledgeSphere;
    [SerializeField] private HinweisManager hints;
    [SerializeField] private AlmaFollow alma;

    private enum Action { Forward, Turn, Rise, Descend, Reverse, Boost, Light, Cockpit, Menu }

    private static readonly (Vector3 position, Action action, string hint)[] Route =
    {
        (new Vector3(0, 0, 22), Action.Forward, "Vorwärtsschub\nDrück den linken Stick nach vorne und flieg zur rosa Kugel."),
        (new Vector3(9, 0, 48), Action.Turn, "Kurs ändern\nLenke mit dem rechten Stick nach links oder rechts zur nächsten Kugel."),
        (new Vector3(22, 8, 102), Action.Rise, "Steigen\nSchieb den rechten Stick nach vorne, um die höher liegende Kugel zu erreichen."),
        (new Vector3(27, -2, 130), Action.Descend, "Sinken\nZieh den rechten Stick nach hinten und flieg zur tiefer liegenden Kugel."),
        (new Vector3(23, -2, 112), Action.Reverse, "Rückwärtsflug\nDie nächste Kugel liegt hinter dir. Zieh den linken Stick nach hinten."),
        (new Vector3(32, -2, 165), Action.Boost, "Power Boost\nGib Vorwärtsschub und halte kurz den linken Trigger. Hältst du ihn zu lange, überhitzt der Antrieb."),
        (new Vector3(43, 0, 193), Action.Light, "Scheinwerfer\nDrück X, um das Licht zu schalten, und flieg zur rosa Kugel."),
        (new Vector3(62, 3, 248), Action.Cockpit, "Cockpitansicht\nDrück den rechten Stick hinein, um die Ansicht zu wechseln."),
        (new Vector3(65, 0, 277), Action.Menu, "ALMAs Menü\nÖffne mit dem rechten Trigger das Menü. Mit A und B blätterst du.")
    };

    private PlayerMovement ship;
    private CameraFollow cameraRig;
    private Vector3 returnPosition;
    private Quaternion returnRotation;
    private GameObject course;
    private MeshRenderer[] spheres;
    private bool actionPassed;
    private bool menuOpened;
    private const float CollectionRadius = 4.5f;

    public bool IsActive => course != null;
    public int Collected { get; private set; }
    public int Total => Route.Length;

    public void Begin()
    {
        if (IsActive)
            return;

        ship = GetComponent<PlayerMovement>();
        cameraRig = FindAnyObjectByType<CameraFollow>();
        returnPosition = ship.transform.position;
        returnRotation = ship.transform.rotation;
        course = new GameObject("00 Ökosystem");
        course.transform.position = new Vector3(0f, 340f, 0f);
        Collected = 0;
        spheres = new MeshRenderer[Total];
        for (int i = 0; i < Total; i++)
        {
            var sphere = Instantiate(knowledgeSphere, course.transform.position + Route[i].position, Quaternion.identity, course.transform);
            sphere.name = $"Flugpunkt {i + 1:00}";
            sphere.transform.localScale *= 2f;
            spheres[i] = sphere.GetComponent<MeshRenderer>();
            SetActiveColor(i, false);
        }
        MoveShip(course.transform.position, Quaternion.identity);
        ShowNextStep();
    }

    public void End()
    {
        if (!IsActive)
            return;
        course.SetActive(false);
        Destroy(course);
        course = null;
        hints.Reset();
        alma.ShowKnowledge(false);
        MoveShip(returnPosition, returnRotation);
    }

    public void OnMenuOpened()
    {
        if (IsActive && Collected < Total && Route[Collected].action == Action.Menu)
            menuOpened = true;
    }

    private void Update()
    {
        if (!IsActive || Collected == Total)
            return;

        float distance = (ship.transform.position - spheres[Collected].transform.position).sqrMagnitude;
        bool atSphere = distance <= CollectionRadius * CollectionRadius;
        float throttle = InputControls.VrThrottle();
        Vector2 steer = InputControls.FlightStick();
        actionPassed |= Route[Collected].action switch
        {
            Action.Forward => throttle > 0.1f,
            Action.Turn => Mathf.Abs(steer.x) > 0.15f,
            Action.Rise => steer.y > 0.15f,
            Action.Descend => steer.y < -0.15f,
            Action.Reverse => throttle < -0.1f,
            Action.Boost => throttle > 0.1f && InputControls.VrBoostHeld(),
            Action.Light => VRInput.GetLeftPrimaryButtonPressed(),
            Action.Cockpit => VRInput.GetRightStickClickPressed(),
            Action.Menu => menuOpened,
            _ => false
        };
        if (!atSphere || !actionPassed)
            return;

        var sphere = spheres[Collected];
        sphere.GetComponentInChildren<ShowHinweis>().PlayDiscoveryWave();
        SetActiveColor(Collected++, false);
        ShowNextStep();
    }

    private void ShowNextStep()
    {
        actionPassed = false;
        menuOpened = false;
        if (Collected < Total)
            SetActiveColor(Collected, true);
        hints.AssignTexts(Collected == Total
            ? $"00 Ökosystem abgeschlossen!\n{Total} von {Total} Kugeln gesammelt. Unter Level, 03 Ökosystem geht es zurück."
            : $"{Collected}/{Total} gesammelt · {Route[Collected].hint}");
        alma.ShowKnowledge(true);
    }

    private void SetActiveColor(int index, bool active)
    {
        var sphere = spheres[index];
        sphere.GetComponent<BreathingEmission>().enabled = active;
        if (active)
        {
            sphere.SetPropertyBlock(null);
            return;
        }
        sphere.material.EnableKeyword("_EMISSION");
        var tint = new MaterialPropertyBlock();
        tint.SetColor("_Color", new Color(0.30f, 0.30f, 0.30f));
        tint.SetColor("_EmissionColor", new Color(0.18f, 0.18f, 0.18f));
        sphere.SetPropertyBlock(tint);
    }

    private void MoveShip(Vector3 position, Quaternion rotation)
    {
        ship.Relocate(position, rotation);
        if (cameraRig != null)
            cameraRig.SnapToShip();
    }
}
