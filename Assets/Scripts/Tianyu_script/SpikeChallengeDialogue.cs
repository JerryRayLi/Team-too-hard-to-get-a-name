using UnityEngine;
using UnityEngine.SceneManagement;

// Shared, read-only presentation for death taunts. Death thresholds, message
// selection, laughter, memes and analytics remain in DeathTauntManager. This
// component never reads gameplay input or writes physics and level state.
[ExecuteAlways]
[DefaultExecutionOrder(1600)]
public sealed class SpikeChallengeDialogue : MonoBehaviour
{
    private const string SpikeSceneName = "Level_TIanyu1";
    private const string EditorPreview = "THE CHAMBER IS LISTENING.";
    private const string DialogueFontResource = "Fonts/Silkscreen-Regular";
    private const string PortraitResource = "SpikeMysteryObserver";

    [Header("Typewriter")]
    [Min(.005f)] public float secondsPerCharacter = .032f;
    [Min(0f)] public float punctuationPause = .12f;
    [Range(.5f, 1f)] public float textOpacity = .94f;

    private static SpikeChallengeDialogue instance;
    private static string queuedHint;
    private static string queuedHintScene;
    private static float queuedHintDuration;
    private static int queuedHintRevision;
    private static string retainedMessage = string.Empty;
    private static string retainedSceneName = string.Empty;
    private static int retainedRevision = int.MinValue;
    private static int retainedVisibleCharacters;
    private static bool retainedIsHint;
    private static float retainedHintExpiresAt;

    private SpikeChallengeArt challengeArt;
    private ColorLayerManager colorManager;
    private Texture2D portraitTexture;
    private string sceneName;
    private Rect normalizedDialogueRect;
    private string fullMessage = string.Empty;
    private int visibleCharacters;
    private int activeRevision = int.MinValue;
    private float nextCharacterTime;
    private bool showingHint;
    private float hintExpiresAt;
    private Font dialogueFont;
    private GUIStyle dialogueStyle;
    private int preparedFontSize = -1;

    private const string PreloadedGlyphs =
        "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789" +
        " .,!?'\"-:;()";

    public static bool OwnsTauntText(string activeSceneName)
    {
        return DeathTauntManager.SupportsTaunts(activeSceneName) &&
            instance != null && instance.isActiveAndEnabled &&
            instance.sceneName == activeSceneName;
    }

    public static void EnsureForScene(string activeSceneName)
    {
        if (!Application.isPlaying ||
            !DeathTauntManager.SupportsTaunts(activeSceneName) ||
            (instance != null && instance.isActiveAndEnabled &&
             instance.sceneName == activeSceneName))
        {
            return;
        }

        var owner = new GameObject("Death Taunt Dialogue Presenter");
        SceneManager.MoveGameObjectToScene(owner, SceneManager.GetActiveScene());
        owner.AddComponent<SpikeChallengeDialogue>();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRuntimeState()
    {
        instance = null;
        queuedHint = null;
        queuedHintScene = null;
        queuedHintDuration = 0f;
        queuedHintRevision = 0;
        ClearRetainedMessage();
    }

    // Context narrators use the same portrait, pixel font and dialogue frame as
    // death taunts. duration <= 0 keeps the hint visible until replaced.
    public static void ShowHint(string message, float duration = 0f)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        queuedHint = message.Trim();
        queuedHintScene = SceneManager.GetActiveScene().name;
        queuedHintDuration = Mathf.Max(0f, duration);
        queuedHintRevision++;
        if (instance != null && instance.sceneName == queuedHintScene)
        {
            instance.BeginHint(queuedHint, queuedHintDuration, queuedHintRevision);
            queuedHint = null;
            queuedHintScene = null;
        }
    }

