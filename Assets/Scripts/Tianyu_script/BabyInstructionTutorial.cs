using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class BabyInstructionTutorial : MonoBehaviour
{
    private const float TriggerDistance = 2.6f;

    private GameplayInstructionsToggle instructions;
    private PlayerController playerController;
    private PlayerRespawn playerRespawn;
    private ColorLayerManager colorLayerManager;
    private Rigidbody2D playerBody;
    private GameObject focusOverlay;
    private RectTransform arrow;
    private float startX;
    private float previousTimeScale = 1f;
    private bool playerWasEnabled;
    private bool respawnWasEnabled;
    private bool colorsWereEnabled;
    private bool playerLocated;
    private bool guideActive;
    private bool completed;

    public void Configure(GameplayInstructionsToggle toggle)
    {
        instructions = toggle;
        instructions.ExpandedChanged += HandleInstructionsChanged;
        CreateFocusOverlay();
    }

    private void Start()
    {
        LocatePlayer();
    }

    private void Update()
    {
        if (guideActive)
        {
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 5f) * 0.08f;
            if (arrow != null)
            {
                arrow.localScale = Vector3.one * pulse;
            }
            return;
        }

        if (completed)
        {
            return;
        }

        if (!playerLocated)
        {
            LocatePlayer();
            return;
        }

        if (playerController.transform.position.x >= startX + TriggerDistance)
        {
            BeginGuide();
        }
    }

    private void LocatePlayer()
    {
        playerController = Object.FindFirstObjectByType<PlayerController>();
        if (playerController == null)
        {
            return;
        }

        playerRespawn = playerController.GetComponent<PlayerRespawn>();
        playerBody = playerController.GetComponent<Rigidbody2D>();
        colorLayerManager = Object.FindFirstObjectByType<ColorLayerManager>();
        startX = playerController.transform.position.x;
        playerLocated = true;
    }

    private void BeginGuide()
    {
        guideActive = true;
        previousTimeScale = Time.timeScale;

        playerWasEnabled = playerController != null && playerController.enabled;
        respawnWasEnabled = playerRespawn != null && playerRespawn.enabled;
        colorsWereEnabled = colorLayerManager != null && colorLayerManager.enabled;

        if (playerController != null)
        {
            playerController.enabled = false;
        }
        if (playerRespawn != null)
        {
            playerRespawn.enabled = false;
        }
        if (colorLayerManager != null)
        {
            colorLayerManager.enabled = false;
        }
        if (playerBody != null)
        {
            playerBody.linearVelocity = Vector2.zero;
            playerBody.angularVelocity = 0f;
        }

        Time.timeScale = 0f;
        focusOverlay.SetActive(true);
        instructions.transform.SetAsLastSibling();
    }

    private void HandleInstructionsChanged(bool expanded)
    {
        if (!expanded)
        {
            return;
        }

        if (guideActive)
        {
            FinishGuide();
        }
        else
        {
            // Opening the menu before the forced prompt proves the player has
            // already discovered the button, so the interruption is unnecessary.
            completed = true;
        }
    }

    private void FinishGuide()
    {
        guideActive = false;
        completed = true;
        focusOverlay.SetActive(false);

        if (playerController != null)
        {
            playerController.enabled = playerWasEnabled;
        }
        if (playerRespawn != null)
        {
            playerRespawn.enabled = respawnWasEnabled;
        }
        if (colorLayerManager != null)
        {
            colorLayerManager.enabled = colorsWereEnabled;
        }

        Time.timeScale = previousTimeScale;
    }

    private void CreateFocusOverlay()
    {
        focusOverlay = new GameObject("Instruction Button Tutorial", typeof(Image));
        RectTransform overlayRect = (RectTransform)focusOverlay.transform;
        overlayRect.SetParent(transform, false);
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;
        overlayRect.SetAsFirstSibling();

        Image darkener = focusOverlay.GetComponent<Image>();
        darkener.color = new Color(0f, 0f, 0f, 0.72f);
        darkener.raycastTarget = true;

        GameObject arrowObject = new GameObject("Arrow", typeof(Text));
        arrow = (RectTransform)arrowObject.transform;
        arrow.SetParent(overlayRect, false);
        arrow.anchorMin = new Vector2(0, 1);
        arrow.anchorMax = new Vector2(0, 1);
        arrow.pivot = new Vector2(0.5f, 0.5f);
        arrow.anchoredPosition = new Vector2(104, -132);
        arrow.sizeDelta = new Vector2(90, 90);

        Text arrowText = arrowObject.GetComponent<Text>();
        arrowText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        arrowText.fontSize = 68;
        arrowText.fontStyle = FontStyle.Bold;
        arrowText.alignment = TextAnchor.MiddleCenter;
        arrowText.color = Color.white;
        arrowText.text = "↖";
        arrowText.raycastTarget = false;

        GameObject promptObject = new GameObject("Prompt", typeof(Text));
        RectTransform promptRect = (RectTransform)promptObject.transform;
        promptRect.SetParent(overlayRect, false);
        promptRect.anchorMin = new Vector2(0, 1);
        promptRect.anchorMax = new Vector2(0, 1);
        promptRect.pivot = new Vector2(0, 1);
        promptRect.anchoredPosition = new Vector2(144, -118);
        promptRect.sizeDelta = new Vector2(530, 70);

        Text prompt = promptObject.GetComponent<Text>();
        prompt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        prompt.fontSize = 30;
        prompt.fontStyle = FontStyle.Bold;
        prompt.alignment = TextAnchor.MiddleLeft;
        prompt.color = Color.white;
        prompt.text = "CLICK THE  i  BUTTON TO VIEW CONTROLS";
        prompt.raycastTarget = false;

        focusOverlay.SetActive(false);
    }

    private void OnDestroy()
    {
        if (instructions != null)
        {
            instructions.ExpandedChanged -= HandleInstructionsChanged;
        }

        if (guideActive)
        {
            Time.timeScale = previousTimeScale;
        }
    }
}
