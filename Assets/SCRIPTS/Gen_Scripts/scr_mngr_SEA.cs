using UnityEngine;
using UnityEngine.Rendering;

public class OceanSystemManager : MonoBehaviour
{
    [Header("3D Wave Settings")]
    public float baseWaterLevel = 0f;
    public float waveSpeed = 1.2f;
    public float waveHeight = 0.65f;
    public float waveFrequency = 0.18f;

    [Header("Underwater Blur & Tint References")]
    public Transform vrHeadCamera; // Drag your XR Main Camera here
    public Volume underwaterVolume;
    public float transitionSpeed = 10f;

    private float _currentBlend;

    void Start()
    {
        if (underwaterVolume != null)
            underwaterVolume.weight = 0f;
    }

    void Update()
    {
        if (vrHeadCamera == null || underwaterVolume == null) return;

        // Check if VR headset is below the exact 3D wave height
        float waterSurfaceY = GetWaterHeightAt(vrHeadCamera.position);
        bool isUnderwater = vrHeadCamera.position.y < waterSurfaceY;

        // Smoothly fade the underwater blur and blue tint
        float targetWeight = isUnderwater ? 1f : 0f;
        _currentBlend = Mathf.MoveTowards(_currentBlend, targetWeight, Time.deltaTime * transitionSpeed);
        underwaterVolume.weight = _currentBlend;
    }

    // Shared wave height formula used by Underwater Blur, VR Swimming, Splash Crater, and Boats
    public float GetWaterHeightAt(Vector3 worldPos)
    {
        float freq1 = waveFrequency;
        float freq2 = waveFrequency * 1.6f;
        float speed1 = Time.time * waveSpeed;
        float speed2 = Time.time * waveSpeed * 1.3f;

        float phase1 = (worldPos.x * 0.8f + worldPos.z * 0.6f) * freq1 + speed1;
        float phase2 = (worldPos.x * -0.5f + worldPos.z * 0.86f) * freq2 + speed2;

        float h1 = Mathf.Sin(phase1) * waveHeight;
        float h2 = Mathf.Sin(phase2) * (waveHeight * 0.5f);

        return baseWaterLevel + h1 + h2;
    }
}