    private void OnEnable()
    {
        if (Application.isPlaying && instance != null && instance != this &&
            instance.isActiveAndEnabled)
        {
            enabled = false;
            return;
        }

        instance = this;
        sceneName = SceneManager.GetActiveScene().name;
        if (Application.isPlaying && !DeathTauntManager.SupportsTaunts(sceneName))
        {
            enabled = false;
            return;
        }

        dialogueFont = Resources.Load<Font>(DialogueFontResource);
        portraitTexture = Resources.Load<Texture2D>(PortraitResource);
        challengeArt = GetComponent<SpikeChallengeArt>();
        if (challengeArt == null && sceneName == SpikeSceneName)
        {
            challengeArt = FindFirstObjectByType<SpikeChallengeArt>();
        }
        colorManager = FindFirstObjectByType<ColorLayerManager>();
        normalizedDialogueRect = SelectDialogueRect();

        // A death reloads this scene and recreates this component. Restore the
        // current line, but never carry a line into a different level.
        if (Application.isPlaying && retainedSceneName == sceneName &&
            !string.IsNullOrEmpty(retainedMessage))
        {
            fullMessage = retainedMessage;
            visibleCharacters = Mathf.Clamp(
                retainedVisibleCharacters, 0, retainedMessage.Length);
            activeRevision = retainedRevision;
            nextCharacterTime = Time.unscaledTime + secondsPerCharacter;
            showingHint = retainedIsHint &&
                (retainedHintExpiresAt <= 0f ||
                 Time.unscaledTime < retainedHintExpiresAt);
            hintExpiresAt = retainedHintExpiresAt;
        }
        else if (Application.isPlaying && retainedSceneName != sceneName)
        {
            ClearRetainedMessage();
        }
    }

    private void OnDisable()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    private void Update()
    {
        if (!Application.isPlaying || instance != this ||
            SceneManager.GetActiveScene().name != sceneName)
        {
            return;
        }

        if (colorManager == null)
        {
            colorManager = FindFirstObjectByType<ColorLayerManager>();
        }

        if (showingHint)
        {
            if (hintExpiresAt <= 0f || Time.unscaledTime < hintExpiresAt)
            {
                AdvanceTypewriter();
                return;
            }
            showingHint = false;
            activeRevision = int.MinValue;
            ClearRetainedMessage();
        }

        if (!string.IsNullOrEmpty(queuedHint) && queuedHintScene == sceneName)
        {
            BeginHint(queuedHint, queuedHintDuration, queuedHintRevision);
            queuedHint = null;
            queuedHintScene = null;
            AdvanceTypewriter();
            return;
        }

        if (DeathTauntManager.TryGetActiveTaunt(
            sceneName, out string taunt, out int revision))
        {
            if (revision != activeRevision || fullMessage != FormatMessage(taunt))
            {
                string formatted = FormatMessage(taunt);
                if (!retainedIsHint && retainedSceneName == sceneName &&
                    revision == retainedRevision &&
                    retainedMessage == formatted)
                {
                    RestoreRetainedMessage();
                }
                else
                {
                    BeginTyping(taunt, revision, false, 0f);
                }
            }
        }
        else if (!string.IsNullOrEmpty(fullMessage))
        {
            ClearMessage();
        }

        AdvanceTypewriter();
    }

    private void BeginHint(string message, float duration, int revision)
    {
        showingHint = true;
        activeRevision = int.MaxValue - revision;
        hintExpiresAt = duration > 0f ? Time.unscaledTime + duration : 0f;
        BeginTyping(message, activeRevision, true, hintExpiresAt);
    }

    private void BeginTyping(
        string message,
        int revision,
        bool isHint,
        float expiresAt)
    {
        fullMessage = FormatMessage(message);
        visibleCharacters = 0;
        activeRevision = revision;
        nextCharacterTime = Time.unscaledTime;
        retainedMessage = fullMessage;
        retainedSceneName = sceneName;
        retainedRevision = revision;
        retainedVisibleCharacters = 0;
        retainedIsHint = isHint;
        retainedHintExpiresAt = expiresAt;
    }

    private static string FormatMessage(string message)
    {
        string trimmed = string.IsNullOrWhiteSpace(message)
            ? string.Empty
            : message.Trim();
        // The dialogue frame already provides enough visual structure, so the
        // Undertale-style leading asterisk is intentionally omitted. Strip one
        // as well when a future caller includes it in its source message.
        return trimmed.StartsWith("*")
            ? trimmed.Substring(1).TrimStart()
            : trimmed;
    }

    private void RestoreRetainedMessage()
    {
        fullMessage = retainedMessage;
        visibleCharacters = Mathf.Clamp(
            retainedVisibleCharacters, 0, retainedMessage.Length);
        activeRevision = retainedRevision;
        nextCharacterTime = Time.unscaledTime + secondsPerCharacter;
    }

