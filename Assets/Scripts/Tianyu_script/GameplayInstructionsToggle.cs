using System;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class GameplayInstructionsToggle : MonoBehaviour
{
    private GameObject details;
    private Image buttonBackground;
    private bool isExpanded;
    private bool configured;

    public bool IsExpanded => isExpanded;
    public event Action<bool> ExpandedChanged;

    public void Configure(
        GameObject detailsPanel,
        Image background,
        UnityEngine.UI.Button toggleButton,
        bool startsExpanded)
    {
        details = detailsPanel;
        buttonBackground = background;
        toggleButton.onClick.AddListener(Toggle);
        configured = true;
        SetExpanded(startsExpanded);
    }

    private void Toggle()
    {
        SetExpanded(!isExpanded);
    }

    public void SetExpanded(bool expanded)
    {
        if (!configured && details == null)
        {
            return;
        }

        bool changed = isExpanded != expanded;
        isExpanded = expanded;

        if (details != null)
        {
            details.SetActive(isExpanded);
        }

        if (buttonBackground != null)
        {
            buttonBackground.color = isExpanded
                ? new Color(0.29f, 0.69f, 0.76f, 0.96f)
                : new Color(0.05f, 0.09f, 0.11f, 0.88f);
        }

        if (changed)
        {
            ExpandedChanged?.Invoke(isExpanded);
        }
    }
}
