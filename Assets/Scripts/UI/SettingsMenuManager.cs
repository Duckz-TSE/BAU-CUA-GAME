using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;
using TMPro;

public class SettingsMenuManager : MonoBehaviour
{
    [Header("Tab Buttons")]
    [SerializeField] private Button audioTabButton;
    [SerializeField] private Button cameraTabButton;
    [SerializeField] private Button graphicsTabButton;

    [Header("Tab Panels")]
    [SerializeField] private GameObject audioPanel;
    [SerializeField] private GameObject cameraPanel;
    [SerializeField] private GameObject graphicsPanel;

    [Header("Audio Mixer")]
    [Tooltip("Optional. If set, sliders write to its exposed parameters.")]
    [SerializeField] private AudioMixer audioMixer;
    [SerializeField] private string masterParam = "MasterVol";
    [SerializeField] private string musicParam  = "MusicVol";
    [SerializeField] private string sfxParam    = "SFXVol";

    [Header("Audio Sliders (0-1)")]
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;

    [Header("Audio Slider Labels (optional)")]
    [SerializeField] private TextMeshProUGUI masterValueText;
    [SerializeField] private TextMeshProUGUI musicValueText;
    [SerializeField] private TextMeshProUGUI sfxValueText;

    [Header("Camera FOV")]
    [SerializeField] private Slider fovSlider;
    [SerializeField] private TextMeshProUGUI fovValueText;
    [SerializeField] private float minFOV = 60f;
    [SerializeField] private float maxFOV = 110f;
    [SerializeField] private float defaultFOV = 75f;

    [Header("Day / Night (inside Graphics panel)")]
    [SerializeField] private Button dayButton;
    [SerializeField] private Button nightButton;

    [Header("Tab Visual Feedback")]
    [SerializeField] private Color activeTabColor   = new Color(1f, 0.85f, 0.3f);
    [SerializeField] private Color inactiveTabColor = Color.white;

    private PlayerController playerController;

    void Start()
    {
        playerController = FindObjectOfType<PlayerController>();

        // Tab buttons
        if (audioTabButton    != null) audioTabButton.onClick.AddListener(ShowAudioTab);
        if (cameraTabButton   != null) cameraTabButton.onClick.AddListener(ShowCameraTab);
        if (graphicsTabButton != null) graphicsTabButton.onClick.AddListener(ShowGraphicsTab);

        // Audio sliders
        SetupSlider(masterSlider, OnMasterChanged);
        SetupSlider(musicSlider,  OnMusicChanged);
        SetupSlider(sfxSlider,    OnSFXChanged);

        // FOV slider
        if (fovSlider != null)
        {
            fovSlider.minValue = minFOV;
            fovSlider.maxValue = maxFOV;
            fovSlider.value    = defaultFOV;
            fovSlider.onValueChanged.AddListener(OnFOVChanged);
            OnFOVChanged(fovSlider.value);
        }

        // Day / Night buttons
        if (dayButton   != null) dayButton.onClick.AddListener(()   => { DayNightManager.Instance?.SetNight(false); UpdateDayNightButtons(); });
        if (nightButton != null) nightButton.onClick.AddListener(() => { DayNightManager.Instance?.SetNight(true);  UpdateDayNightButtons(); });
        UpdateDayNightButtons();

        // Default tab
        ShowAudioTab();
    }

    void SetupSlider(Slider s, UnityEngine.Events.UnityAction<float> callback)
    {
        if (s == null) return;
        s.minValue = 0.0001f;
        s.maxValue = 1f;
        s.value    = 1f;
        s.onValueChanged.AddListener(callback);
        callback(s.value);
    }

    // ==================== TABS ====================

    void ShowAudioTab()
    {
        SetPanels(true, false, false);
        UpdateTabColors(0);
    }

    void ShowCameraTab()
    {
        SetPanels(false, true, false);
        UpdateTabColors(1);
    }

    void ShowGraphicsTab()
    {
        SetPanels(false, false, true);
        UpdateTabColors(2);
    }

    void SetPanels(bool audio, bool camera, bool graphics)
    {
        if (audioPanel    != null) audioPanel.SetActive(audio);
        if (cameraPanel   != null) cameraPanel.SetActive(camera);
        if (graphicsPanel != null) graphicsPanel.SetActive(graphics);
    }

    void UpdateTabColors(int activeIndex)
    {
        SetTabColor(audioTabButton,    activeIndex == 0);
        SetTabColor(cameraTabButton,   activeIndex == 1);
        SetTabColor(graphicsTabButton, activeIndex == 2);
    }

    void SetTabColor(Button btn, bool active)
    {
        if (btn == null) return;
        ColorBlock cb        = btn.colors;
        cb.normalColor       = active ? activeTabColor : inactiveTabColor;
        cb.highlightedColor  = cb.normalColor * 1.2f;
        cb.selectedColor     = cb.normalColor;
        btn.colors           = cb;
    }

    // ==================== AUDIO ====================

    void OnMasterChanged(float v)
    {
        ApplyVolume(masterParam, v);
        if (audioMixer == null) AudioListener.volume = v;
        UpdateLabel(masterValueText, v);
    }

    void OnMusicChanged(float v)
    {
        ApplyVolume(musicParam, v);
        UpdateLabel(musicValueText, v);
    }

    void OnSFXChanged(float v)
    {
        ApplyVolume(sfxParam, v);
        UpdateLabel(sfxValueText, v);
    }

    void ApplyVolume(string param, float linearValue)
    {
        if (audioMixer == null || string.IsNullOrEmpty(param)) return;
        float dB = Mathf.Log10(Mathf.Clamp(linearValue, 0.0001f, 1f)) * 20f;
        audioMixer.SetFloat(param, dB);
    }

    void UpdateLabel(TextMeshProUGUI label, float v)
    {
        if (label != null) label.text = Mathf.RoundToInt(v * 100f) + "%";
    }

    // ==================== CAMERA ====================

    void OnFOVChanged(float v)
    {
        if (playerController != null) playerController.SetBaseFOV(v);
        if (fovValueText != null) fovValueText.text = Mathf.RoundToInt(v).ToString();
    }

    // ==================== GRAPHICS / DAY-NIGHT ====================

    void UpdateDayNightButtons()
    {
        if (DayNightManager.Instance == null) return;
        bool isNight = DayNightManager.Instance.IsNight();
        SetButtonActive(dayButton,   !isNight);
        SetButtonActive(nightButton,  isNight);
    }

    void SetButtonActive(Button btn, bool active)
    {
        if (btn == null) return;
        ColorBlock cb  = btn.colors;
        cb.normalColor = active ? activeTabColor : inactiveTabColor;
        btn.colors     = cb;
    }
}