    private void ClearMessage()
    {
        fullMessage = string.Empty;
        visibleCharacters = 0;
        activeRevision = int.MinValue;
        ClearRetainedMessage();
    }

    private static void ClearRetainedMessage()
    {
        retainedMessage = string.Empty;
        retainedSceneName = string.Empty;
        retainedRevision = int.MinValue;
        retainedVisibleCharacters = 0;
        retainedIsHint = false;
        retainedHintExpiresAt = 0f;
    }

    private void AdvanceTypewriter()
    {
        if (visibleCharacters >= fullMessage.Length)
        {
            return;
        }

        float now = Time.unscaledTime;
        if (now >= nextCharacterTime)
        {
            char revealed = fullMessage[visibleCharacters++];
            retainedVisibleCharacters = visibleCharacters;
            // Never catch up several missed characters after a slow frame.
            // Restarting from the current time keeps the reveal visually even
            // instead of pausing and then releasing a burst of letters.
            nextCharacterTime = now + secondsPerCharacter;
            if (revealed == '.' || revealed == '!' || revealed == '?' ||
                revealed == ',' || revealed == ';' || revealed == ':')
            {
                nextCharacterTime += punctuationPause;
            }
        }
    }

    private void OnGUI()
    {
        if (instance != this || SceneManager.GetActiveScene().name != sceneName)
        {
            return;
        }

        string text = Application.isPlaying ? fullMessage : EditorPreview;
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        bool usesSceneFrame = sceneName == SpikeSceneName && challengeArt != null;
        Rect outer = usesSceneFrame
            ? challengeArt.GetDialogueScreenRect()
            : ScreenRect(normalizedDialogueRect);

        int previousDepth = GUI.depth;
        GUI.depth = -80;
        if (!usesSceneFrame)
        {
            DrawUniversalFrame(outer);
        }

        if (dialogueStyle == null)
        {
            dialogueStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleLeft,
                font = dialogueFont,
                fontStyle = FontStyle.Normal,
                wordWrap = true,
                richText = true
            };
        }
        else if (dialogueStyle.font != dialogueFont)
        {
            dialogueStyle.font = dialogueFont;
        }
        dialogueStyle.fontSize = Mathf.Clamp(
            Mathf.RoundToInt(Screen.height * .031f), 20, 38);
        PrepareFont(dialogueStyle.fontSize);
        dialogueStyle.normal.textColor = new Color(1f, 1f, 1f, textOpacity);

        float horizontalPadding = Mathf.Max(18f, outer.width * .055f);
        float verticalPadding = Mathf.Max(10f, outer.height * .10f);
        float portraitReserve = outer.height * .84f;
        Rect textRect = new Rect(
            outer.x + horizontalPadding + portraitReserve,
            outer.y + verticalPadding,
            Mathf.Max(80f,
                outer.width - horizontalPadding * 2f - portraitReserve),
            outer.height - verticalPadding * 2f);

