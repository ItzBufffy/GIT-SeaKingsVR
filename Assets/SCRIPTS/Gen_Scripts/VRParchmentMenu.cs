using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class VRParchmentMenu : MonoBehaviour
{
    [Header("XR Origin References")]
    public Transform vrHeadCamera; // Drag XR Origin -> Camera Offset -> Main Camera
    public GameObject menuVisualRoot; // Child World Space Canvas (VRTabletMenu)

    [Header("Menu Button Input")]
    [Tooltip("Set to XRI LeftHand/SecondaryButton (Y) or Menu")]
    public InputActionProperty toggleMenuAction;

    [Header("Lazy-Follow Settings (Like Video 1)")]
    public float distanceFromFace = 0.72f;
    public float verticalOffset = -0.08f;
    public float followSmoothSpeed = 6.5f;

    [Header("Tab Panels & Buttons")]
    public GameObject serverTabPanel;
    public GameObject settingsTabPanel;
    public GameObject statsTabPanel;
    public Image serverTabHighlight;
    public Image settingsTabHighlight;
    public Image statsTabHighlight;
    public Color activeTabColor = new Color(1f, 0.9f, 0.1f);
    public Color inactiveTabColor = new Color(0.55f, 0.35f, 0.18f);

    [Header("Bottom Currency & Room Info")]
    public TextMeshProUGUI roomNameText;
    public TextMeshProUGUI moneyCounterText;

    [Header("Audio")]
    public AudioSource uiAudioSource;
    public AudioClip pokeClickClip;

    private bool _isOpen = false;
    private float _lastToggleTime = -1f;

    void OnEnable()
    {
        if (toggleMenuAction.action != null)
        {
            toggleMenuAction.action.Enable();
            toggleMenuAction.action.performed += OnMenuButtonPressed;
        }
    }

    void OnDisable()
    {
        if (toggleMenuAction.action != null)
        {
            toggleMenuAction.action.performed -= OnMenuButtonPressed;
        }
    }

    void Start()
    {
        _isOpen = false;
        if (menuVisualRoot != null)
            menuVisualRoot.SetActive(false);

        SelectTab(0);
    }

    void Update()
    {
        // Keyboard fallback for instant Editor testing (press M)
        if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame)
        {
            ToggleMenu();
        }
    }

    private void OnMenuButtonPressed(InputAction.CallbackContext ctx)
    {
        ToggleMenu();
    }

    public void ToggleMenu()
    {
        SetMenuOpen(!_isOpen);
    }

    public void SetMenuOpen(bool open)
    {
        if (Time.unscaledTime - _lastToggleTime < 0.25f) return;
        _lastToggleTime = Time.unscaledTime;

        _isOpen = open;
        if (menuVisualRoot != null)
            menuVisualRoot.SetActive(_isOpen);

        if (_isOpen && vrHeadCamera != null)
        {
            SnapInFrontOfPlayer();
        }

        PlayClickSound();
    }

    private void SnapInFrontOfPlayer()
    {
        Vector3 flatForward = new Vector3(vrHeadCamera.forward.x, 0f, vrHeadCamera.forward.z).normalized;
        if (flatForward.sqrMagnitude < 0.01f) flatForward = vrHeadCamera.forward;

        transform.position = vrHeadCamera.position + (flatForward * distanceFromFace) + (Vector3.up * verticalOffset);
        transform.rotation = Quaternion.LookRotation(transform.position - vrHeadCamera.position);
    }

    void LateUpdate()
    {
        if (!_isOpen || vrHeadCamera == null) return;

        Vector3 flatForward = new Vector3(vrHeadCamera.forward.x, 0f, vrHeadCamera.forward.z).normalized;
        if (flatForward.sqrMagnitude < 0.01f) flatForward = vrHeadCamera.forward;

        Vector3 targetPos = vrHeadCamera.position + (flatForward * distanceFromFace) + (Vector3.up * verticalOffset);
        transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * followSmoothSpeed);

        Quaternion targetRot = Quaternion.LookRotation(transform.position - vrHeadCamera.position);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * followSmoothSpeed);
    }

    // 0 = Server Leaderboard, 1 = Settings, 2 = Stats & Mastery
    public void SelectTab(int tabIndex)
    {
        if (serverTabPanel != null) serverTabPanel.SetActive(tabIndex == 0);
        if (settingsTabPanel != null) settingsTabPanel.SetActive(tabIndex == 1);
        if (statsTabPanel != null) statsTabPanel.SetActive(tabIndex == 2);

        if (serverTabHighlight != null) serverTabHighlight.color = (tabIndex == 0) ? activeTabColor : inactiveTabColor;
        if (settingsTabHighlight != null) settingsTabHighlight.color = (tabIndex == 1) ? activeTabColor : inactiveTabColor;
        if (statsTabHighlight != null) statsTabHighlight.color = (tabIndex == 2) ? activeTabColor : inactiveTabColor;

        PlayClickSound();
    }

    public void UpdateBottomBar(string roomName, int money)
    {
        if (roomNameText != null) roomNameText.text = $"Server: {roomName}";
        if (moneyCounterText != null) moneyCounterText.text = $"{money:N0}";
    }

    public void PlayClickSound()
    {
        if (uiAudioSource != null && pokeClickClip != null)
            uiAudioSource.PlayOneShot(pokeClickClip);
    }
}
