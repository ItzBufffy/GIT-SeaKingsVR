using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using TMPro;

public class VRSettingsManager : MonoBehaviour
{
    [Header("XR Origin Turn Providers")]
    public ActionBasedSnapTurnProvider snapTurnProvider;
    public ActionBasedContinuousTurnProvider smoothTurnProvider;
    public GameObject seaSickVignetteObject; // TunnelingVignetteController on XR Origin

    [Header("UI Sliders & Labels")]
    public Slider sfxSlider;
    public Slider musicSlider;
    public TextMeshProUGUI turnTypeLabel;
    public Slider turnSpeedSlider;
    public TextMeshProUGUI vignetteLabel;

    public AudioSource musicAudioSource;

    private bool _isSnapTurn = true;
    private bool _vignetteOn = false;

    void Start()
    {
        ApplyTurnMode();
        ApplyVignette();
    }

    // Hook to ◄ and ► buttons next to SFX
    public void AdjustSFX(float delta)
    {
        if (sfxSlider == null) return;
        sfxSlider.value = Mathf.Clamp01(sfxSlider.value + delta);
        AudioListener.volume = sfxSlider.value;
    }

    // Hook to ◄ and ► buttons next to Music
    public void AdjustMusic(float delta)
    {
        if (musicSlider == null) return;
        musicSlider.value = Mathf.Clamp01(musicSlider.value + delta);
        if (musicAudioSource != null) musicAudioSource.volume = musicSlider.value;
    }

    // Hook to Turning Type button (toggles Snap <-> Smooth)
    public void ToggleTurnType()
    {
        _isSnapTurn = !_isSnapTurn;
        ApplyTurnMode();
    }

    private void ApplyTurnMode()
    {
        if (snapTurnProvider != null) snapTurnProvider.enabled = _isSnapTurn;
        if (smoothTurnProvider != null) smoothTurnProvider.enabled = !_isSnapTurn;
        if (turnTypeLabel != null) turnTypeLabel.text = _isSnapTurn ? "Snap" : "Smooth";
    }

    // Hook to ◄ and ► buttons next to Turn Speed
    public void AdjustTurnSpeed(float delta)
    {
        if (turnSpeedSlider == null) return;
        turnSpeedSlider.value = Mathf.Clamp01(turnSpeedSlider.value + delta);

        if (snapTurnProvider != null)
            snapTurnProvider.turnAmount = Mathf.Lerp(30f, 90f, turnSpeedSlider.value);
        if (smoothTurnProvider != null)
            smoothTurnProvider.turnSpeed = Mathf.Lerp(45f, 180f, turnSpeedSlider.value);
    }

    // Hook to Sea-Sick Vignette button (toggles Off <-> On)
    public void ToggleVignette()
    {
        _vignetteOn = !_vignetteOn;
        ApplyVignette();
    }

    private void ApplyVignette()
    {
        if (seaSickVignetteObject != null) seaSickVignetteObject.SetActive(_vignetteOn);
        if (vignetteLabel != null) vignetteLabel.text = _vignetteOn ? "On" : "Off";
    }
}
