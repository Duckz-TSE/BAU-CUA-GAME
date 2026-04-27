using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using TMPro;

public class DiceJuiceEffects : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private DiceVisualController diceVisuals;
    [SerializeField] private Camera shakeCamera;
    [SerializeField] private TextMeshProUGUI comboText;
    [SerializeField] private TextMeshProUGUI totalWinText;

    [Header("Payout Per Match")]
    [Tooltip("Should match DiceSystem.payoutPerMatch (default $10)")]
    [SerializeField] private int payoutPerMatch = 10;

    [Header("Sequential Reveal")]
    [Tooltip("Pause between each symbol's reveal")]
    [SerializeField] private float delayBetweenSymbols = 0.65f;
    [Tooltip("Delay between each mark popup within the same symbol")]
    [SerializeField] private float markPopupDelay = 0.18f;
    [Tooltip("How long the total counter counts up per mark")]
    [SerializeField] private float countUpDuration = 0.25f;

    [Header("Per-Mark Popup Sound")]
    [Tooltip("Dedicated AudioSource for popup so pitch doesn't bleed into other SFX")]
    [SerializeField] private AudioSource popupAudioSource;
    [SerializeField] private AudioClip   popupClip;
    [SerializeField] private float popupPitchStart = 0.85f;
    [SerializeField] private float popupPitchStep  = 0.15f;
    [SerializeField] private float popupPitchMax   = 2.0f;

    [Header("Button Burst Particles (per mark popup)")]
    [SerializeField] private int   burstParticleCount   = 8;
    [SerializeField] private Color burstParticleColor   = new Color(0.3f, 1f, 0.3f);
    [SerializeField] private float burstParticleSize    = 0.03f;
    [SerializeField] private float burstParticleSpeed   = 1.5f;
    [SerializeField] private float burstParticleLifetime = 0.5f;

    [Header("Floating Text Per Symbol")]
    [SerializeField] private Color floatingTextColor = new Color(0.3f, 1f, 0.3f);
    [SerializeField] private float floatTextSize = 0.4f;
    [SerializeField] private float floatRiseHeight = 0.5f;
    [SerializeField] private float floatDuration = 1.2f;
    [SerializeField] private float floatStartHeight = 0.3f;

    [Header("Screen Shake")]
    [SerializeField] private float shakeIntensity = 0.05f;
    [SerializeField] private float shakeDuration = 0.25f;

    [Header("Impact Particles")]
    [SerializeField] private int particleCount = 10;
    [SerializeField] private Color particleColor = new Color(1f, 0.85f, 0.2f);
    [SerializeField] private float particleSize = 0.04f;
    [SerializeField] private float particleLifetime = 0.6f;
    [SerializeField] private float particleSpeed = 2f;

    [Header("Dice Highlight")]
    [SerializeField] private Color diceHighlightColor = new Color(1f, 0.9f, 0.3f);
    [SerializeField] private float diceHighlightDuration = 1.5f;
    [SerializeField] private float diceHighlightPulses = 3f;

    [Header("Winning Cell Pulse")]
    [SerializeField] private Color cellPulseColor = new Color(0.3f, 1f, 0.3f);
    [SerializeField] private float cellPulseDuration = 1.2f;

    [Header("Tiered Combo Text Thresholds (total hit count = marks × matching dice)")]
    [Tooltip("1 mark on 1 die = 1 hit. 3 marks on 3 dice = 9 hits.")]
    [SerializeField] private int niceMinHits    = 1;
    [SerializeField] private int sweetMinHits   = 2;
    [SerializeField] private int amazingMinHits = 4;
    [SerializeField] private int jackpotMinHits = 7;

    [Header("Combo Text Animation")]
    [SerializeField] private float comboTextDuration = 1.6f;
    [SerializeField] private float comboTextStartScale = 0.1f;
    [SerializeField] private float comboTextEndScale = 1.5f;

    private BettingButton[] cachedButtons;
    private Vector3 cameraOriginalLocalPos;
    private bool cameraPosCached;

    void Start()
    {
        if (comboText != null) comboText.gameObject.SetActive(false);
        if (totalWinText != null) totalWinText.gameObject.SetActive(false);
    }

    public IEnumerator PlayWinEffects(
        Dictionary<DiceSystem.Symbol, int> bets,
        DiceSystem.Symbol[] results,
        int totalPayout)
    {
        if (totalPayout <= 0) yield break;

        Transform[] dice = diceVisuals != null ? diceVisuals.GetDice() : null;
        if (dice == null) yield break;

        // Count dice per symbol and record which dice indices matched each symbol
        Dictionary<DiceSystem.Symbol, int> hitCounts = new Dictionary<DiceSystem.Symbol, int>();
        Dictionary<DiceSystem.Symbol, List<int>> dicePerSymbol = new Dictionary<DiceSystem.Symbol, List<int>>();
        for (int i = 0; i < results.Length; i++)
        {
            DiceSystem.Symbol s = results[i];
            if (!hitCounts.ContainsKey(s))
            {
                hitCounts[s] = 0;
                dicePerSymbol[s] = new List<int>();
            }
            hitCounts[s]++;
            dicePerSymbol[s].Add(i);
        }

        // Cache buttons
        if (cachedButtons == null || cachedButtons.Length == 0)
            cachedButtons = FindObjectsOfType<BettingButton>(true);

        // Build ordered list of winning entries
        var winners = new List<(DiceSystem.Symbol sym, int marks, int perMarkWin, BettingButton btn)>();
        int totalHits         = 0;
        int totalWinningMarks = 0;
        foreach (var kvp in bets)
        {
            DiceSystem.Symbol sym = kvp.Key;
            int marks = kvp.Value;
            if (marks <= 0) continue;
            if (!hitCounts.ContainsKey(sym) || hitCounts[sym] <= 0) continue;

            int diceHits   = hitCounts[sym];
            int perMarkWin = diceHits * payoutPerMatch;
            totalHits         += marks * diceHits;
            totalWinningMarks += marks;

            BettingButton matchBtn = null;
            foreach (BettingButton b in cachedButtons)
                if (b.GetSymbol() == sym) { matchBtn = b; break; }

            winners.Add((sym, marks, perMarkWin, matchBtn));
        }

        if (winners.Count == 0) yield break;

        Color tierColor = GetTierColor(totalHits);

        // Show total counter starting at $0
        if (totalWinText != null)
        {
            totalWinText.gameObject.SetActive(true);
            totalWinText.color = tierColor;
            totalWinText.text = "+$0";
            totalWinText.transform.localScale = Vector3.one * 0.1f;
            StartCoroutine(PopInScale(totalWinText.transform, 0.2f));
        }

        yield return new WaitForSeconds(0.3f);

        int runningTotal = 0;
        int globalMarkIndex = 0;

        // Reveal each winning symbol one by one
        foreach (var w in winners)
        {
            // Particles + highlight on the matching dice (all at once when symbol is revealed)
            if (dicePerSymbol.ContainsKey(w.sym))
            {
                foreach (int idx in dicePerSymbol[w.sym])
                {
                    if (idx < dice.Length && dice[idx] != null)
                    {
                        SpawnImpactParticles(dice[idx].position);
                        StartCoroutine(HighlightDice(dice[idx]));
                    }
                }
            }

            Transform spawn = w.btn?.GetMarkSpawnPoint();

            // One popup per mark, rising pitch
            for (int m = 0; m < w.marks; m++)
            {
                if (spawn != null)
                {
                    SpawnFloatingText(spawn.position, $"+${w.perMarkWin}");
                    SpawnButtonBurst(spawn.position);
                }

                PlayPopupSound(globalMarkIndex);
                globalMarkIndex++;

                int from = runningTotal;
                runningTotal += w.perMarkWin;
                yield return StartCoroutine(CountUpTotal(from, runningTotal, tierColor));

                yield return new WaitForSeconds(markPopupDelay);
            }

            // Pulse the betting cell after all marks for this symbol revealed
            w.btn?.PlayWinPulse(cellPulseColor, 3, cellPulseDuration);
        }

        // All symbols revealed — shake + combo text
        if (shakeCamera != null)
            StartCoroutine(ShakeCamera());

        AudioManager.Instance?.PlayWinSound(totalHits, totalWinningMarks);
        ShowComboText(totalHits, totalWinningMarks);

        // Hold, then fade out the total
        yield return new WaitForSeconds(comboTextDuration * 0.7f);
        yield return StartCoroutine(FadeTotalOut(tierColor));
    }

    // ==================== TOTAL COUNTER ====================

    IEnumerator CountUpTotal(int from, int to, Color color)
    {
        if (totalWinText == null) yield break;

        float elapsed = 0f;
        while (elapsed < countUpDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / countUpDuration));
            totalWinText.text = $"+${Mathf.RoundToInt(Mathf.Lerp(from, to, t))}";
            yield return null;
        }
        totalWinText.text = $"+${to}";
    }

    IEnumerator PopInScale(Transform t, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float p = elapsed / duration;
            float s = p < 0.6f
                ? Mathf.Lerp(0.1f, 1.3f, p / 0.6f)
                : Mathf.Lerp(1.3f, 1f, (p - 0.6f) / 0.4f);
            t.localScale = Vector3.one * s;
            yield return null;
        }
        t.localScale = Vector3.one;
    }

    IEnumerator FadeTotalOut(Color color)
    {
        if (totalWinText == null) yield break;
        float elapsed = 0f;
        float fadeDur = 0.5f;
        while (elapsed < fadeDur)
        {
            elapsed += Time.deltaTime;
            float a = 1f - Mathf.Clamp01(elapsed / fadeDur);
            totalWinText.color = new Color(color.r, color.g, color.b, a);
            yield return null;
        }
        totalWinText.gameObject.SetActive(false);
        totalWinText.color = color;
    }

    Color GetTierColor(int hits)
    {
        if (hits >= jackpotMinHits) return new Color(1f, 0.2f, 0.2f);
        if (hits >= amazingMinHits) return new Color(1f, 0.55f, 0.1f);
        if (hits >= sweetMinHits)   return new Color(1f, 0.85f, 0.2f);
        return floatingTextColor;
    }

    // ==================== FLOATING +$X TEXT ====================

    void SpawnFloatingText(Vector3 worldPos, string text)
    {
        GameObject go = new GameObject("FloatingPayout");
        go.transform.position = worldPos + Vector3.up * floatStartHeight;

        TextMeshPro tmp = go.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = 6;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = floatingTextColor;
        tmp.fontStyle = FontStyles.Bold;

        go.transform.localScale = Vector3.one * floatTextSize;

        StartCoroutine(AnimateFloatingText(go.transform, tmp));
    }

    IEnumerator AnimateFloatingText(Transform t, TextMeshPro tmp)
    {
        Vector3 startPos = t.position;
        Vector3 startScale = t.localScale;
        Color startColor = tmp.color;
        float elapsed = 0f;

        while (elapsed < floatDuration)
        {
            elapsed += Time.deltaTime;
            float p = elapsed / floatDuration;

            t.position = startPos + Vector3.up * (floatRiseHeight * p);

            float scale;
            if (p < 0.15f)
                scale = Mathf.Lerp(0f, 1.3f, p / 0.15f);
            else if (p < 0.3f)
                scale = Mathf.Lerp(1.3f, 1f, (p - 0.15f) / 0.15f);
            else
                scale = Mathf.Lerp(1f, 1.4f, (p - 0.3f) / 0.7f);
            t.localScale = startScale * scale;

            if (p > 0.6f)
            {
                float a = 1f - (p - 0.6f) / 0.4f;
                tmp.color = new Color(startColor.r, startColor.g, startColor.b, a);
            }

            if (shakeCamera != null)
                t.rotation = Quaternion.LookRotation(t.position - shakeCamera.transform.position);

            yield return null;
        }

        Destroy(t.gameObject);
    }

    // ==================== SCREEN SHAKE ====================

    IEnumerator ShakeCamera()
    {
        if (!cameraPosCached)
        {
            cameraOriginalLocalPos = shakeCamera.transform.localPosition;
            cameraPosCached = true;
        }

        Vector3 basePos = shakeCamera.transform.localPosition;
        float elapsed = 0f;

        while (elapsed < shakeDuration)
        {
            elapsed += Time.deltaTime;
            float decay = 1f - (elapsed / shakeDuration);
            Vector3 offset = Random.insideUnitSphere * shakeIntensity * decay;
            offset.z = 0f;
            shakeCamera.transform.localPosition = basePos + offset;
            yield return null;
        }

        shakeCamera.transform.localPosition = basePos;
    }

    // ==================== IMPACT PARTICLES ====================

    void SpawnImpactParticles(Vector3 worldPos)
    {
        for (int i = 0; i < particleCount; i++)
        {
            GameObject p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            p.name = "ImpactParticle";
            Destroy(p.GetComponent<Collider>());
            p.transform.position = worldPos + Vector3.up * 0.1f;
            p.transform.localScale = Vector3.one * particleSize;

            Renderer r = p.GetComponent<Renderer>();
            r.material.color = particleColor;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;

            Vector3 dir = Random.onUnitSphere;
            dir.y = Mathf.Abs(dir.y) * 1.5f;
            StartCoroutine(AnimateParticle(p.transform, dir.normalized * particleSpeed,
                particleLifetime, particleSize, useGravity: true));
        }
    }

    // ==================== DICE HIGHLIGHT ====================

    IEnumerator HighlightDice(Transform die)
    {
        Renderer[] renderers = die.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) yield break;

        Dictionary<Material, Color> originals = new Dictionary<Material, Color>();
        foreach (Renderer r in renderers)
        {
            foreach (Material m in r.materials)
            {
                if (m.HasProperty("_Color") && !originals.ContainsKey(m))
                    originals[m] = m.color;
            }
        }

        float elapsed = 0f;
        while (elapsed < diceHighlightDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / diceHighlightDuration;
            float pulse = Mathf.Abs(Mathf.Sin(t * Mathf.PI * diceHighlightPulses)) * (1f - t);

            foreach (var kvp in originals)
                kvp.Key.color = Color.Lerp(kvp.Value, diceHighlightColor, pulse);

            yield return null;
        }

        foreach (var kvp in originals)
            kvp.Key.color = kvp.Value;
    }

    // ==================== POPUP SOUND ====================

    void PlayPopupSound(int markIndex)
    {
        if (popupAudioSource == null || popupClip == null) return;
        float pitch = Mathf.Min(popupPitchStart + markIndex * popupPitchStep, popupPitchMax);
        popupAudioSource.pitch = pitch;
        popupAudioSource.PlayOneShot(popupClip);
    }

    // ==================== BUTTON BURST PARTICLES ====================

    void SpawnButtonBurst(Vector3 worldPos)
    {
        for (int i = 0; i < burstParticleCount; i++)
        {
            GameObject p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            p.name = "BurstParticle";
            Destroy(p.GetComponent<Collider>());
            p.transform.position = worldPos;
            p.transform.localScale = Vector3.one * burstParticleSize;

            Renderer r = p.GetComponent<Renderer>();
            r.material.color = burstParticleColor;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;

            Vector3 dir = Random.insideUnitSphere.normalized;
            StartCoroutine(AnimateParticle(p.transform, dir * burstParticleSpeed,
                burstParticleLifetime, burstParticleSize));
        }
    }

    IEnumerator AnimateParticle(Transform t, Vector3 velocity, float lifetime, float startSize, bool useGravity = false)
    {
        float elapsed = 0f;

        while (elapsed < lifetime && t != null)
        {
            elapsed += Time.deltaTime;
            float p = elapsed / lifetime;
            if (useGravity) velocity += Vector3.down * 6f * Time.deltaTime;
            t.position += velocity * Time.deltaTime;
            t.localScale = Vector3.one * (startSize * (1f - p));
            yield return null;
        }

        if (t != null) Destroy(t.gameObject);
    }

    // ==================== NO MATCH ====================

    public IEnumerator PlayNoMatchEffect()
    {
        if (comboText == null) yield break;

        Color red = new Color(1f, 0.2f, 0.2f);
        yield return StartCoroutine(AnimateComboText("No Match!", red, 1.1f));
    }

    // ==================== TIERED COMBO TEXT ====================

    void ShowComboText(int totalHits, int distinctWinningSymbols)
    {
        if (comboText == null) return;

        string label;
        Color  color;
        float  sizeMult;

        if (totalHits >= jackpotMinHits)
        {
            label = "JACKPOT!"; color = new Color(1f, 0.2f, 0.2f); sizeMult = 1.5f;
        }
        else if (totalHits >= amazingMinHits)
        {
            label = "AMAZING!"; color = new Color(1f, 0.55f, 0.1f); sizeMult = 1.3f;
        }
        else if (totalHits >= sweetMinHits)
        {
            label = "SWEET!"; color = new Color(1f, 0.85f, 0.2f); sizeMult = 1.15f;
        }
        else if (totalHits >= niceMinHits)
        {
            label = "NICE!"; color = floatingTextColor; sizeMult = 1.0f;
        }
        else
        {
            return;
        }

        if (distinctWinningSymbols >= 2)
            label = $"x{distinctWinningSymbols} COMBO\n" + label;

        StartCoroutine(AnimateComboText(label, color, sizeMult));
    }

    IEnumerator AnimateComboText(string text, Color color, float sizeMult)
    {
        comboText.gameObject.SetActive(true);
        comboText.text = text;
        comboText.color = color;

        Vector3 baseScale = Vector3.one * sizeMult;
        Transform t = comboText.transform;
        float elapsed = 0f;

        while (elapsed < comboTextDuration)
        {
            elapsed += Time.deltaTime;
            float p = elapsed / comboTextDuration;

            float scale;
            if (p < 0.12f)
                scale = Mathf.Lerp(comboTextStartScale, comboTextEndScale, p / 0.12f);
            else if (p < 0.25f)
                scale = Mathf.Lerp(comboTextEndScale, 1f, (p - 0.12f) / 0.13f);
            else
                scale = Mathf.Lerp(1f, 1.1f, (p - 0.25f) / 0.75f);

            t.localScale = baseScale * scale;

            if (p > 0.7f)
            {
                float a = 1f - (p - 0.7f) / 0.3f;
                comboText.color = new Color(color.r, color.g, color.b, a);
            }
            else
            {
                comboText.color = color;
            }

            yield return null;
        }

        comboText.gameObject.SetActive(false);
        comboText.color = color;
        t.localScale = baseScale;
    }
}
