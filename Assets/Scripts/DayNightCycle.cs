using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Läser GameClock och ljussätter scenen. Tiden ligger kvar i klockan.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Light))]
public class DayNightCycle : MonoBehaviour
{
    [SerializeField] private GameClock clock;

    [Header("Sun (Directional Light)")]
    [SerializeField] private float sunYaw = -30f;
    [Min(0f)]
    [SerializeField] private float daylightIntensity = 2f;
    [SerializeField] private Color middaySunColor = new Color(1f, 0.96f, 0.85f);
    [SerializeField] private Color horizonSunColor = new Color(1f, 0.45f, 0.25f);

    [Header("Environment")]
    [SerializeField] private Color dayAmbientColor = new Color(0.45f, 0.55f, 0.65f);
    [SerializeField] private Color nightAmbientColor = new Color(0.025f, 0.035f, 0.07f);
    [Min(0f)]
    [SerializeField] private float daySkyExposure = 1.3f;
    [Min(0f)]
    [SerializeField] private float nightSkyExposure = 0.02f;

    private Light sun;
    private Light originalSun;
    private Quaternion originalRotation;
    private Color originalSunColor;
    private float originalSunIntensity;
    private bool originalUseColorTemperature;
    private AmbientMode originalAmbientMode;
    private Color originalAmbientColor;
    private float originalReflectionIntensity;
    private Material originalSkybox;
    private Material runtimeSkybox;

    private void OnEnable()
    {
        sun = GetComponent<Light>();
        originalRotation = sun.transform.rotation;
        originalSunColor = sun.color;
        originalSunIntensity = sun.intensity;
        originalUseColorTemperature = sun.useColorTemperature;
        originalSun = RenderSettings.sun;
        originalAmbientMode = RenderSettings.ambientMode;
        originalAmbientColor = RenderSettings.ambientLight;
        originalReflectionIntensity = RenderSettings.reflectionIntensity;
        originalSkybox = RenderSettings.skybox;

        // Ändra en tillfällig kopia, så att materialfilen inte skrivs över.
        // Unitys vanliga Procedural Skybox har egenskapen _Exposure.
        if (originalSkybox != null && originalSkybox.HasProperty("_Exposure"))
        {
            runtimeSkybox = new Material(originalSkybox) { hideFlags = HideFlags.DontSave };
            RenderSettings.skybox = runtimeSkybox;
        }
    }

    private void LateUpdate()
    {
        // En scenreferens kan ha försvunnit när en dubbel klocka rensats bort.
        if (clock == null) clock = GameClock.Instance;
        if (clock == null) return;

        // Midnatt = -90°, soluppgång = 0°, middag = 90° och solnedgång = 180°.
        sun.transform.rotation = Quaternion.Euler(clock.Angle - 90f, sunYaw, 0f);

        // 0 när solen är under horisonten, 1 när den står rakt ovanför oss.
        float daylight = Mathf.Clamp01(Vector3.Dot(-sun.transform.forward, Vector3.up));
        sun.useColorTemperature = false;
        sun.intensity = daylightIntensity * daylight;
        sun.color = Color.Lerp(horizonSunColor, middaySunColor, daylight);
        RenderSettings.sun = sun;

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = Color.Lerp(nightAmbientColor, dayAmbientColor, daylight);
        RenderSettings.reflectionIntensity = Mathf.Lerp(0.05f, 1f, daylight);

        if (runtimeSkybox != null)
            runtimeSkybox.SetFloat("_Exposure", Mathf.Lerp(nightSkyExposure, daySkyExposure, daylight));
    }

    private void OnDisable()
    {
        // Återställ scenens ljussättning när komponenten stängs av.
        if (sun != null)
        {
            sun.transform.rotation = originalRotation;
            sun.color = originalSunColor;
            sun.intensity = originalSunIntensity;
            sun.useColorTemperature = originalUseColorTemperature;
        }
        RenderSettings.sun = originalSun;
        RenderSettings.ambientMode = originalAmbientMode;
        RenderSettings.ambientLight = originalAmbientColor;
        RenderSettings.reflectionIntensity = originalReflectionIntensity;

        if (runtimeSkybox != null)
        {
            if (RenderSettings.skybox == runtimeSkybox) RenderSettings.skybox = originalSkybox;
            Destroy(runtimeSkybox);
        }
    }
}
