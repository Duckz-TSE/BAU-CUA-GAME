using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine.UI;

public class DealerManager : MonoBehaviour
{
    [Header("Bowl")]
    [SerializeField] private BowlAnimator bowlAnim;

    [Header("Dice Visuals")]
    [SerializeField] private DiceVisualController diceVisuals;

    [Header("Juice Effects")]
    [SerializeField] private DiceJuiceEffects juiceEffects;

    [Header("Dealer Dialogue UI")]
    [SerializeField] private GameObject dealerDialogueUI;
    [SerializeField] private TextMeshProUGUI dealerDialogueText;
    [SerializeField] private Button primaryButton;
    [SerializeField] private TextMeshProUGUI primaryButtonText;
    [SerializeField] private Button secondaryButton;
    [SerializeField] private TextMeshProUGUI secondaryButtonText;

    [Header("Dice Results Text")]
    [SerializeField] private TextMeshProUGUI diceResultsText;

    [Header("Timing")]
    [SerializeField] private float bowlShakeDuration    = 2f;
    [SerializeField] private float cameraPanDuration    = 1f;
    [SerializeField] private float resultDisplayDuration = 1.5f;

    [Header("Buy Turns")]
    [SerializeField] private int buyTurnsCost     = 15;
    [SerializeField] private int buyTurnsAmount   = 3;
    [SerializeField] private int maxBuysPerLevel  = 1;

    [Header("Audio Timing")]
    [SerializeField] private float bowlShakeAudioDelay = 0f;
    [SerializeField] private int   bowlShakeLoops      = 2;

    [Header("HUD")]
    [SerializeField] private GameObject crosshair;

    private BettingManager   bettingManager;
    private LevelManager     levelManager;
    private PlayerController playerController;
    private DiceSystem       diceSystem;
    private MoneyEffectUI    moneyEffectUI;

    private int  buttonChoice;
    private bool revealPressed;
    private int  turnsBoughtThisLevel;
    private bool gameStarted = false;
    private Coroutine dealerCoroutine;
    private Coroutine shakeLoopCoroutine;

    void Start()
    {
        bettingManager   = FindObjectOfType<BettingManager>();
        levelManager     = FindObjectOfType<LevelManager>();
        playerController = FindObjectOfType<PlayerController>();
        diceSystem       = FindObjectOfType<DiceSystem>();
        moneyEffectUI    = FindObjectOfType<MoneyEffectUI>();

        if (dealerDialogueUI != null) dealerDialogueUI.SetActive(false);
        if (primaryButton    != null) primaryButton.onClick.AddListener(()   => buttonChoice = 1);
        if (secondaryButton  != null) secondaryButton.onClick.AddListener(() => buttonChoice = 2);
    }

    // ==================== ENTRY ====================

    public void BeginInteraction()
    {
        turnsBoughtThisLevel = 0;
        if (shakeLoopCoroutine != null) StopCoroutine(shakeLoopCoroutine);
        if (dealerCoroutine   != null) StopCoroutine(dealerCoroutine);
        bowlAnim.InstantReset();
        dealerCoroutine = StartCoroutine(DealerFlow());
    }

    public void OnRevealPressed()
    {
        revealPressed = true;
    }

    // ==================== MAIN FLOW ====================

