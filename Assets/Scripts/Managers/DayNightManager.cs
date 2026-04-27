using UnityEngine;

public class DayNightManager : MonoBehaviour
{
    public static DayNightManager Instance;

    [Header("Sun / Moon Light")]
    [SerializeField] private Light directionalLight;

    [Header("Day Settings")]
    [SerializeField] private Color  dayLightColor     = new Color(1f,    0.95f, 0.84f);
    [SerializeField] private float  dayLightIntensity = 1f;
    [SerializeField] private float  dayLightAngle     = 50f;
    [SerializeField] private Color  dayAmbientColor   = new Color(0.5f,  0.6f,  0.7f);
    [SerializeField] private Color  dayFogColor       = new Color(0.7f,  0.8f,  0.9f);
    [SerializeField] private float  dayFogDensity     = 0.005f;

    [Header("Night Settings")]
    [SerializeField] private Color  nightLightColor     = new Color(0.3f,  0.4f,  0.7f);
    [SerializeField] private float  nightLightIntensity = 0.15f;
    [SerializeField] private float  nightLightAngle     = -30f;
    [SerializeField] private Color  nightAmbientColor   = new Color(0.05f, 0.05f, 0.12f);
    [SerializeField] private Color  nightFogColor       = new Color(0.02f, 0.02f, 0.08f);
    [SerializeField] private float  nightFogDensity     = 0.02f;

    [Header("Ambience Audio")]
    [SerializeField] private AudioSource ambienceSource;
    [SerializeField] private AudioClip   dayClip;
    [SerializeField] private AudioClip   nightClip;
    [SerializeField] private float       maxAmbienceVolume = 1f;
    [SerializeField] private float       audioFadeSpeed    = 1f;

    [Header("Transition")]
    [SerializeField] private float transitionSpeed = 1.5f;

    private bool  isNight    = false;
    private float blendT     = 0f;    // 0 = day, 1 = night
    private float audioBlend = 0f;    // mirrors blendT for audio crossfade

    void Awake() => Instance = this;

    void Start()
    {
        // Start playing day clip immediately
        if (ambienceSource != null && dayClip != null)
        {
            ambienceSource.clip   = dayClip;
            ambienceSource.volume = maxAmbienceVolume;
            ambienceSource.loop   = true;
            ambienceSource.Play();
        }
    }

    void Update()
    {
        float target = isNight ? 1f : 0f;
        blendT = Mathf.MoveTowards(blendT, target, Time.deltaTime * transitionSpeed);
        ApplyBlend(blendT);
        UpdateAudio();
    }

    void ApplyBlend(float t)
    {
        if (directionalLight != null)
        {
            directionalLight.color     = Color.Lerp(dayLightColor,      nightLightColor,     t);
            directionalLight.intensity = Mathf.Lerp(dayLightIntensity,  nightLightIntensity, t);

            Vector3 rot = directionalLight.transform.eulerAngles;
            rot.x = Mathf.LerpAngle(dayLightAngle, nightLightAngle, t);
            directionalLight.transform.eulerAngles = rot;
        }

        RenderSettings.ambientLight = Color.Lerp(dayAmbientColor, nightAmbientColor, t);
        RenderSettings.fogColor     = Color.Lerp(dayFogColor,     nightFogColor,     t);
        RenderSettings.fogDensity   = Mathf.Lerp(dayFogDensity,   nightFogDensity,   t);
    }

    void UpdateAudio()
    {
        if (ambienceSource == null) return;

        float target = isNight ? 1f : 0f;
        audioBlend = Mathf.MoveTowards(audioBlend, target, Time.deltaTime * audioFadeSpeed);

        // Crossfade: fade out current clip as blend reaches midpoint, swap clip, fade back in
        if (audioBlend < 0.5f)
        {
            // Day side
            if (ambienceSource.clip != dayClip && dayClip != null)
            {
                ambienceSource.clip = dayClip;
                ambienceSource.Play();
            }
            ambienceSource.volume = Mathf.Lerp(maxAmbienceVolume, 0f, audioBlend * 2f);
            if (audioBlend <= 0f) ambienceSource.volume = maxAmbienceVolume;
        }
        else
        {
            // Night side
            if (ambienceSource.clip != nightClip && nightClip != null)
            {
                ambienceSource.clip = nightClip;
                ambienceSource.Play();
            }
            ambienceSource.volume = Mathf.Lerp(0f, maxAmbienceVolume, (audioBlend - 0.5f) * 2f);
        }
    }

    public void SetNight(bool night) => isNight = night;
    public bool IsNight()            => isNight;
}
