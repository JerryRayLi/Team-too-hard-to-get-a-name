using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class SpikeCheckpoint : MonoBehaviour
{
    private const string SpikeSceneName = "Level_TIanyu1";

    [Header("Respawn")]
    public Vector2 respawnOffset;

    [Header("Display")]
    public Vector2 labelOffset = new Vector2(0f, 1.8f);

    private sealed class Snapshot
    {
        public string scenePath;
        public Vector3 respawnPosition;
        public readonly Dictionary<string, SpikeTrap.CheckpointState> spikes = new();
        public readonly Dictionary<string, bool> triggers = new();
        public readonly Dictionary<string, float> movingPlatforms = new();
        public readonly Dictionary<string, FlashingPlatform.CheckpointState> flashingPlatforms = new();
        public bool hasColorState;
        public bool redLayerActive;
    }

    private static Snapshot savedSnapshot;
    private static Sprite markerSprite;

    private SpriteRenderer marker;
    private bool restoreAfterLoad;

    public bool IsSaved => savedSnapshot != null &&
        savedSnapshot.scenePath == gameObject.scene.path;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRuntimeState()
    {
        savedSnapshot = null;
        markerSprite = null;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != SpikeSceneName)
        {
            savedSnapshot = null;
        }
    }

    private void Awake()
    {
        BoxCollider2D trigger = GetComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        restoreAfterLoad = IsSaved;
        CreateMarker();
        UpdateMarker();

        // PlayerRespawn starts its regroup particle effect in Start(). Move the
        // player during Awake so that effect is already centered on the saved
        // checkpoint. The rest of the map still waits until every component
        // has completed initialization before its snapshot is restored.
        if (restoreAfterLoad)
        {
            RestorePlayerPosition(savedSnapshot);
        }
    }

    private IEnumerator Start()
    {
        if (!restoreAfterLoad)
        {
            yield break;
        }

        // Wait until every scene component has completed Awake and Start before
        // replacing its default state with the saved checkpoint snapshot.
        yield return null;
        RestoreSnapshot();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (IsSaved || other.GetComponentInParent<PlayerRespawn>() == null)
        {
            return;
        }

        CaptureSnapshot();
    }

    private void CaptureSnapshot()
    {
        Snapshot snapshot = new Snapshot
        {
            scenePath = gameObject.scene.path,
            respawnPosition = transform.position + (Vector3)respawnOffset
        };

        foreach (SpikeTrap spike in FindObjectsByType<SpikeTrap>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            snapshot.spikes[GetScenePath(spike.transform)] =
                spike.CaptureCheckpointState();
        }

        foreach (SpikeTrapTrigger trigger in FindObjectsByType<SpikeTrapTrigger>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            snapshot.triggers[GetScenePath(trigger.transform)] =
                trigger.CaptureCheckpointState();
        }

        foreach (MovingPlatform platform in FindObjectsByType<MovingPlatform>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            snapshot.movingPlatforms[GetScenePath(platform.transform)] =
                platform.CaptureCheckpointPhase();
        }

        foreach (FlashingPlatform platform in FindObjectsByType<FlashingPlatform>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            snapshot.flashingPlatforms[GetScenePath(platform.transform)] =
                platform.CaptureCheckpointState();
        }

        ColorLayerManager colors = FindFirstObjectByType<ColorLayerManager>();
        if (colors != null)
        {
            snapshot.hasColorState = true;
            snapshot.redLayerActive = colors.CaptureCheckpointState();
        }

        savedSnapshot = snapshot;
        UpdateMarker();
    }

    private void RestoreSnapshot()
    {
        Snapshot snapshot = savedSnapshot;
        if (snapshot == null || snapshot.scenePath != gameObject.scene.path)
        {
            return;
        }

        if (snapshot.hasColorState)
        {
            ColorLayerManager colors = FindFirstObjectByType<ColorLayerManager>();
            if (colors != null)
            {
                colors.RestoreCheckpointState(snapshot.redLayerActive);
            }
        }

        foreach (SpikeTrap spike in FindObjectsByType<SpikeTrap>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (snapshot.spikes.TryGetValue(
                    GetScenePath(spike.transform), out SpikeTrap.CheckpointState state))
            {
                spike.RestoreCheckpointState(state);
            }
        }

        foreach (SpikeTrapTrigger trigger in FindObjectsByType<SpikeTrapTrigger>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (snapshot.triggers.TryGetValue(
                    GetScenePath(trigger.transform), out bool state))
            {
                trigger.RestoreCheckpointState(state);
            }
        }

        foreach (MovingPlatform platform in FindObjectsByType<MovingPlatform>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (snapshot.movingPlatforms.TryGetValue(
                    GetScenePath(platform.transform), out float phase))
            {
                platform.RestoreCheckpointPhase(phase);
            }
        }

        foreach (FlashingPlatform platform in FindObjectsByType<FlashingPlatform>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (snapshot.flashingPlatforms.TryGetValue(
                    GetScenePath(platform.transform), out FlashingPlatform.CheckpointState state))
            {
                platform.RestoreCheckpointState(state);
            }
        }

        RestorePlayerPosition(snapshot);

        UpdateMarker();
    }

    private static void RestorePlayerPosition(Snapshot snapshot)
    {
        if (snapshot == null)
        {
            return;
        }

        PlayerRespawn player = FindFirstObjectByType<PlayerRespawn>();
        if (player != null)
        {
            Rigidbody2D body = player.GetComponent<Rigidbody2D>();
            player.transform.position = snapshot.respawnPosition;
            if (body != null)
            {
                body.position = snapshot.respawnPosition;
                body.linearVelocity = Vector2.zero;
                body.angularVelocity = 0f;
            }
        }
    }

    private static string GetScenePath(Transform target)
    {
        string path = target.name + "[" + target.GetSiblingIndex() + "]";
        while (target.parent != null)
        {
            target = target.parent;
            path = target.name + "[" + target.GetSiblingIndex() + "]/" + path;
        }
        return path;
    }

    private void CreateMarker()
    {
        GameObject markerObject = new GameObject("Checkpoint Marker");
        markerObject.transform.SetParent(transform, false);
        markerObject.transform.localPosition = new Vector3(0f, 0.65f, 0f);
        markerObject.transform.localScale = new Vector3(0.18f, 1.3f, 1f);

        marker = markerObject.AddComponent<SpriteRenderer>();
        marker.sprite = GetMarkerSprite();
        marker.sortingOrder = 20;
    }

    private void UpdateMarker()
    {
        if (marker != null)
        {
            marker.color = IsSaved
                ? new Color(0.25f, 1f, 0.55f, 0.95f)
                : new Color(1f, 0.72f, 0.25f, 0.9f);
        }
    }

    private static Sprite GetMarkerSprite()
    {
        if (markerSprite != null)
        {
            return markerSprite;
        }

        Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        texture.name = "SPIKES Checkpoint Marker";
        texture.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
        texture.Apply(false, true);
        markerSprite = Sprite.Create(texture, new Rect(0, 0, 2, 2),
            new Vector2(0.5f, 0.5f), 2f);
        return markerSprite;
    }

    private void OnGUI()
    {
        if (Camera.main == null || Time.timeScale <= 0f)
        {
            return;
        }

        Vector3 screen = Camera.main.WorldToScreenPoint(
            transform.position + (Vector3)labelOffset);
        if (screen.z <= 0f)
        {
            return;
        }

        string caption = IsSaved ? "CHECKPOINT SAVED" : "CHECKPOINT";
        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            fontSize = GameHUD.ScaleFont(20),
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        style.normal.textColor = IsSaved
            ? new Color(0.45f, 1f, 0.62f)
            : new Color(1f, 0.82f, 0.42f);

        Vector2 size = style.CalcSize(new GUIContent(caption)) +
            new Vector2(18f, 10f);
        GUI.Label(new Rect(
            screen.x - size.x * 0.5f,
            Screen.height - screen.y - size.y * 0.5f,
            size.x,
            size.y), caption, style);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.72f, 0.25f, 0.8f);
        Gizmos.DrawWireCube(transform.position + Vector3.up * 0.65f,
            new Vector3(0.4f, 1.5f, 0f));
    }
}
