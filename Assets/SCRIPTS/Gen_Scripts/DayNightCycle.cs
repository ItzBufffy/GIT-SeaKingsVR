using Photon.Pun;
using UnityEngine;
using UnityEngine.Rendering;

public class DayNightCycle : MonoBehaviour
{
    [Header("Time Settings")]
    [Tooltip("Full day length in real-world seconds (1200 = 20 mins)")]
    public float fullDaySeconds = 1200f;
    [Range(0f, 1f)] public float timeOfDay = 0.25f;

    [Header("Sun & Moon Objects")]
    public Light sunLight;
    public Light moonLight;
    public Transform celestialPivot;

    [Header("Environment Materials")]
    public Material proceduralSkybox;
    public Material cloudDomeMat;

    [Header("Color Gradients")]
    public Gradient sunColorGradient;
    public Gradient skyTintGradient;
    public Gradient fogColorGradient;
    public Gradient cloudLitGradient;
    public Gradient cloudShadowGradient;

    public bool IsNight => timeOfDay < 0.25f || timeOfDay > 0.75f;

    void Start()
    {
        RenderSettings.ambientMode = AmbientMode.Flat;
    }

    void Update()
    {
        // Syncs exact time of day across all players in the Photon room with zero network traffic
        double networkSeconds = PhotonNetwork.InRoom ? PhotonNetwork.Time : Time.timeAsDouble;
        timeOfDay = (float)((networkSeconds / Mathf.Max(1f, fullDaySeconds)) % 1.0);

        UpdateSunAndMoon();
        UpdateSkyAndClouds();
    }

    private void UpdateSunAndMoon()
    {
        float sunAngle = (timeOfDay - 0.25f) * 360f;
        float moonAngle = sunAngle + 180f;

        if (sunLight != null)
        {
            sunLight.transform.rotation = Quaternion.Euler(sunAngle, -30f, 0f);
            sunLight.color = sunColorGradient.Evaluate(timeOfDay);

            float sunHeight = Mathf.Sin(sunAngle * Mathf.Deg2Rad);
            sunLight.intensity = Mathf.Clamp01((sunHeight + 0.1f) * 2.5f) * 1.35f;
            sunLight.enabled = sunHeight > -0.15f;
        }

        if (moonLight != null)
        {
            moonLight.transform.rotation = Quaternion.Euler(moonAngle, -30f, 0f);

            float moonHeight = Mathf.Sin(moonAngle * Mathf.Deg2Rad);
            moonLight.intensity = Mathf.Clamp01((moonHeight + 0.25f) * 2.0f) * 0.65f;
            moonLight.enabled = moonHeight > -0.25f;
        }

        if (celestialPivot != null)
        {
            celestialPivot.rotation = Quaternion.Euler(sunAngle, -30f, 0f);
        }
    }

    private void UpdateSkyAndClouds()
    {
        float sunHeight = Mathf.Sin((timeOfDay - 0.25f) * 360f * Mathf.Deg2Rad);
        float dayBlend = Mathf.SmoothStep(0f, 1f, (sunHeight + 0.2f) / 0.4f);

        if (proceduralSkybox != null)
        {
            proceduralSkybox.SetColor("_SkyTint", skyTintGradient.Evaluate(timeOfDay));
            proceduralSkybox.SetColor("_GroundColor", Color.Lerp(new Color(0.03f, 0.06f, 0.14f), new Color(0.08f, 0.22f, 0.40f), dayBlend));
            proceduralSkybox.SetFloat("_Exposure", Mathf.Lerp(0.14f, 1.2f, dayBlend));
        }

        if (cloudDomeMat != null)
        {
            cloudDomeMat.SetColor("_CloudColor", cloudLitGradient.Evaluate(timeOfDay));
            cloudDomeMat.SetColor("_ShadowColor", cloudShadowGradient.Evaluate(timeOfDay));
            cloudDomeMat.SetFloat("_Coverage", Mathf.Lerp(0f, 0.48f, dayBlend));
            cloudDomeMat.SetFloat("_StarVisibility", 1f - dayBlend);
        }

        Color nightAmbient = new Color(0.14f, 0.20f, 0.34f);
        Color dayAmbient = fogColorGradient.Evaluate(timeOfDay) * 0.95f;
        RenderSettings.ambientLight = Color.Lerp(nightAmbient, dayAmbient, dayBlend);

        if (RenderSettings.fogMode == FogMode.Linear)
        {
            RenderSettings.fogColor = Color.Lerp(new Color(0.05f, 0.09f, 0.18f), fogColorGradient.Evaluate(timeOfDay), dayBlend);
        }
    }
}
