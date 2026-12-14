using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR;
using VRInput = Raumkapsel.VR.Input;

[DefaultExecutionOrder(60)]
public sealed class LevelRoom : MonoBehaviour
{
    [SerializeField] private Transform leftController;
    [SerializeField] private Transform rightController;
    [SerializeField] private GameObject leftModel;
    [SerializeField] private GameObject rightModel;
    [SerializeField] private AlmaFollow alma;
    [SerializeField] private Material moleculeMaterial;

    private static readonly Vector3 Origin = new(0f, 600f, 0f);
    private static readonly Vector3 Dock = new(0f, 2.45f, 3.05f);
    private static readonly string[] Names = {
        "00  Flugstunde", "01  Subatomar", "02  Atomar", "03  Molekular",
        "04  Mikroskopisch – Zellulär", "05  Blattgewebe", "06  Makroskopisch"
    };
    private static readonly Color Mint = new(0.35f, 0.94f, 0.74f);
    private static readonly Color Pink = new(1f, 0.36f, 0.62f);
    private static readonly Color Steel = new(0.12f, 0.20f, 0.22f);
    private readonly BoxCollider[] cards = new BoxCollider[Names.Length];
    private readonly Image[] panels = new Image[Names.Length];

    private Transform room;
    private Transform[] models;
    private GameObject[] originalControllerVisuals;
    private LineRenderer[] rays;
    private PlayerMovement ship;
    private CameraFollow cameraRig;
    private ShipHeadlamp headlamp;
    private bool restoreHeadlamp;
    private Color oldBackground;
    private CameraClearFlags oldClearFlags;
    private Camera viewer;
    private Vector3 savedPosition;
    private Quaternion savedRotation;
    private Action<int> onLevelSelected;
    private int selected = 3;
    private Text status;

    public bool IsOpen => room != null && room.gameObject.activeSelf;

    public void Show(Action<int> selectLevel)
    {
        if (IsOpen)
            return;
        ship = GetComponent<PlayerMovement>();
        cameraRig = FindAnyObjectByType<CameraFollow>();
        headlamp = GetComponentInChildren<ShipHeadlamp>();
        viewer = Camera.main;
        onLevelSelected = selectLevel;

        if (room == null)
            BuildRoom();
        room.gameObject.SetActive(true);
        foreach (var visual in originalControllerVisuals)
            visual.SetActive(false);
        foreach (var model in models)
            model.gameObject.SetActive(true);

        savedPosition = ship.transform.position;
        savedRotation = ship.transform.rotation;
        restoreHeadlamp = headlamp != null && headlamp.IsOn;
        if (restoreHeadlamp)
            headlamp.Toggle();
        ship.Relocate(Origin + Dock, Quaternion.Euler(0f, 180f, 0f));
        ship.enabled = false;
        cameraRig.enabled = false;
        cameraRig.transform.SetPositionAndRotation(Origin + new Vector3(0f, 1.55f, -7.5f), Quaternion.identity);
        oldBackground = viewer.backgroundColor;
        oldClearFlags = viewer.clearFlags;
        viewer.backgroundColor = new Color(0.025f, 0.04f, 0.05f);
        viewer.clearFlags = CameraClearFlags.SolidColor;
        alma.SetRoomPosition(Origin + new Vector3(-1.9f, 4.25f, 3.4f));
        SetSelection(3);
        Physics.SyncTransforms();
    }

    private void Hide()
    {
        room.gameObject.SetActive(false);
        foreach (var model in models)
            model.gameObject.SetActive(false);
        foreach (var visual in originalControllerVisuals)
            visual.SetActive(true);
        viewer.backgroundColor = oldBackground;
        viewer.clearFlags = oldClearFlags;
        ship.Relocate(savedPosition, savedRotation);
        ship.enabled = true;
        cameraRig.enabled = true;
        cameraRig.SnapToShip();
        if (restoreHeadlamp)
            headlamp.Toggle();
        alma.SetRoomPosition(null);
    }

    private void Update()
    {
        if (!IsOpen)
            return;

        ship.transform.position = Origin + Dock + Vector3.up * (0.10f * Mathf.Sin(Time.time * 1.4f));
        int left = Point(0, XRNode.LeftHand);
        int right = Point(1, XRNode.RightHand);
        if (left >= 0 && VRInput.GetLeftTriggerPressed())
            Choose(left);
        else if (right >= 0 && VRInput.GetRightTriggerPressed())
            Choose(right);
        else if (right >= 0 || left >= 0)
            SetSelection(right >= 0 ? right : left);
        else if (InputControls.ToolCycleForward() || InputControls.ToolCycleBackward())
            SetSelection((selected + (InputControls.ToolCycleForward() ? 1 : Names.Length - 1)) % Names.Length);
        else if (Keyboard.current?.enterKey.wasPressedThisFrame == true)
            Choose(selected);
    }

