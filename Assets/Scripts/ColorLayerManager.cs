using UnityEngine;
using UnityEngine.InputSystem;

public class ColorLayerManager : MonoBehaviour
{
    public GameObject[] redObjects = new GameObject[0];
    public GameObject[] blueObjects = new GameObject[0];

    private bool redLayerActive = true;
    public bool IsBlueActive => !redLayerActive;
    public bool IsBlueBackground => redLayerActive;
    public bool IsOrangeBackground => !redLayerActive;

    public bool CaptureCheckpointState()
    {
        return redLayerActive;
    }

    public void RestoreCheckpointState(bool savedRedLayerActive)
    {
        redLayerActive = savedRedLayerActive;
        ApplyLayer();
    }
    private void Start()
    {
        ApplyLayer();
    }

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        bool keyboardSwitch =
            Keyboard.current.leftShiftKey.wasPressedThisFrame ||
            Keyboard.current.rightShiftKey.wasPressedThisFrame ||
            Keyboard.current.kKey.wasPressedThisFrame;
        bool mouseSwitch = Mouse.current != null &&
            Mouse.current.rightButton.wasPressedThisFrame;

        if (keyboardSwitch || mouseSwitch)
        {
            redLayerActive = !redLayerActive;
            ApplyLayer();
        }
    }

    private void ApplyLayer()
    {
        foreach (GameObject item in redObjects)
        {
            item.SetActive(redLayerActive);
        }

        foreach (GameObject item in blueObjects)
        {
            item.SetActive(!redLayerActive);
        }

        if (Camera.main != null)
        {
            Camera.main.backgroundColor = redLayerActive
                ? new Color(63f / 255f, 101f / 255f, 112f / 255f) // #3F6570
                : new Color(138f / 255f, 80f / 255f, 74f / 255f);  // #8A504A
        }
    }
}
