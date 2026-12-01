using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameHUD : MonoBehaviour
{
    private const string BabyTutorialScene = "BabyTutorial";
    private static Sprite instructionButtonSprite;
    private GameObject hints;

    private void OnEnable()
    {
        if (hints == null)
        {
            string level = gameObject.scene.name;
            string extra = GetExtraControls(level);
            hints = CreateControls(transform, extra, showMenu: true);
        }

        hints.SetActive(true);
    }

    private void OnDisable()
    {
        if (hints != null)
        {
            hints.SetActive(false);
        }
    }

    internal const string ColorControls = "Switch color: <b>Shift / K / Right Click</b>";
    internal const string CorpseControls = "Release ALL corpses in range: <b>E</b>";

    // Use the same reference size for Canvas text and IMGUI headers/labels.
    internal static float UiScale => Mathf.Max(0.1f,
        Mathf.Min(Screen.width / 1280f, Screen.height / 720f));
    internal static int ScaleFont(int size) => Mathf.Max(14, Mathf.RoundToInt(size * UiScale));

    internal static string GetExtraControls(string level)
    {
        if (level == "Level01")
            return null;
        return level == "level_j1.5" || level == "level_j2" || level == "level_j3"
            ? CorpseControls + "\n" + ColorControls : ColorControls;
    }

    internal static GameObject CreateControls(Transform owner, string extra = null, bool showMenu = true)
    {
        Scene scene = owner != null ? owner.gameObject.scene : SceneManager.GetActiveScene();
        // A scene HUD and the standalone scene hook can both request controls.
        // Reuse the scene's panel regardless of which caller runs first.
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Canvas canvas in root.GetComponentsInChildren<Canvas>(true))
                if (canvas.name == "Gameplay Hints")
                    return canvas.gameObject;

        GameObject hints = new GameObject(
            "Gameplay Hints",
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster)
        );
        hints.transform.SetParent(owner, false);
        Canvas hintsCanvas = hints.GetComponent<Canvas>();
        hintsCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        hintsCanvas.sortingOrder = 200;
        EnsureEventSystem(scene);

        CanvasScaler scaler = hints.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        string controls = "Move: <b>A / D</b>    Jump: <b>Space / W</b>\nRestart: <b>R</b>";
        if (showMenu)
        {
            controls += "    Menu: <b>Esc</b>";
        }

        if (extra != null)
        {
            controls += "\n" + extra;
        }

        bool isBabyTutorial = scene.name == BabyTutorialScene;
        if (isBabyTutorial)
        {
            controls += "\nClick <b>i</b> anytime to hide / show this panel";
        }

        float height = 16f + 35f * controls.Split('\n').Length;
        GameObject details = AddHint(
            hints.transform,
            "Controls",
            new Vector2(0, 1),
            new Vector2(82, -54),
            new Vector2(550, height),
            28,
            TextAnchor.UpperLeft,
            controls
        );
        GameplayInstructionsToggle toggle = AddInstructionToggle(
            hints.transform,
            details,
            startsExpanded: false
        );

        if (isBabyTutorial)
        {
            BabyInstructionTutorial tutorial =
                hints.AddComponent<BabyInstructionTutorial>();
            tutorial.Configure(toggle);
        }

        return hints;
    }

    private static void EnsureEventSystem(Scene scene)
    {
        if (EventSystem.current != null ||
            Object.FindFirstObjectByType<EventSystem>() != null)
        {
            return;
        }

        GameObject eventSystemObject = new GameObject(
            "Gameplay UI EventSystem",
            typeof(EventSystem),
            typeof(InputSystemUIInputModule)
        );
        eventSystemObject
            .GetComponent<InputSystemUIInputModule>()
            .AssignDefaultActions();
        SceneManager.MoveGameObjectToScene(eventSystemObject, scene);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterStandaloneHints()
    {
        SceneManager.sceneLoaded -= AddStandaloneHints;
        SceneManager.sceneLoaded += AddStandaloneHints;
    }

    private static void AddStandaloneHints(Scene scene, LoadSceneMode mode)
    {
        GameObject hints;
        switch (scene.name)
        {
            case "Level_Yulin_v1.1":
                hints = CreateControls(null);
                break;
            case "Level_Running_Door_1":
            case "Level_Running_Door_2":
                hints = CreateControls(null, ColorControls, showMenu: false);
                break;
            case "level_j3":
                // The HUD prefab already creates this panel. The factory also
                // handles scenes where that prefab is missing.
                hints = CreateControls(null, GetExtraControls(scene.name));
                break;
            default:
                return;
        }
        if (hints.transform.parent == null)
            SceneManager.MoveGameObjectToScene(hints, scene);
    }

    private static GameObject AddHint(Transform parent, string name, Vector2 anchor, Vector2 position,
        Vector2 size, int fontSize, TextAnchor alignment, string message)
    {
        GameObject panel = new GameObject(name, typeof(Image));
        RectTransform panelRect = (RectTransform)panel.transform;
        panelRect.SetParent(parent, false);
        panelRect.anchorMin = anchor;
        panelRect.anchorMax = anchor;
        panelRect.pivot = anchor;
        panelRect.anchoredPosition = position;
        panelRect.sizeDelta = size;

        Image background = panel.GetComponent<Image>();
        background.color = new Color(0.05f, 0.09f, 0.11f, 0.58f);
        background.raycastTarget = false;

        GameObject label = new GameObject("Text", typeof(Text));
        RectTransform labelRect = (RectTransform)label.transform;
        labelRect.SetParent(panelRect, false);
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(12, 8);
        labelRect.offsetMax = new Vector2(-12, -8);

        Text text = label.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.text = message;
        return panel;
    }

    private static GameplayInstructionsToggle AddInstructionToggle(
        Transform parent,
        GameObject details,
        bool startsExpanded)
    {
        GameObject toggleObject = new GameObject(
            "Instructions Toggle",
            typeof(Image),
            typeof(UnityEngine.UI.Button),
            typeof(GameplayInstructionsToggle)
        );
        RectTransform toggleRect = (RectTransform)toggleObject.transform;
        toggleRect.SetParent(parent, false);
        toggleRect.anchorMin = new Vector2(0, 1);
        toggleRect.anchorMax = new Vector2(0, 1);
        toggleRect.pivot = new Vector2(0, 1);
        toggleRect.anchoredPosition = new Vector2(16, -54);
        toggleRect.sizeDelta = new Vector2(54, 54);

        Image background = toggleObject.GetComponent<Image>();
        background.sprite = GetInstructionButtonSprite();
        background.color = new Color(0.05f, 0.09f, 0.11f, 0.88f);

        UnityEngine.UI.Button button =
            toggleObject.GetComponent<UnityEngine.UI.Button>();
        button.targetGraphic = background;
        UnityEngine.UI.Navigation navigation = button.navigation;
        navigation.mode = UnityEngine.UI.Navigation.Mode.None;
        button.navigation = navigation;

        GameObject labelObject = new GameObject("Text", typeof(Text));
        RectTransform labelRect = (RectTransform)labelObject.transform;
        labelRect.SetParent(toggleRect, false);
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(0, 1);
        labelRect.offsetMax = new Vector2(0, -1);

        Text label = labelObject.GetComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 34;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.raycastTarget = false;
        label.text = "i";

        GameplayInstructionsToggle toggle =
            toggleObject.GetComponent<GameplayInstructionsToggle>();
        toggle.Configure(details, background, button, startsExpanded);
        return toggle;
    }

    private static Sprite GetInstructionButtonSprite()
    {
        if (instructionButtonSprite != null)
        {
            return instructionButtonSprite;
        }

        const int size = 64;
        Texture2D texture = new Texture2D(
            size,
            size,
            TextureFormat.RGBA32,
            mipChain: false
        );
        texture.name = "Runtime Instruction Button Circle";
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[size * size];
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        float radius = size * 0.48f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                float alpha = Mathf.Clamp01(radius - distance + 0.75f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        instructionButtonSprite = Sprite.Create(
            texture,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            100f
        );
        instructionButtonSprite.name = "Runtime Instruction Button Circle";
        return instructionButtonSprite;
    }

    private void Update()
    {
        if (Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            ReturnToMainMenu();
        }
    }

    private void OnGUI()
    {
        DrawHeader(ReturnToMainMenu);
    }

    internal static void DrawHeader(System.Action returnToMainMenu)
    {
        Matrix4x4 previousMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one * UiScale);
        float width = Screen.width / UiScale;
        try
        {
            GUIStyle titleStyle = new GUIStyle(GUI.skin.label);
            titleStyle.fontSize = 30;
            titleStyle.fontStyle = FontStyle.Bold;
            titleStyle.normal.textColor = Color.white;

            GUIStyle bodyStyle = new GUIStyle(GUI.skin.label);
            bodyStyle.fontSize = 28;
            bodyStyle.richText = true;
            bodyStyle.normal.textColor = Color.white;

            GUIStyle deathStyle = new GUIStyle(bodyStyle);
            deathStyle.alignment = TextAnchor.MiddleRight;

            GUIStyle buttonStyle = new GUIStyle(GUI.skin.button);
            buttonStyle.fontSize = 20;

            string levelName = SceneManager.GetActiveScene().name;

            GUI.Label(
                new Rect(16, 10, 600, 38),
                LevelBackgroundTitle.GetDisplayTitle(levelName),
                titleStyle
            );

            GUI.Label(
                new Rect(width - 240, 10, 224, 38),
                "Deaths: " + PlaySessionStats.TotalDeaths,
                deathStyle
            );

            if (GUI.Button(
                new Rect(width - 168, 54, 152, 36),
                "MAIN MENU",
                buttonStyle))
            {
                returnToMainMenu();
            }
        }
        finally
        {
            GUI.matrix = previousMatrix;
        }
    }

    private void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        PlayerRespawn.ResetDeathCount();
        SceneManager.LoadScene("MainMenu");
    }
}
