using System.Collections.Generic;
using UnityEngine;

// Decorative art for the SPIKES challenge. It observes the existing colour mode
// but never changes gameplay objects, colliders, camera settings or trap state.
[ExecuteAlways]
[DefaultExecutionOrder(1500)]
public sealed class SpikeChallengeArt : MonoBehaviour
{
    private const string ObserverPortraitResource = "SpikeMysteryObserver";

    [Header("Challenge Palette")]
    public Color blueBackground = Hex("#244C63");
    public Color redBackground = Hex("#683B3E");
    public Color blueStructure = Hex("#162D3A");
    public Color redStructure = Hex("#45191B");
    public Color blueLight = Hex("#4E8DA3");
    public Color redLight = Hex("#B8453F");

    [Header("Atmosphere")]
    [Range(0, 16)] public int fogBandCount = 10;
    [Range(0f, .16f)] public float fogOpacity = .055f;
    [Range(0f, 1f)] public float alarmPulse = .42f;

    [Header("Dialogue Window")]
    [Tooltip("Normalized camera viewport position. (0,0) is bottom-left and (1,1) is top-right.")]
    public Vector2 dialogueViewportCenter = new Vector2(.63f, .80f);
    [Tooltip("Normalized camera viewport size. Kept clear of the top-left instructions and the SPIKES title.")]
    public Vector2 dialogueViewportSize = new Vector2(.34f, .17f);

    private sealed class TintedPart
    {
        public SpriteRenderer renderer;
        public Color blue;
        public Color red;
    }

    private sealed class FogBand
    {
        public Transform transform;
        public float startX;
        public float speed;
        public float span;
    }

    private sealed class AlarmLamp
    {
        public SpriteRenderer renderer;
        public Color blue;
        public Color red;
        public float phase;
    }

    private readonly List<TintedPart> tintedParts = new List<TintedPart>();
    private readonly List<FogBand> fogBands = new List<FogBand>();
    private readonly List<AlarmLamp> alarmLamps = new List<AlarmLamp>();

    private Camera sceneCamera;
    private ColorLayerManager colorManager;
    private GameObject generated;
    private Sprite observerPortrait;
    private bool built;
    private bool lastBlue;
    private Vector3 lastCameraPosition;
    private float lastCameraSize;
    private float lastCameraAspect;

    private static Sprite square;
    private static Sprite circle;

    private static Color Hex(string value)
    {
        ColorUtility.TryParseHtmlString(value, out Color result);
        return result;
    }

    private static Sprite Square => square != null ? square : square = MakeSprite("SpikeArt Square", 4, false);
    private static Sprite Circle => circle != null ? circle : circle = MakeSprite("SpikeArt Fog", 64, true);

    public bool HasDialoguePortrait => observerPortrait != null;

    private static Sprite MakeSprite(string spriteName, int pixels, bool round)
    {
        var texture = new Texture2D(pixels, pixels, TextureFormat.RGBA32, false)
        {
            name = spriteName + " Texture",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };
        var colors = new Color32[pixels * pixels];
        for (int y = 0; y < pixels; y++)
        {
            for (int x = 0; x < pixels; x++)
            {
                float alpha = 1f;
                if (round)
                {
                    float u = ((x + .5f) / pixels) * 2f - 1f;
                    float v = ((y + .5f) / pixels) * 2f - 1f;
                    float radius = Mathf.Sqrt(u * u + v * v);
                    alpha = Mathf.Clamp01((1f - radius) * 7f);
                }
                colors[y * pixels + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
        }
        texture.SetPixels32(colors);
        texture.Apply(false, true);
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, pixels, pixels), new Vector2(.5f, .5f), pixels);
        sprite.name = spriteName;
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }

    private void OnEnable()
    {
        built = false;
    }

    private void OnDisable()
    {
        ClearGenerated();
    }

    private void OnDestroy()
    {
        ClearGenerated();
    }

    private void LateUpdate()
    {
        FindSceneReferences();
        if (sceneCamera == null)
        {
            return;
        }

        float aspect = Mathf.Max(1.25f, sceneCamera.aspect);
        bool viewChanged = !built ||
            Vector3.SqrMagnitude(sceneCamera.transform.position - lastCameraPosition) > .0001f ||
            Mathf.Abs(sceneCamera.orthographicSize - lastCameraSize) > .001f ||
            Mathf.Abs(aspect - lastCameraAspect) > .001f;
        if (viewChanged)
        {
            Build();
        }
        if (!built)
        {
            return;
        }

        bool blue = colorManager == null || colorManager.IsBlueBackground;
        if (blue != lastBlue)
        {
            ApplyMode(blue);
        }
        AnimateAtmosphere(blue);
    }