    private int Point(int index, XRNode hand)
    {
        bool tracked = VRInput.TryGetHandPosition(hand, out _);
        models[index].gameObject.SetActive(tracked);
        var rayLine = rays[index];
        rayLine.enabled = tracked;
        if (!tracked)
            return -1;

        Transform pointer = rayLine.transform;
        var ray = new Ray(pointer.position, pointer.forward);
        float distance = 22f;
        int target = -1;
        for (int i = 0; i < cards.Length; i++)
        {
            if (!cards[i].Raycast(ray, out var hit, distance))
                continue;
            target = i;
            distance = hit.distance;
        }
        rayLine.SetPosition(1, Vector3.forward * distance);
        rayLine.startColor = rayLine.endColor = target >= 0 ? Mint : new Color(0.40f, 0.83f, 1f, 0.42f);
        return target;
    }

    private void Choose(int index)
    {
        SetSelection(index);
        if (!Available(index))
            return;
        Hide();
        onLevelSelected(index);
    }

    private void SetSelection(int index)
    {
        selected = index;
        for (int i = 0; i < panels.Length; i++)
            panels[i].color = i == index ? new Color(0.13f, 0.38f, 0.31f) : new Color(0.06f, 0.12f, 0.14f);
        status.text = Available(index) ? "Zielen und Trigger drücken" : "";
    }

    internal static bool Available(int index) => index == 0 || index == 3;

    private void BuildRoom()
    {
        room = new GameObject("LEAF Hangar").transform;
        room.position = Origin;
        Material dark = Surface(new Color(0.05f, 0.095f, 0.10f), 0.2f);
        Material metal = Surface(Steel, 0.22f);
        Material glow = Surface(Mint, 0.85f);
        Material pink = Surface(Pink, 0.66f);
        Shape("Boden", PrimitiveType.Cube, new Vector3(0, -0.3f, 1), new Vector3(23, 0.6f, 22), dark);
        Shape("Decke", PrimitiveType.Cube, new Vector3(0, 7.3f, 1), new Vector3(23, 0.45f, 22), dark);
        Shape("Rückwand", PrimitiveType.Cube, new Vector3(0, 3.5f, 11), new Vector3(23, 7.5f, 0.5f), dark);
        Shape("Rückseite", PrimitiveType.Cube, new Vector3(0, 3.5f, -10), new Vector3(23, 7.5f, 0.5f), dark);
        for (int side = -1; side <= 1; side += 2)
        {
            Shape("Seitenwand", PrimitiveType.Cube, new Vector3(side * 11.4f, 3.5f, 1), new Vector3(0.5f, 7.5f, 22), dark);
            Shape("Bodenführung", PrimitiveType.Cube, new Vector3(side * 3.4f, 0.012f, 0), new Vector3(0.05f, 0.025f, 19), glow);
            for (int j = 0; j < 5; j++)
            {
                Shape("Wandrippe", PrimitiveType.Cube, new Vector3(side * 10.95f, 3.6f, -8 + j * 4.5f),
                    new Vector3(0.38f, 7.2f, 0.16f), metal);
                Shape("Deckenstreifen", PrimitiveType.Cube, new Vector3(side * 6f, 7f, -8 + j * 4.5f),
                    new Vector3(5f, 0.06f, 0.08f), glow);
            }
        }
        Shape("Dock", PrimitiveType.Cylinder, new Vector3(0, 0.38f, 3.05f), new Vector3(5.8f, 0.36f, 5.8f), metal);
        Shape("Dock-Lichtkante", PrimitiveType.Cylinder, new Vector3(0, 0.72f, 3.05f), new Vector3(5.35f, 0.035f, 5.35f), glow);
        Shape("Dock-Mitte", PrimitiveType.Cylinder, new Vector3(0, 0.76f, 3.05f), new Vector3(4.85f, 0.04f, 4.85f), dark);
        for (int i = 0; i < 12; i++)
        {
            float angle = i * Mathf.PI / 6f;
            Vector3 position = new Vector3(Mathf.Cos(angle) * 2.45f, 0.81f, 3.05f + Mathf.Sin(angle) * 2.45f);
            Shape("Dock-Markierung", PrimitiveType.Sphere, position, Vector3.one * 0.095f, glow);
        }
        var lamp = new GameObject("Hangarlicht", typeof(Light)).GetComponent<Light>();
        lamp.transform.SetParent(room, false);
        lamp.transform.localPosition = new Vector3(2f, 5.6f, -1.5f);
        lamp.type = LightType.Point;
        lamp.color = new Color(0.65f, 0.86f, 1f);
        lamp.range = 21f;
        lamp.intensity = 1.65f;

        var title = Board("Titel", new Vector3(1.05f, 6.45f, 8.6f), 6.5f, 0.82f);
        Label(title, "A.L.M.A.   /   MISSION LEAF", 43, 0);
        var console = Board("Auswahlkonsole", new Vector3(0, 0.52f, -0.5f), 2.8f, 0.76f);
        Label(console, "A.L.M.A.", 32, 13);
        status = Label(console, "", 19, -20);
        Vector3[] positions = {
            new(-4.45f, 1.05f, -0.75f), new(-7.3f, 4.25f, 7.9f), new(-4.25f, 5.35f, 9.2f),
            new(-5.15f, 1.70f, 4.55f), new(4.25f, 5.35f, 9.2f),
            new(6.7f, 3.65f, 5.5f), new(4.70f, 1.05f, -0.4f)
        };
        for (int i = 0; i < positions.Length; i++)
            BuildExhibit(i, positions[i], metal, glow, pink);

        originalControllerVisuals = leftController.Cast<Transform>().Concat(rightController.Cast<Transform>())
            .Where(child => child.gameObject.activeSelf).Select(child => child.gameObject).ToArray();
        models = new[] { MakeController(leftController, leftModel, true), MakeController(rightController, rightModel, false) };
        rays = new LineRenderer[2];
        for (int i = 0; i < rays.Length; i++)
        {
            var pointer = new GameObject("Controller-Spitze", typeof(LineRenderer)).transform;
            pointer.SetParent(models[i], false);
            float side = i == 0 ? 1f : -1f;
            // Start the ray just beyond the Touch Plus index trigger.
            pointer.SetLocalPositionAndRotation(new Vector3(side * 0.00945f, -0.033f, 0.034f),
                Quaternion.Euler(40f, side * 6.452f, side * 6.9554f));
            rays[i] = pointer.GetComponent<LineRenderer>();
            rays[i].sharedMaterial = Graphic.defaultGraphicMaterial;
            rays[i].useWorldSpace = false;
            rays[i].positionCount = 2;
            rays[i].SetPosition(0, Vector3.zero);
            rays[i].startWidth = 0.009f;
            rays[i].endWidth = 0.015f;
        }
    }