        // The transparent remainder still participates in layout. The final
        // wrapping and line spacing are therefore fixed before the first letter
        // appears, rather than shifting as each word is revealed.
        int revealCount = Application.isPlaying
            ? Mathf.Clamp(visibleCharacters, 0, text.Length)
            : text.Length;
        string visible = text.Substring(0, revealCount);
        string hidden = text.Substring(revealCount);
        string laidOutText = visible + "<color=#FFFFFF00>" + hidden + "</color>";
        GUI.Label(textRect, laidOutText, dialogueStyle);
        GUI.depth = previousDepth;
    }

    private void DrawUniversalFrame(Rect outer)
    {
        bool blue = colorManager == null || colorManager.IsBlueBackground;
        Color frame = blue ? Hex("#071016") : Hex("#160607");
        Color glass = blue ? Hex("#102B39") : Hex("#351012");
        Color light = blue ? Hex("#4E8DA3") : Hex("#B8453F");

        DrawSolid(outer, frame);
        Rect inner = Inset(outer, Mathf.Max(4f, outer.height * .035f));
        DrawSolid(inner, glass);
        Rect darkness = Inset(inner, Mathf.Max(4f, outer.height * .035f));
        DrawSolid(darkness, new Color(.01f, .015f, .02f, .94f));

        float portraitSize = outer.height * .76f;
        Rect portrait = new Rect(
            outer.x + outer.height * .10f,
            outer.y + (outer.height - portraitSize) * .5f,
            portraitSize, portraitSize);
        if (portraitTexture != null)
        {
            Color previous = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(portrait, portraitTexture,
                ScaleMode.ScaleToFit, true);
            GUI.color = previous;
        }

        float lampSize = Mathf.Max(3f, outer.height * .035f);
        float startX = outer.x + outer.width * .46f;
        for (int i = 0; i < 5; i++)
        {
            DrawSolid(new Rect(
                startX + i * lampSize * 2.25f,
                outer.y + lampSize * 1.25f,
                lampSize, lampSize), light);
        }
    }

    private Rect SelectDialogueRect()
    {
        // These two tall, multi-stage rooms use nearly every automatic
        // candidate for playable space. Their lower-right corners remain clear
        // throughout the level and also avoid the control help at lower left.
        if (sceneName == "Level_Running_Door_3" || sceneName == "level_j3")
        {
            return new Rect(.61f, .76f, .34f, .17f);
        }

        // The selected position is fixed for the life of the scene. Static
        // colliders and permanent HUD regions are scored once so the frame stays
        // away from the main route without following the player around.
        Rect[] candidates =
        {
            new Rect(.44f, .12f, .34f, .17f),
            new Rect(.61f, .39f, .34f, .17f),
            new Rect(.33f, .74f, .34f, .17f),
            new Rect(.05f, .68f, .34f, .17f)
        };

        Camera camera = Camera.main;
        if (camera == null)
        {
            return candidates[0];
        }

        float bestScore = float.MaxValue;
        Rect best = candidates[0];
        foreach (Rect candidate in candidates)
        {
            float score = OverlapArea(candidate,
                new Rect(0f, 0f, .43f, .25f)) * 8f;
            score += OverlapArea(candidate,
                new Rect(.82f, 0f, .18f, .27f)) * 8f;
            if (sceneName.StartsWith("Level_Running_Door_") && candidate.y > .6f)
            {
                score += .35f;
            }

            foreach (Collider2D collider in FindObjectsByType<Collider2D>(
                FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!collider.enabled || collider.gameObject.scene.name != sceneName)
                {
                    continue;
                }
                score += OverlapArea(candidate,
                    ProjectBounds(camera, collider.bounds)) * 3f;
            }

            if (score < bestScore)
            {
                bestScore = score;
                best = candidate;
            }
        }
        return best;
    }

    private static Rect ProjectBounds(Camera camera, Bounds bounds)
    {
        Vector3 min = camera.WorldToScreenPoint(bounds.min);
        Vector3 max = camera.WorldToScreenPoint(bounds.max);
        if (min.z < 0f && max.z < 0f)
        {
            return new Rect(-2f, -2f, 0f, 0f);
        }
        float xMin = Mathf.Min(min.x, max.x) / Mathf.Max(1f, Screen.width);
        float xMax = Mathf.Max(min.x, max.x) / Mathf.Max(1f, Screen.width);
        float yMin = 1f - Mathf.Max(min.y, max.y) / Mathf.Max(1f, Screen.height);
        float yMax = 1f - Mathf.Min(min.y, max.y) / Mathf.Max(1f, Screen.height);
        return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
    }

    private static float OverlapArea(Rect a, Rect b)
    {
        float width = Mathf.Max(0f,
            Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin));
        float height = Mathf.Max(0f,
            Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin));
        return width * height;
    }

    private static Rect ScreenRect(Rect normalized)
    {
        return new Rect(
            normalized.x * Screen.width,
            normalized.y * Screen.height,
            normalized.width * Screen.width,
            normalized.height * Screen.height);
    }

    private static Rect Inset(Rect rect, float amount)
    {
        return new Rect(rect.x + amount, rect.y + amount,
            Mathf.Max(0f, rect.width - amount * 2f),
            Mathf.Max(0f, rect.height - amount * 2f));
    }

    private static void DrawSolid(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill);
        GUI.color = previous;
    }

    private static Color Hex(string value)
    {
        ColorUtility.TryParseHtmlString(value, out Color result);
        return result;
    }

    private void PrepareFont(int fontSize)
    {
        if (dialogueFont == null || preparedFontSize == fontSize)
        {
            return;
        }

        dialogueFont.RequestCharactersInTexture(
            PreloadedGlyphs, fontSize, FontStyle.Normal);
        preparedFontSize = fontSize;
    }
}