    private void FindSceneReferences()
    {
        if (sceneCamera == null || sceneCamera.gameObject.scene != gameObject.scene)
        {
            foreach (Camera candidate in FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (candidate.gameObject.scene == gameObject.scene && candidate.CompareTag("MainCamera"))
                {
                    sceneCamera = candidate;
                    break;
                }
            }
        }
        if (colorManager == null || colorManager.gameObject.scene != gameObject.scene)
        {
            foreach (ColorLayerManager candidate in FindObjectsByType<ColorLayerManager>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (candidate.gameObject.scene == gameObject.scene)
                {
                    colorManager = candidate;
                    break;
                }
            }
        }
    }

    [ContextMenu("Rebuild SPIKES Challenge Art")]
    public void Build()
    {
        ClearGenerated();
        FindSceneReferences();
        if (sceneCamera == null || !sceneCamera.orthographic)
        {
            return;
        }

        generated = new GameObject("SPIKES_Challenge_Art_Generated");
        generated.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
        generated.transform.SetParent(transform, false);

        Vector2 center = sceneCamera.transform.position;
        float halfH = sceneCamera.orthographicSize;
        float halfW = halfH * Mathf.Max(1.25f, sceneCamera.aspect);
        float left = center.x - halfW;
        float right = center.x + halfW;
        float top = center.y + halfH;
        float bottom = center.y - halfH;

        ModePart("Execution chamber wall", center,
            new Vector2(halfW * 2f + 6f, halfH * 2f + 6f),
            blueBackground, redBackground, -320);

        // Heavy edge shadows make the room feel closed without covering gameplay.
        Color edgeBlue = new Color(.015f, .025f, .035f, .88f);
        Color edgeRed = new Color(.035f, .008f, .009f, .88f);
        ModePart("Ceiling shadow", new Vector2(center.x, top - 1.05f),
            new Vector2(halfW * 2f + 3f, 2.1f), edgeBlue, edgeRed, -310);
        ModePart("Floor shadow", new Vector2(center.x, bottom + .85f),
            new Vector2(halfW * 2f + 3f, 1.7f), edgeBlue, edgeRed, -310);
        ModePart("Left confinement shadow", new Vector2(left + .5f, center.y),
            new Vector2(1f, halfH * 2f), edgeBlue, edgeRed, -309);
        ModePart("Right confinement shadow", new Vector2(right - .5f, center.y),
            new Vector2(1f, halfH * 2f), edgeBlue, edgeRed, -309);

        // Repeating steel ribs and crossbeams read as a large automated chamber.
        for (int i = 0; i < 8; i++)
        {
            float x = Mathf.Lerp(left + 2.3f, right - 2.3f, i / 7f);
            ModePart("Chamber rib", new Vector2(x, center.y),
                new Vector2(.34f, halfH * 2f - 3f),
                Fade(blueStructure, .78f), Fade(redStructure, .78f), -300);
            ModePart("Rib highlight", new Vector2(x + .16f, center.y),
                new Vector2(.035f, halfH * 2f - 3f),
                Fade(blueLight, .28f), Fade(redLight, .28f), -299);
        }
        ModePart("Upper machine rail", new Vector2(center.x, top - 3.2f),
            new Vector2(halfW * 2f - 2f, .42f),
            blueStructure, redStructure, -295);
        ModePart("Lower machine rail", new Vector2(center.x, bottom + 3.1f),
            new Vector2(halfW * 2f - 2f, .35f),
            blueStructure, redStructure, -295);

        Vector2 dialogueSize = new Vector2(
            halfW * 2f * Mathf.Clamp(dialogueViewportSize.x, .12f, .42f),
            halfH * 2f * Mathf.Clamp(dialogueViewportSize.y, .08f, .25f));
        Vector2 dialogueCenter = center + new Vector2(
            (Mathf.Clamp01(dialogueViewportCenter.x) - .5f) * halfW * 2f,
            (Mathf.Clamp01(dialogueViewportCenter.y) - .5f) * halfH * 2f);
        BuildObservationWindow(dialogueCenter, dialogueSize);
        BuildPipeNetwork(center, left, right, top, bottom);
        BuildWarningBand(center, halfW, bottom + 2.05f);
        BuildFog(center, left, right, bottom, halfH);

        lastCameraPosition = sceneCamera.transform.position;
        lastCameraSize = sceneCamera.orthographicSize;
        lastCameraAspect = Mathf.Max(1.25f, sceneCamera.aspect);
        built = true;
        ApplyMode(colorManager == null || colorManager.IsBlueBackground);
    }

