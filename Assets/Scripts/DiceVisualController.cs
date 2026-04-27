using UnityEngine;
using System.Collections;

/// <summary>
/// Attach to GameManager.
/// Manages the 3 physical dice under the bowl.
/// Call RevealDice() after DiceSystem.RollDice() — reads results directly from DiceSystem.
///
/// Dice prefab face layout (verified against actual prefab):
///   Face_Shrimp  = top      (local +Y)  → die rotation Euler(0,    0,    0  )
///   Face_Gourd   = bottom   (local -Y)  → die rotation Euler(180,  0,    0  )
///   Face_Crab    = forward  (local -Z)  → die rotation Euler(90,   0,    0  )
///   Face_Fish    = backward (local +Z)  → die rotation Euler(-90,  0,    0  )
///   Face_Rooster = right    (local +X)  → die rotation Euler(0,    0,    90 )
///   Face_Tiger   = left     (local -X)  → die rotation Euler(0,    0,   -90 )
/// </summary>
public class DiceVisualController : MonoBehaviour
{
    [Header("Dice (children of Bowl, pre-placed)")]
    [SerializeField] private Transform die0;
    [SerializeField] private Transform die1;
    [SerializeField] private Transform die2;

    [Header("Charm Effect Timing")]
    [SerializeField] private float revealPause     = 0.15f;  // pause after snap before charm plays
    [SerializeField] private float pulseDuration   = 0.5f;   // how long the scale pulse lasts
    [SerializeField] private float flipDuration    = 0.5f;   // how long the face-flip Slerp takes

    private DiceSystem diceSystem;
    private Transform[] dice;

    void Start()
    {
        diceSystem = FindObjectOfType<DiceSystem>();
        dice = new Transform[] { die0, die1, die2 };
        HideDice();
    }

    // ==================== PUBLIC API ====================

    public void HideDice()
    {
        foreach (Transform die in dice)
            if (die != null) die.gameObject.SetActive(false);
    }

    public Transform[] GetDice() => dice;

    /// <summary>
    /// Show dice after the lid opens.
    /// Reads pre-charm and final results from DiceSystem.
    /// Charm-triggered dice pulse then flip to their final face.
    /// </summary>
    public IEnumerator RevealDice(System.Action onDiceVisible = null)
    {
        if (diceSystem == null) yield break;

        DiceSystem.Symbol[] finalResults  = diceSystem.GetCurrentRoll();
        DiceSystem.Symbol[] preCharmRolls = diceSystem.GetPreCharmRoll();
        bool[]              charmFlags    = diceSystem.GetCharmFlags();

        // Show all dice at their pre-charm face first
        for (int i = 0; i < dice.Length; i++)
        {
            if (dice[i] == null) continue;
            dice[i].gameObject.SetActive(true);
            dice[i].localRotation = GetRotationForSymbol(preCharmRolls[i]);
        }

        // Fire callback immediately so caller can show result text as dice appear
        onDiceVisible?.Invoke();

        yield return new WaitForSeconds(revealPause);

        // Resolve each die
        bool anyCharm = false;
        for (int i = 0; i < dice.Length; i++)
        {
            if (dice[i] == null) continue;

            if (i < charmFlags.Length && charmFlags[i])
            {
                // Charm activated — animate flip to final face
                anyCharm = true;
                StartCoroutine(PlayCharmFlip(dice[i], finalResults[i]));
            }
            else
            {
                // No charm — snap straight to final (same as preCharm)
                dice[i].localRotation = GetRotationForSymbol(finalResults[i]);
            }
        }

        // Wait long enough for any charm animations to finish
        if (anyCharm)
            yield return new WaitForSeconds(pulseDuration + flipDuration + 0.1f);
    }

    // ==================== CHARM ANIMATION ====================

    IEnumerator PlayCharmFlip(Transform die, DiceSystem.Symbol finalSymbol)
    {
        AudioManager.Instance?.PlayCharmFlip();
        // 1. Pulse scale to signal charm activated
        yield return StartCoroutine(PulseDie(die));

        // 2. Slerp the die to the correct face
        yield return StartCoroutine(FlipToFace(die, finalSymbol));
    }

    IEnumerator PulseDie(Transform die)
    {
        Vector3 originalScale = die.localScale;
        float elapsed = 0f;

        while (elapsed < pulseDuration)
        {
            // Two pulses over the duration
            float pulse = Mathf.Sin(elapsed / pulseDuration * Mathf.PI * 2f) * 0.3f;
            die.localScale = originalScale * (1f + pulse);
            elapsed += Time.deltaTime;
            yield return null;
        }

        die.localScale = originalScale;
    }

    IEnumerator FlipToFace(Transform die, DiceSystem.Symbol symbol)
    {
        Quaternion startRot  = die.localRotation;
        Quaternion targetRot = GetRotationForSymbol(symbol);
        float elapsed = 0f;

        while (elapsed < flipDuration)
        {
            elapsed += Time.deltaTime;
            float t = 1f - Mathf.Pow(1f - Mathf.Clamp01(elapsed / flipDuration), 2f); // ease out
            die.localRotation = Quaternion.Slerp(startRot, targetRot, t);
            yield return null;
        }

        die.localRotation = targetRot;
    }

    // ==================== FACE MAPPING ====================

    /// <summary>
    /// Returns the die rotation that puts the given symbol's face pointing upward.
    /// These rotations assume the face layout described in the header comment.
    /// If your prefab face positions differ, adjust the Euler values here.
    /// </summary>
    static Quaternion GetRotationForSymbol(DiceSystem.Symbol symbol)
    {
        switch (symbol)
        {
            case DiceSystem.Symbol.Shrimp:  return Quaternion.Euler(0,    0,    0);
            case DiceSystem.Symbol.Gourd:   return Quaternion.Euler(180,  0,    0);
            case DiceSystem.Symbol.Crab:    return Quaternion.Euler(90,   0,    0);
            case DiceSystem.Symbol.Fish:    return Quaternion.Euler(-90,  0,    0);
            case DiceSystem.Symbol.Rooster: return Quaternion.Euler(0,    0,   90);
            case DiceSystem.Symbol.Tiger:   return Quaternion.Euler(0,    0,  -90);
            default:                        return Quaternion.identity;
        }
    }
}