    IEnumerator DealerFlow()
    {
        SetCursor(false);
        bool isReentry = gameStarted;

        if (!gameStarted)
        {
            // --- Greeting (first time only) ---
            ShowDialogue("Want to play?", "Play", "Walk Away");
            buttonChoice = 0;
            while (buttonChoice == 0) yield return null;
            HideDialogue();

            if (buttonChoice == 2)
            {
                playerController.UnlockFromTable();
                yield break;
            }

            // Skip-level prompt (available after a win)
            if (levelManager.CanSkipLevel())
            {
                int cur  = levelManager.GetCurrentLevel();
                int next = cur + 1;
                ShowDialogue($"Skip Level {cur} and jump straight to Level {next}?",
                             $"Skip to {next}", $"Play Level {cur}");
                buttonChoice = 0;
                while (buttonChoice == 0) yield return null;
                HideDialogue();

                if (buttonChoice == 1) levelManager.ApplySkipLevel();
            }

            gameStarted = true;
            levelManager.StartLevel();

            playerController.SetCameraPoint("table");
            yield return new WaitForSeconds(cameraPanDuration);
        }
        else
        {
            // --- Re-entry: skip greeting, clean up leftover state ---
            ResetForNextTurn();
            playerController.SetCameraPoint("table");
            yield return new WaitForSeconds(cameraPanDuration);
        }

        // --- Game loop ---
        bool skipShake = isReentry; // re-entry skips the first shake, goes straight to betting
        while (levelManager.IsLevelActive())
        {
            if (!skipShake)
            {
                SetCursor(true);
                shakeLoopCoroutine = StartCoroutine(PlayBowlShakeLoop());
                yield return StartCoroutine(bowlAnim.PlayShake(bowlShakeDuration));
            }
            skipShake = false;

            // Betting phase
            SetCursor(false);
            bettingManager.SetBettingActive(true);

            revealPressed = false;
            while (!revealPressed) yield return null;

            // Reveal
            SetCursor(true);
            AudioManager.Instance?.PlayBowlLift();
            yield return StartCoroutine(bowlAnim.PlayLidOpen());

            // Roll dice + calculate payout
            Dictionary<DiceSystem.Symbol, int> bets = bettingManager.GetCurrentBets();
            DiceSystem.Symbol[] results = diceSystem.RollDice();
            int payout = diceSystem.CalculatePayout(bets);

            // Apply pending multiplier from previous roll (e.g. Phoenix Feather)
            float pendingMult = diceSystem.ConsumePendingMultiplier();
            if (pendingMult != 1f) payout = Mathf.RoundToInt(payout * pendingMult);

            // Count total hits (marks × matching dice) for audio and juice tiers
            int totalHits = 0;
            int winningMarks = 0;
            var hitCounts = new Dictionary<DiceSystem.Symbol, int>();
            foreach (var s in results) { if (!hitCounts.ContainsKey(s)) hitCounts[s] = 0; hitCounts[s]++; }
            foreach (var kvp in bets)
            {
                if (kvp.Value <= 0) continue;
                int diceHits = hitCounts.ContainsKey(kvp.Key) ? hitCounts[kvp.Key] : 0;
                totalHits += kvp.Value * diceHits;
                if (diceHits > 0) winningMarks += kvp.Value;
            }

            // Show physical dice (charm flip plays here if triggered)
            if (diceVisuals != null)
            {
                AudioManager.Instance?.PlayDiceRoll();
                yield return StartCoroutine(diceVisuals.RevealDice(() =>
                {
                    if (diceResultsText != null)
                        diceResultsText.text = $"{results[0]} | {results[1]} | {results[2]}";
                }));
            }

            // Trigger: OnZeroPayout — sets next-roll multiplier (e.g. Phoenix Feather)
            if (payout <= 0) diceSystem.NotifyZeroPayout();

            if (payout <= 0)
            {
                AudioManager.Instance?.PlayLoseAllBets();
                if (juiceEffects != null)
                    yield return StartCoroutine(juiceEffects.PlayNoMatchEffect());
            }

            // Trigger: OnPerfectRoll (e.g. Trophy) — bonus payout when all markers hit all 3 dice
            int totalMarksPlaced = 0;
            foreach (var kvp in bets) if (kvp.Value > 0) totalMarksPlaced += kvp.Value;
            bool isPerfect = totalMarksPlaced > 0 && totalHits >= totalMarksPlaced * 3;
            int perfectBonus = diceSystem.FirePerfectRollCharms(isPerfect);
            if (perfectBonus > 0) payout += perfectBonus;

            // Trigger: OnChance (e.g. Wishbone) — random chance for bonus turns
            int chanceTurns = diceSystem.FireChanceCharms();
            if (chanceTurns > 0) levelManager.AddTurns(chanceTurns);

            // Payout modifier charms (Mirror, Crown, Candle, Magnet, etc.)
            diceSystem.NotifyRollResult(payout > 0);
            int charmPayoutBonus = diceSystem.CalculateCharmBonusPayout(bets, results, payout, winningMarks);
            if (charmPayoutBonus > 0) payout += charmPayoutBonus;

            // Juice effects (floating $, screen shake, dice highlight, combo text, cell pulse)
            if (juiceEffects != null && payout > 0)
                yield return StartCoroutine(juiceEffects.PlayWinEffects(bets, results, payout));

            // Apply money + show effects
            bettingManager.AddMoney(payout);
            if (moneyEffectUI != null)
                moneyEffectUI.Show(payout);

            yield return new WaitForSeconds(resultDisplayDuration);

            // --- Win check ---
            if (bettingManager.GetCurrentMoney() >= levelManager.GetTargetMoney())
            {
                bettingManager.SetBettingActive(false);
                bettingManager.ResetMarks();
                ResetAllBettingButtons();
                AudioManager.Instance?.PlayWinRound();
                yield return StartCoroutine(DealerEndDialogue("Congratulations! You hit the target!"));
                gameStarted = false;
                levelManager.CheckLevelComplete();
                yield break;
            }

            // --- Use turn ---
            levelManager.UseTurn();

            // Trigger: OnLastTurn (e.g. Boots) — fires when turns hit 0
            if (levelManager.GetTurnsRemaining() == 0)
            {
                int lastTurnBonus = diceSystem.FireLastTurnCharms();
                if (lastTurnBonus > 0) levelManager.AddTurns(lastTurnBonus);
            }

            if (!levelManager.IsLevelActive())
            {
                bettingManager.SetBettingActive(false);

                if (turnsBoughtThisLevel < maxBuysPerLevel && bettingManager.GetCurrentMoney() >= buyTurnsCost)
                {
                    playerController.SetCameraPoint("dealer");
                    yield return new WaitForSeconds(cameraPanDuration);

                    SetCursor(false);
                    ShowDialogue($"Out of turns! Buy {buyTurnsAmount} more for ${buyTurnsCost}?",
                                 $"Buy (${buyTurnsCost})", "Leave");
                    buttonChoice = 0;
                    while (buttonChoice == 0) yield return null;
                    HideDialogue();

                    if (buttonChoice == 1)
                    {
                        bettingManager.AddMoney(-buyTurnsCost);
                        levelManager.AddTurns(buyTurnsAmount);
                        turnsBoughtThisLevel++;

                        playerController.SetCameraPoint("table");
                        yield return new WaitForSeconds(cameraPanDuration);

                        ResetForNextTurn();
                        continue;
                    }
                    else
                    {
                        yield return StartCoroutine(DealerEndDialogue("Better luck next time!"));
                        AudioManager.Instance?.PlayLoseRound();
                        gameStarted = false;
                        levelManager.CheckLevelComplete();
                        yield break;
                    }
                }
                else
                {
                    yield return StartCoroutine(DealerEndDialogue("Out of turns! Better luck next time."));
                    AudioManager.Instance?.PlayLoseRound();
                    gameStarted = false;
                    levelManager.CheckLevelComplete();
                    yield break;
                }
            }

            // --- Reset for next turn ---
            ResetForNextTurn();
        }
    }