    public Rect GetDialogueScreenRect()
    {
        Vector2 size = new Vector2(
            Mathf.Clamp(dialogueViewportSize.x, .12f, .42f),
            Mathf.Clamp(dialogueViewportSize.y, .08f, .25f));
        Vector2 center = new Vector2(
            Mathf.Clamp01(dialogueViewportCenter.x),
            Mathf.Clamp01(dialogueViewportCenter.y));

        return new Rect(
            (center.x - size.x * .5f) * Screen.width,
            (1f - center.y - size.y * .5f) * Screen.height,
            size.x * Screen.width,
            size.y * Screen.height);
    }

    private void BuildObservationWindow(Vector2 at, Vector2 size)
    {
        float width = Mathf.Max(size.x, 6f);
        float height = Mathf.Max(size.y, 3.4f);
        ModePart("Observation frame", at, new Vector2(width, height),
            Hex("#071016"), Hex("#160607"), -286);
        ModePart("Observation glass", at, new Vector2(width - .45f, height - .45f),
            Hex("#102B39"), Hex("#351012"), -285);
        ModePart("Observation darkness", at + Vector2.down * .12f,
            new Vector2(width - .78f, height - .82f),
            new Color(.01f, .02f, .025f, .84f), new Color(.025f, .005f, .006f, .84f), -284);

        // The observer occupies the left side of the existing dialogue window.
        // It is purely decorative and stays behind the IMGUI dialogue text.
        observerPortrait = Resources.Load<Sprite>(ObserverPortraitResource);
        if (observerPortrait != null)
        {
            float portraitSize = height * .72f;
            float portraitX = at.x - width * .5f + portraitSize * .5f + .34f;
            ImagePart("Mystery observer portrait",
                new Vector2(portraitX, at.y - .05f),
                new Vector2(portraitSize, portraitSize), observerPortrait, -282);
        }

        for (int i = 0; i < 5; i++)
        {
            float x = at.x - .8f + i * .4f;
            SpriteRenderer lamp = ModePart("Observer indicator", new Vector2(x, at.y + height * .5f - .34f),
                new Vector2(.13f, .13f), blueLight, redLight, -279, Circle);
            alarmLamps.Add(new AlarmLamp
            {
                renderer = lamp,
                blue = blueLight,
                red = redLight,
                phase = i * .73f
            });
        }
    }

    private void BuildPipeNetwork(Vector2 center, float left, float right, float top, float bottom)
    {
        Color pipeBlue = Hex("#203D49");
        Color pipeRed = Hex("#522224");
        ModePart("Ceiling pressure pipe", new Vector2(center.x, top - 1.9f),
            new Vector2(right - left - 4f, .26f), pipeBlue, pipeRed, -292);
        ModePart("Left pressure pipe", new Vector2(left + 2f, center.y + 1f),
            new Vector2(.28f, top - bottom - 7f), pipeBlue, pipeRed, -292);
        ModePart("Right pressure pipe", new Vector2(right - 2f, center.y - 1f),
            new Vector2(.28f, top - bottom - 7f), pipeBlue, pipeRed, -292);

        float[] cableX = { -.64f, -.31f, .04f, .49f, .71f };
        float[] cableLength = { 4.8f, 3.4f, 5.6f, 4.2f, 6.1f };
        for (int i = 0; i < cableX.Length; i++)
        {
            float x = Mathf.Lerp(left, right, (cableX[i] + 1f) * .5f);
            SpriteRenderer cable = ModePart("Hanging cable", new Vector2(x, top - 1.8f - cableLength[i] * .5f),
                new Vector2(.075f, cableLength[i]), Hex("#05090C"), Hex("#110405"), -288);
            cable.transform.rotation = Quaternion.Euler(0, 0, i % 2 == 0 ? 4f : -5f);
            SpriteRenderer lamp = ModePart("Cable warning lamp", new Vector2(x, top - 1.8f - cableLength[i]),
                new Vector2(.22f, .22f), blueLight, redLight, -275, Circle);
            alarmLamps.Add(new AlarmLamp
            {
                renderer = lamp,
                blue = blueLight,
                red = redLight,
                phase = i * 1.17f
            });
        }
    }

    private void BuildWarningBand(Vector2 center, float halfW, float y)
    {
        ModePart("Warning band backing", new Vector2(center.x, y),
            new Vector2(halfW * 2f - 4f, .5f),
            new Color(.025f, .04f, .045f, .9f), new Color(.06f, .015f, .015f, .9f), -278);
        int count = Mathf.CeilToInt((halfW * 2f - 5f) / 1.2f);
        for (int i = 0; i < count; i++)
        {
            float x = center.x - (count - 1) * .6f + i * 1.2f;
            SpriteRenderer mark = ModePart("Warning slash", new Vector2(x, y),
                new Vector2(.2f, .42f), Fade(blueLight, .30f), Fade(redLight, .38f), -277);
            mark.transform.rotation = Quaternion.Euler(0, 0, -34f);
        }
    }