    private void BuildExhibit(int index, Vector3 position, Material metal, Material glow, Material pink)
    {
        var board = Board(Names[index], position, 2.55f, 0.64f);
        panels[index] = board.GetComponent<Image>();
        Label(board, Names[index], 29, 11);
        Label(board, Available(index) ? "STARTEN" : "IN VORBEREITUNG", 14, -19);
        cards[index] = board.gameObject.AddComponent<BoxCollider>();
        cards[index].size = new Vector3(255, 64, 18);
        Vector3 sample = position + new Vector3(0, 0.90f, 0.30f);
        Shape(Names[index] + " Sockel", PrimitiveType.Cylinder, sample - Vector3.up * 0.30f,
            new Vector3(1.7f, 0.10f, 1.15f), metal);
        Material material = index switch
        {
            0 => pink,
            1 or 6 => Surface(new Color(0.95f, 0.51f, 0.26f), 0.52f),
            2 => Surface(new Color(0.96f, 0.78f, 0.32f), 0.55f),
            3 when moleculeMaterial != null => moleculeMaterial,
            4 => Surface(new Color(0.62f, 0.44f, 1f), 0.65f),
            _ => glow
        };
        if (index is 3 or 4 or 5 or 6)
            AddGlassOutline(sample);
        if (index == 3)
        {
            Vector3 stalk = sample + Vector3.up * 0.26f;
            Shape("Blattstiel", PrimitiveType.Cylinder, stalk + Vector3.up * 0.23f,
                new Vector3(0.055f, 0.46f, 0.055f), glow);
            for (int i = 0; i < 4; i++)
            {
                var leaf = Shape("Blatt", PrimitiveType.Sphere,
                    stalk + new Vector3(i % 2 == 0 ? -0.22f : 0.22f, 0.15f + i * 0.20f, 0),
                    new Vector3(0.58f, 0.21f, 0.16f), material);
                leaf.localRotation = Quaternion.Euler(0, 0, i % 2 == 0 ? -30f : 30f);
            }
            return;
        }
        if (index == 2)
        {
            Shape("Atomkern", PrimitiveType.Sphere, sample + Vector3.up * 0.36f, Vector3.one * 0.34f, material);
            for (int orbit = 0; orbit < 3; orbit++)
                AddOrbit(sample + Vector3.up * 0.36f, orbit * 60f, material.color);
            return;
        }
        int nodes = index == 0 ? 3 : 5 + index % 3;
        for (int i = 0; i < nodes; i++)
        {
            float angle = i * 2f * Mathf.PI / nodes;
            Vector3 p = sample + new Vector3(Mathf.Cos(angle) * 0.51f, 0.33f + Mathf.Sin(angle) * (index == 3 ? 0.59f : 0.32f), Mathf.Sin(angle * 2f) * 0.20f);
            Shape("Molekülknoten", PrimitiveType.Sphere, p, Vector3.one * (index == 3 ? 0.32f : 0.22f), material);
            if (index is 4 or 5 or 6)
            {
                Vector3 center = sample + Vector3.up * 0.36f;
                var bond = Shape("Strang", PrimitiveType.Cylinder, (center + p) * 0.5f,
                    new Vector3(0.048f, Vector3.Distance(center, p) * 0.5f, 0.048f), glow);
                bond.localRotation = Quaternion.FromToRotation(Vector3.up, p - center);
            }
        }
    }

