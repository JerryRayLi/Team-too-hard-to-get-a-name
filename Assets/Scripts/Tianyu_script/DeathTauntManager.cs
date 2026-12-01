using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class DeathTauntManager : MonoBehaviour
{
    // Temporary layout preview. Set to false after meme positions are approved.
    private const bool PreviewMemesAlways = false;

    private readonly struct TauntSchedule
    {
        public readonly int First;
        public readonly int Second;
        public readonly int Strong;
        public readonly int RepeatInterval;

        public TauntSchedule(int first, int second, int strong, int repeatInterval)
        {
            First = first;
            Second = second;
            Strong = strong;
            RepeatInterval = repeatInterval;
        }
    }

    private static readonly string[] MildTaunts =
    {
        "Oh no. Looks like you still haven't learned.",
        "That looked intentional. Was it?",
        "Have you considered surviving?",
        "Excellent. Now try the part where you stay alive.",
        "The respawn point missed you.",
        "You almost learned something that time.",
        "The good news: respawning still works.",
        "The laws of physics remain undefeated.",
        "That jump had confidence, ambition, and no chance.",
        "Don't worry. The trap believed in you for a moment."
    };

    private static readonly string[] MediumTaunts =
    {
        "You aren't still waiting for a hint, are you?",
        "The level remembers. Apparently, you don't.",
        "Bold strategy. Same result.",
        "The trap didn't move. You just forgot it existed.",
        "Another flawless return to the beginning.",
        "You found the trap again. Impressive consistency.",
        "The level is starting to recognize you.",
        "Same plan again? Surely it will work this time.",
        "The trap sends its regards.",
        "Maybe the next death will reveal the answer."
    };

    private static readonly string[] StrongTaunts =
    {
        "Grow up, kid. Remember those traps!",
        "Your confidence is doing most of the work here.",
        "At least your death count is making progress.",
        "That obstacle has defeated you emotionally now.",
        "The level appreciates your generous donation of lives.",
        "Your keyboard has requested a new player.",
        "Somewhere, a checkpoint is losing hope.",
        "You have mastered the art of arriving nowhere.",
        "The level designer would like to thank you personally.",
        "Was that a strategy or a cry for help?"
    };

    private static readonly HashSet<string> PlayableScenes = new()
    {
        "Level01", "Level02", "Level03", "Level04", "Level_TIanyu1",
        "level_j1", "level_j2", "level_j3", "Level_Haoyu", "Level_Haoyu_2",
        "Level_Running_Door_1", "Level_Running_Door_2", "Level_Running_Door_3",
        "level_j1.5", "Level_Yulin_hidden1", "Level_Yulin_hidden2",
        "Level_Yulin_v1.1"
    };

    private static readonly HashSet<string> InitiationScenes = new()
    {
        "Level01", "Level02", "Level03", "Level04"
    };

    private static readonly Dictionary<string, TauntSchedule> Schedules = new()
    {
        { "Level01", new TauntSchedule(3, 5, 8, 4) },
        { "Level02", new TauntSchedule(3, 5, 8, 4) },
        { "Level03", new TauntSchedule(3, 6, 10, 4) },
        { "Level04", new TauntSchedule(4, 7, 11, 4) },
        { "Level_Running_Door_1", new TauntSchedule(4, 7, 11, 4) },
        { "Level_Running_Door_2", new TauntSchedule(5, 9, 14, 5) },
        { "Level_Running_Door_3", new TauntSchedule(5, 9, 14, 5) },
        { "level_j1", new TauntSchedule(4, 8, 12, 5) },
        { "level_j1.5", new TauntSchedule(5, 9, 14, 5) },
        { "level_j2", new TauntSchedule(6, 11, 16, 5) },
        { "level_j3", new TauntSchedule(6, 11, 16, 5) },
        { "Level_Haoyu", new TauntSchedule(5, 9, 14, 5) },
        { "Level_Haoyu_2", new TauntSchedule(5, 9, 14, 5) },
        { "Level_Yulin_hidden1", new TauntSchedule(5, 10, 15, 5) },
        { "Level_Yulin_hidden2", new TauntSchedule(5, 10, 15, 5) },
        { "Level_Yulin_v1.1", new TauntSchedule(5, 10, 15, 5) },
        { "Level_TIanyu1", new TauntSchedule(8, 14, 20, 6) }
    };

    // The first response in every room explains a mechanic the player can act
    // on. The second keeps that information, but begins the game's clinical,
    // mocking narrator voice. Strong and repeat responses then use the broader
    // taunt pool so the same room does not repeat one sentence forever.
    private static readonly Dictionary<string, string> FirstHints = new()
    {
        { "Level01", "The spikes never move. Check their positions before you jump." },
        { "Level02", "The background decides which colored platforms can hold you." },
        { "Level03", "Watch the moving blue platform complete one full cycle before jumping." },
        { "Level04", "Solve the color first, read the movement, then commit to the jump." },

        { "Level_Running_Door_1", "The cyan wall can stop the exit. Shift to RED to make it solid." },
        { "Level_Running_Door_2", "The floor strip is a capture pad. Shift to RED to arm it." },
        { "Level_Running_Door_3", "The capture pad is above. Use permanent ledges before switching to RED." },

        { "level_j1", "Death leaves a body behind. That body can become your next foothold." },
        { "level_j1.5", "Move close enough to mark a corpse, then press E to release it." },
        { "level_j2", "A corpse can hold a switch, but the switch still obeys its color." },
        { "level_j3", "Each receiver needs the right weight in the right color." },

        { "Level_Haoyu", "Some blocks change your movement. Test their effect before the next jump." },
        { "Level_Haoyu_2", "Slow falling gives you time to read the trap below. Use that time." },

        { "Level_Yulin_hidden1", "Empty space may still contain a platform. Test the route, not only your eyes." },
        { "Level_Yulin_hidden2", "Color reveals part of the path. The gaps may be hiding the rest." },
        { "Level_Yulin_v1.1", "Purple reverses horizontal controls. A different purple platform changes them back." },

        { "Level_TIanyu1", "Watch what each trigger moves before you cross its space." }
    };

    private static readonly Dictionary<string, string> SecondResponses = new()
    {
        { "Level01", "Excellent confidence. Unfortunate timing. Watch first, then jump." },
        { "Level02", "Same jump, same color. The subject expects improvement." },
        { "Level03", "The blue platform kept its schedule. You missed the meeting." },
        { "Level04", "The platform moved. Your plan can too." },

        { "Level_Running_Door_1", "The wall showed up for work. You did not." },
        { "Level_Running_Door_2", "Chasing the door away from the capture pad is not herding." },
        { "Level_Running_Door_3", "The door took the lift. You took notes, right?" },

        { "level_j1", "You left yourself a perfectly good platform and still missed it." },
        { "level_j1.5", "The corpse followed the release instructions. You did not." },
        { "level_j2", "The corpse understands color theory. This is getting awkward." },
        { "level_j3", "The corpse reached its assignment. You missed yours." },

        { "Level_Haoyu", "The room slowed you down. Your plan arrived even later." },
        { "Level_Haoyu_2", "More airtime, same landing. Impressive consistency." },

        { "Level_Yulin_hidden1", "The platform was hidden. Your pattern was not." },
        { "Level_Yulin_hidden2", "Visible or invisible, you missed both with equal confidence." },
        { "Level_Yulin_v1.1", "Your controls reversed. Your plan stayed exactly the same." },

        { "Level_TIanyu1", "The spikes announced the trap. You volunteered anyway." }
    };

    private static readonly Dictionary<string, string> InitiationStrongResponses = new()
    {
        { "Level01", "The spikes remember their positions. Do you?" },
        { "Level02", "The platforms changed. You apparently filed no update." },
        { "Level03", "The moving platform completed another cycle without you." },
        { "Level04", "Graduation delayed: color and timing remain prerequisite courses." }
    };

    private static DeathTauntManager instance;

    public static bool TryGetActiveTaunt(
        string sceneName,
        out string message,
        out int revision)
    {
        message = null;
        revision = -1;
        if (instance == null || instance.trackedScene != sceneName ||
            !PlayableScenes.Contains(sceneName))
        {
            return false;
        }

        int deaths = PlaySessionStats.GetCurrentLevelDeaths();
        TauntSchedule schedule = GetSchedule(sceneName);
        if (deaths < schedule.First)
        {
            return false;
        }

        message = GetTaunt(sceneName, deaths, schedule);
        // Initiation hints only change at their configured thresholds. Returning
        // the raw death count here would restart the same typewriter line after
        // every death between thresholds.
        revision = InitiationScenes.Contains(sceneName)
            ? deaths >= schedule.Strong
                ? schedule.Strong
                : deaths >= schedule.Second ? schedule.Second : schedule.First
            : instance.lastTauntDeathCount >= 0
                ? instance.lastTauntDeathCount
                : schedule.First;
        return !string.IsNullOrWhiteSpace(message);
    }

    public static bool SupportsTaunts(string sceneName) =>
        PlayableScenes.Contains(sceneName);

    private readonly HashSet<int> triggeredThresholds = new();
    private string trackedScene;
    private AudioSource audioSource;
    private AudioClip laughClip;
    private Texture2D confusedMeme;
    private Texture2D judgingMeme;
    private SpriteRenderer confusedMemeRenderer;
    private SpriteRenderer judgingMemeRenderer;
    private string currentFormalTaunt;
    private int lastTauntDeathCount = -1;
    private int lastLaughDeathCount = -1;
    private readonly HashSet<int> usedMildTaunts = new();
    private readonly HashSet<int> usedMediumTaunts = new();
    private readonly HashSet<int> usedStrongTaunts = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureInstance()
    {
        if (instance != null)
        {
            return;
        }

        GameObject managerObject = new GameObject(nameof(DeathTauntManager));
        instance = managerObject.AddComponent<DeathTauntManager>();
        DontDestroyOnLoad(managerObject);
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.volume = 0.22f;
        laughClip = Resources.Load<AudioClip>("TauntLaugh");
        if (laughClip == null)
        {
            laughClip = CreateFallbackLaughClip();
        }
        confusedMeme = Resources.Load<Texture2D>("TauntMemeConfused");
        judgingMeme = Resources.Load<Texture2D>("TauntMemeJudging");
    }

    private void Update()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        if (sceneName != trackedScene)
        {
            trackedScene = sceneName;
            triggeredThresholds.Clear();
            usedMildTaunts.Clear();
            usedMediumTaunts.Clear();
            usedStrongTaunts.Clear();
            currentFormalTaunt = null;
            lastTauntDeathCount = -1;
            lastLaughDeathCount = -1;
            DestroyBackgroundMemes();
        }

        if (!PlayableScenes.Contains(sceneName))
        {
            return;
        }

        SpikeChallengeDialogue.EnsureForScene(sceneName);

        int deaths = PlaySessionStats.GetCurrentLevelDeaths();
        TauntSchedule schedule = GetSchedule(sceneName);
        UpdateBackgroundMemes(deaths, schedule);
        TriggerThresholdIfReached(deaths, schedule.First, schedule.Strong);
        TriggerThresholdIfReached(deaths, schedule.Second, schedule.Strong);
        TriggerThresholdIfReached(deaths, schedule.Strong, schedule.Strong);

        if (!InitiationScenes.Contains(sceneName) && ShouldSelectNewTaunt(deaths, schedule))
        {
            currentFormalTaunt = SelectFormalTaunt(sceneName, deaths, schedule);
            lastTauntDeathCount = deaths;
        }

        if (deaths > schedule.Strong &&
            (deaths - schedule.Strong) % schedule.RepeatInterval == 0)
        {
            TryPlayLaugh(deaths);
        }
    }

    private void TriggerThresholdIfReached(int deaths, int threshold, int laughThreshold)
    {
        if (deaths < threshold || !triggeredThresholds.Add(threshold))
        {
            return;
        }

        if (InitiationScenes.Contains(trackedScene))
        {
            PlaySessionStats.MarkHintTriggered(threshold);
        }
        else
        {
            FirebaseAnalyticsUploader.RecordTauntTriggered(
                trackedScene,
                deaths,
                threshold,
                triggeredThresholds.Count
            );
        }
        if (threshold == laughThreshold)
        {
            TryPlayLaugh(deaths);
        }
    }

    private void TryPlayLaugh(int deaths)
    {
        if (deaths == lastLaughDeathCount ||
            laughClip == null ||
            audioSource.isPlaying)
        {
            return;
        }

        lastLaughDeathCount = deaths;
        audioSource.PlayOneShot(laughClip);
    }

    private void OnGUI()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        if (!PlayableScenes.Contains(sceneName))
        {
            return;
        }

        int deaths = PlaySessionStats.GetCurrentLevelDeaths();
        TauntSchedule schedule = GetSchedule(sceneName);
        if (deaths < schedule.First)
        {
            return;
        }

        GUIStyle tauntStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 34,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true
        };
        tauntStyle.normal.textColor = new Color(1f, 1f, 1f, 0.88f);

        // The scoped narration trial owns the spoken text in its five rooms.
        // Existing mechanism arrows, memes, thresholds and other levels remain.
        if (!JerryTrialNarrator.OwnsTauntText(sceneName) &&
            !DoorSubtitleNarrator.OwnsTauntText(sceneName) &&
            !SpikeChallengeDialogue.OwnsTauntText(sceneName))
        {
            string message = GetTaunt(sceneName, deaths, schedule);
            GUI.Box(new Rect(Screen.width * 0.25f, Screen.height * 0.77f,
                Screen.width * 0.5f, 72f), GUIContent.none);
            GUI.Label(new Rect(Screen.width * 0.25f, Screen.height * 0.77f,
                Screen.width * 0.5f, 72f), message, tauntStyle);
        }

        if (sceneName == "Level03" && deaths >= schedule.Strong)
        {
            DrawLevel03PlatformArrow(tauntStyle);
        }
    }

    private void UpdateBackgroundMemes(int deaths, TauntSchedule schedule)
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            return;
        }

        if (confusedMemeRenderer == null && confusedMeme != null)
        {
            confusedMemeRenderer = CreateBackgroundMeme(
                "Confused Taunt Meme",
                confusedMeme
            );
        }
        if (judgingMemeRenderer == null && judgingMeme != null)
        {
            judgingMemeRenderer = CreateBackgroundMeme(
                "Judging Taunt Meme",
                judgingMeme
            );
        }

        if (confusedMemeRenderer != null)
        {
            PositionMemeInViewport(confusedMemeRenderer, camera, 0.14f, 0.68f);
            confusedMemeRenderer.enabled =
                PreviewMemesAlways || deaths >= schedule.Second;
        }
        if (judgingMemeRenderer != null)
        {
            PositionMemeInViewport(judgingMemeRenderer, camera, 0.86f, 0.80f);
            judgingMemeRenderer.enabled =
                PreviewMemesAlways || deaths >= schedule.Strong;
        }
    }

    private static SpriteRenderer CreateBackgroundMeme(
        string objectName,
        Texture2D texture)
    {
        GameObject memeObject = new GameObject(objectName);
        memeObject.transform.rotation = Quaternion.identity;

        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            100f
        );

        SpriteRenderer renderer = memeObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = new Color(1f, 1f, 1f, 0.18f);
        // Keep memes above the opaque art backdrops introduced by the themed
        // rooms, while leaving every platform, trap and player in front.
        renderer.sortingOrder = -50;
        renderer.enabled = false;
        return renderer;
    }

    private static void PositionMemeInViewport(
        SpriteRenderer renderer,
        Camera camera,
        float viewportX,
        float viewportY)
    {
        const float distanceBehindCamera = 20f;
        const float viewportHeight = 0.30f;
        const float viewportMargin = 0.025f;

        Vector3 bottom = camera.ViewportToWorldPoint(
            new Vector3(
                viewportX,
                viewportY - viewportHeight * 0.5f,
                distanceBehindCamera
            )
        );
        Vector3 top = camera.ViewportToWorldPoint(
            new Vector3(
                viewportX,
                viewportY + viewportHeight * 0.5f,
                distanceBehindCamera
            )
        );

        float desiredWorldHeight = Vector3.Distance(bottom, top);
        Vector3 viewportLeft = camera.ViewportToWorldPoint(
            new Vector3(0f, viewportY, distanceBehindCamera)
        );
        Vector3 viewportRight = camera.ViewportToWorldPoint(
            new Vector3(1f, viewportY, distanceBehindCamera)
        );
        float viewportWorldWidth = Vector3.Distance(viewportLeft, viewportRight);
        float heightScale = desiredWorldHeight /
            Mathf.Max(renderer.sprite.bounds.size.y, 0.01f);
        float widthScale = viewportWorldWidth * 0.22f /
            Mathf.Max(renderer.sprite.bounds.size.x, 0.01f);
        float scale = Mathf.Min(heightScale, widthScale);
        float renderedWorldWidth = renderer.sprite.bounds.size.x * scale;
        float renderedWorldHeight = renderer.sprite.bounds.size.y * scale;
        float halfImageViewportWidth = renderedWorldWidth /
            Mathf.Max(viewportWorldWidth, 0.01f) * 0.5f;
        float viewportWorldHeight = desiredWorldHeight / viewportHeight;
        float halfImageViewportHeight = renderedWorldHeight /
            Mathf.Max(viewportWorldHeight, 0.01f) * 0.5f;
        viewportX = Mathf.Clamp(
            viewportX,
            halfImageViewportWidth + viewportMargin,
            1f - halfImageViewportWidth - viewportMargin
        );
        viewportY = Mathf.Clamp(
            viewportY,
            halfImageViewportHeight + viewportMargin,
            1f - halfImageViewportHeight - viewportMargin
        );
        Vector3 center = camera.ViewportToWorldPoint(
            new Vector3(viewportX, viewportY, distanceBehindCamera)
        );

        renderer.transform.position = center;
        renderer.transform.rotation = camera.transform.rotation;
        renderer.transform.localScale = new Vector3(scale, scale, 1f);
    }

    private void DestroyBackgroundMemes()
    {
        DestroyBackgroundMeme(ref confusedMemeRenderer);
        DestroyBackgroundMeme(ref judgingMemeRenderer);
    }

    private static void DestroyBackgroundMeme(ref SpriteRenderer renderer)
    {
        if (renderer == null)
        {
            return;
        }

        if (renderer.sprite != null)
        {
            Destroy(renderer.sprite);
        }
        Destroy(renderer.gameObject);
        renderer = null;
    }

    private static string GetTaunt(
        string sceneName,
        int deaths,
        TauntSchedule schedule)
    {
        if (deaths < schedule.Second &&
            FirstHints.TryGetValue(sceneName, out string firstHint))
        {
            return firstHint;
        }

        if (deaths < schedule.Strong &&
            SecondResponses.TryGetValue(sceneName, out string secondResponse))
        {
            return secondResponse;
        }

        if (InitiationStrongResponses.TryGetValue(
            sceneName,
            out string initiationStrongResponse))
        {
            return initiationStrongResponse;
        }

        return instance != null && !string.IsNullOrEmpty(instance.currentFormalTaunt)
            ? instance.currentFormalTaunt
            : MildTaunts[0];
    }

    private bool ShouldSelectNewTaunt(int deaths, TauntSchedule schedule)
    {
        if (deaths < schedule.First || deaths == lastTauntDeathCount)
        {
            return false;
        }

        return string.IsNullOrEmpty(currentFormalTaunt) ||
            deaths == schedule.Second ||
            deaths == schedule.Strong ||
            (deaths > schedule.Strong &&
             (deaths - schedule.Strong) % schedule.RepeatInterval == 0);
    }

    private string SelectFormalTaunt(
        string sceneName,
        int deaths,
        TauntSchedule schedule)
    {
        if (deaths >= schedule.Strong)
        {
            return SelectUnused(StrongTaunts, usedStrongTaunts);
        }
        if (deaths >= schedule.Second)
        {
            return SecondResponses.TryGetValue(sceneName, out string response)
                ? response
                : SelectUnused(MediumTaunts, usedMediumTaunts);
        }
        return FirstHints.TryGetValue(sceneName, out string hint)
            ? hint
            : SelectUnused(MildTaunts, usedMildTaunts);
    }

    private static TauntSchedule GetSchedule(string sceneName)
    {
        return Schedules.TryGetValue(sceneName, out TauntSchedule schedule)
            ? schedule
            : new TauntSchedule(5, 9, 14, 5);
    }

    private static string SelectUnused(string[] pool, HashSet<int> usedIndices)
    {
        if (usedIndices.Count >= pool.Length)
        {
            usedIndices.Clear();
        }

        int index;
        do
        {
            index = Random.Range(0, pool.Length);
        }
        while (usedIndices.Contains(index));

        usedIndices.Add(index);
        return pool[index];
    }

    private static void DrawLevel03PlatformArrow(GUIStyle baseStyle)
    {
        GameObject platform = GameObject.Find("BluePlatform1");
        Camera camera = Camera.main;
        if (platform == null || camera == null)
        {
            return;
        }

        Vector3 screenPoint = camera.WorldToScreenPoint(platform.transform.position);
        if (screenPoint.z <= 0f)
        {
            return;
        }

        GUIStyle arrowStyle = new GUIStyle(baseStyle) { fontSize = 64 };
        float guiY = Screen.height - screenPoint.y;
        GUI.Label(new Rect(screenPoint.x - 55f, guiY - 115f, 110f, 90f), "▼", arrowStyle);
    }

    private static AudioClip CreateFallbackLaughClip()
    {
        const int sampleRate = 22050;
        const float duration = 0.72f;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float time = i / (float)sampleRate;
            float pulse = Mathf.Max(0f, Mathf.Sin(time * Mathf.PI * 7f));
            float envelope = Mathf.Clamp01(1f - time / duration);
            float wobble = 185f + 55f * Mathf.Sin(time * 30f);
            samples[i] = Mathf.Sin(2f * Mathf.PI * wobble * time) * pulse * envelope * 0.28f;
        }

        AudioClip clip = AudioClip.Create("ProceduralTauntLaugh", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