    private void BuildFog(Vector2 center, float left, float right, float bottom, float halfH)
    {
        int count = Mathf.Clamp(fogBandCount, 0, 16);
        for (int i = 0; i < count; i++)
        {
            float t = count <= 1 ? .5f : i / (float)(count - 1);
            float x = Mathf.Lerp(left - 2f, right + 2f, t);
            float y = bottom + 1.4f + Mathf.Repeat(i * 1.37f, 1f) * halfH * .44f;
            float width = 4.8f + Mathf.Repeat(i * 2.19f, 1f) * 4.7f;
            float height = .65f + Mathf.Repeat(i * 3.11f, 1f) * .85f;
            Color fogBlue = new Color(.20f, .38f, .44f, fogOpacity);
            Color fogRed = new Color(.38f, .13f, .12f, fogOpacity * .88f);
            SpriteRenderer fog = ModePart("Drifting chamber fog", new Vector2(x, y),
                new Vector2(width, height), fogBlue, fogRed, -240, Circle);
            fogBands.Add(new FogBand
            {
                transform = fog.transform,
                startX = x,
                speed = .06f + Mathf.Repeat(i * .31f, 1f) * .09f,
                span = right - left + width + 4f
            });
        }
    }

    private void ApplyMode(bool blue)
    {
        lastBlue = blue;
        foreach (TintedPart part in tintedParts)
        {
            if (part.renderer != null)
            {
                part.renderer.color = blue ? part.blue : part.red;
            }
        }
    }

    private void AnimateAtmosphere(bool blue)
    {
        float clock = Application.isPlaying ? Time.unscaledTime : Time.realtimeSinceStartup;
        foreach (FogBand fog in fogBands)
        {
            if (fog.transform == null)
            {
                continue;
            }
            Vector3 position = fog.transform.position;
            float travel = Mathf.Repeat(clock * fog.speed, 1f) * fog.span;
            position.x = fog.startX + travel;
            if (position.x > sceneCamera.transform.position.x + lastCameraAspect * lastCameraSize + 5f)
            {
                position.x -= fog.span;
            }
            fog.transform.position = position;
        }

        foreach (AlarmLamp lamp in alarmLamps)
        {
            if (lamp.renderer == null)
            {
                continue;
            }
            Color baseColor = blue ? lamp.blue : lamp.red;
            float pulse = .58f + Mathf.Sin(clock * (blue ? 1.25f : 3.8f) + lamp.phase) * alarmPulse;
            pulse = Mathf.Clamp01(pulse);
            lamp.renderer.color = new Color(baseColor.r, baseColor.g, baseColor.b,
                Mathf.Lerp(.24f, 1f, pulse));
        }
    }

    private SpriteRenderer ModePart(string partName, Vector2 position, Vector2 size,
        Color blue, Color red, int order, Sprite sprite = null)
    {
        var part = new GameObject(partName);
        part.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
        part.transform.SetParent(generated.transform, false);
        part.transform.position = new Vector3(position.x, position.y, 0f);
        part.transform.localScale = new Vector3(size.x, size.y, 1f);
        var renderer = part.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite != null ? sprite : Square;
        renderer.sortingOrder = order;
        renderer.color = blue;
        tintedParts.Add(new TintedPart { renderer = renderer, blue = blue, red = red });
        return renderer;
    }

    private SpriteRenderer ImagePart(string partName, Vector2 position, Vector2 size,
        Sprite sprite, int order)
    {
        var part = new GameObject(partName);
        part.hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
        part.transform.SetParent(generated.transform, false);
        part.transform.position = new Vector3(position.x, position.y, 0f);

        Vector2 bounds = sprite.bounds.size;
        part.transform.localScale = new Vector3(
            size.x / Mathf.Max(.01f, bounds.x),
            size.y / Mathf.Max(.01f, bounds.y), 1f);

        var renderer = part.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
        renderer.color = Color.white;
        return renderer;
    }

    private static Color Fade(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }

    private void ClearGenerated()
    {
        tintedParts.Clear();
        fogBands.Clear();
        alarmLamps.Clear();
        if (generated != null)
        {
            if (Application.isPlaying)
            {
                Destroy(generated);
            }
            else
            {
                DestroyImmediate(generated);
            }
        }
        generated = null;
        observerPortrait = null;
        built = false;
    }
}