    private void AddOrbit(Vector3 center, float rotation, Color color)
    {
        var line = new GameObject("Elektronenbahn", typeof(LineRenderer)).GetComponent<LineRenderer>();
        line.transform.SetParent(room, false);
        line.transform.localPosition = center;
        line.transform.localRotation = Quaternion.Euler(0, 0, rotation);
        line.loop = true;
        line.useWorldSpace = false;
        line.sharedMaterial = Graphic.defaultGraphicMaterial;
        line.startColor = line.endColor = color;
        line.widthMultiplier = 0.025f;
        line.positionCount = 40;
        for (int i = 0; i < line.positionCount; i++)
        {
            float angle = 2f * Mathf.PI * i / line.positionCount;
            line.SetPosition(i, new Vector3(0.64f * Mathf.Cos(angle), 0.20f * Mathf.Sin(angle), 0.12f * Mathf.Sin(angle)));
        }
    }

    private void AddGlassOutline(Vector3 sample)
    {
        var obj = new GameObject("Glasglocke", typeof(LineRenderer));
        obj.transform.SetParent(room, false);
        obj.transform.localPosition = sample;
        var line = obj.GetComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.sharedMaterial = Graphic.defaultGraphicMaterial;
        line.startColor = line.endColor = new Color(0.49f, 0.75f, 0.91f, 0.62f);
        line.widthMultiplier = 0.024f;
        line.positionCount = 21;
        line.SetPosition(0, new Vector3(-0.74f, -0.18f, 0));
        for (int i = 0; i < 19; i++)
        {
            float angle = Mathf.PI * (1f - i / 18f);
            line.SetPosition(i + 1, new Vector3(0.74f * Mathf.Cos(angle), 0.57f + 0.69f * Mathf.Sin(angle), 0));
        }
        line.SetPosition(20, new Vector3(0.74f, -0.18f, 0));
    }

    private RectTransform Board(string name, Vector3 position, float width, float height)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Canvas));
        var rect = (RectTransform)obj.transform;
        rect.SetParent(room, false);
        rect.localPosition = position;
        rect.localScale = Vector3.one * 0.01f;
        rect.sizeDelta = new Vector2(width * 100f, height * 100f);
        rect.rotation = Quaternion.LookRotation(position - new Vector3(0, 1.55f, -7.5f));
        var canvas = obj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        var image = obj.AddComponent<Image>();
        image.color = new Color(0.06f, 0.12f, 0.14f);
        image.raycastTarget = false;
        return rect;
    }

    private static Text Label(RectTransform board, string value, int size, float y)
    {
        var obj = new GameObject("Beschriftung", typeof(RectTransform), typeof(Text));
        var rect = (RectTransform)obj.transform;
        rect.SetParent(board, false);
        rect.sizeDelta = new Vector2(board.sizeDelta.x, size * 1.55f);
        rect.anchoredPosition3D = new Vector3(0f, y, -0.3f);
        var text = obj.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.text = value;
        text.raycastTarget = false;
        return text;
    }

    private Transform Shape(string name, PrimitiveType shape, Vector3 position, Vector3 scale, Material material)
    {
        var obj = GameObject.CreatePrimitive(shape);
        obj.name = name;
        obj.transform.SetParent(room, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = scale;
        obj.GetComponent<MeshRenderer>().sharedMaterial = material;
        if (Application.isPlaying)
            Destroy(obj.GetComponent<Collider>());
        return obj.transform;
    }

    private static Material Surface(Color color, float emission)
    {
        var material = new Material(Shader.Find("Standard")) { color = color };
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", color * emission);
        return material;
    }

    private static Transform MakeController(Transform mount, GameObject prefab, bool leftHand)
    {
        var root = new GameObject("Touch Plus").transform;
        root.SetParent(mount, false);
        Transform model = Instantiate(prefab, root, false).transform;
        // The Touch Plus FBX and WebXR grip-reference meshes use different origins and axes.
        model.SetLocalPositionAndRotation(
            new Vector3(leftHand ? -0.002842f : 0.002840f, 0.000299f, 0.02311f),
            Quaternion.Euler(46.603f, leftHand ? -0.240f : 0f, 0f));
        model.localScale = Vector3.one;
        return root;
    }
}