    IEnumerator DealerEndDialogue(string message)
    {
        playerController.SetCameraPoint("dealer");
        yield return new WaitForSeconds(cameraPanDuration);

        SetCursor(false);
        ShowDialogue(message, "Continue", null);
        buttonChoice = 0;
        while (buttonChoice == 0) yield return null;
        HideDialogue();
    }

    // ==================== HELPERS ====================

    IEnumerator PlayBowlShakeLoop()
    {
        if (bowlShakeAudioDelay > 0f) yield return new WaitForSeconds(bowlShakeAudioDelay);
        float interval = (bowlShakeDuration - bowlShakeAudioDelay) / Mathf.Max(1, bowlShakeLoops);
        for (int i = 0; i < bowlShakeLoops; i++)
        {
            AudioManager.Instance?.PlayBowlShake();
            if (i < bowlShakeLoops - 1)
                yield return new WaitForSeconds(interval);
        }
    }

    void ResetForNextTurn()
    {
        bettingManager.ResetMarks();
        ResetAllBettingButtons();
        bettingManager.SetBettingActive(false);

        if (diceResultsText != null) diceResultsText.text = "";
        if (diceVisuals != null) diceVisuals.HideDice();
        bowlAnim.InstantReset();
    }

    void ResetAllBettingButtons()
    {
        BettingButton[] buttons = FindObjectsOfType<BettingButton>();
        foreach (BettingButton btn in buttons) btn.ResetVisual();
    }

    void ShowDialogue(string text, string primaryText, string secondaryText)
    {
        if (dealerDialogueUI   != null) dealerDialogueUI.SetActive(true);
        if (dealerDialogueText != null) dealerDialogueText.text = text;

        if (primaryButton != null)
        {
            primaryButton.gameObject.SetActive(true);
            if (primaryButtonText != null) primaryButtonText.text = primaryText;
        }

        if (secondaryButton != null)
        {
            bool showSecondary = secondaryText != null;
            secondaryButton.gameObject.SetActive(showSecondary);
            if (secondaryButtonText != null && showSecondary)
                secondaryButtonText.text = secondaryText;
        }
    }

    void HideDialogue()
    {
        if (dealerDialogueUI != null) dealerDialogueUI.SetActive(false);
    }

    void SetCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible   = !locked;
        if (crosshair != null) crosshair.SetActive(locked);
    }
}
