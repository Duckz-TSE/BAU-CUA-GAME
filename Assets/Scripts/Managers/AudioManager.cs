using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource footstepSource; // looping source — set Loop ON in Inspector

    [Header("Volume")]
    [Range(0f, 1f)] [SerializeField] private float musicVolume = 1f;
    [Range(0f, 1f)] [SerializeField] private float sfxVolume   = 1f;

    [Header("Music")]
    [SerializeField] private AudioClip backgroundMusic;

    [Header("Player")]
    [SerializeField] private AudioClip footstepClip;    // full walk sequence
    [SerializeField] private AudioClip footstepRunClip; // full run sequence
    [SerializeField] private AudioClip jumpClip;

    [Header("Interaction")]
    [SerializeField] private AudioClip sitAtTableClip;
    [SerializeField] private AudioClip bottleClinkClip;

    [Header("Bowl")]
    [SerializeField] private AudioClip bowlShakeClip;
    [SerializeField] private AudioClip bowlLiftClip;

    [Header("Dice")]
    [SerializeField] private AudioClip diceRollClip;
    [SerializeField] private AudioClip charmFlipClip;

    [Header("Betting")]
    [SerializeField] private AudioClip markPlaceClip;
    [SerializeField] private AudioClip markRemoveClip;

    [Header("Win / Lose")]
    [SerializeField] private AudioClip smallWinClip;    // payout > 0, below big-win threshold
    [SerializeField] private AudioClip bigWinClip;      // AMAZING / JACKPOT tier ($70+)
    [SerializeField] private AudioClip winRoundClip;    // money hits target -> level win
    [SerializeField] private AudioClip loseRoundClip;   // turns exhausted -> level lose
    [SerializeField] private AudioClip loseAllBetsClip; // roll with zero payout

    [Header("UI")]
    [SerializeField] private AudioClip buttonClickClip;

    [Header("Bar")]
    [SerializeField] private AudioClip buyDrinkClip;
    [SerializeField] private AudioClip denyClip;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        if (sfxSource != null)
            sfxSource.volume = sfxVolume;

        if (footstepSource != null)
        {
            footstepSource.loop   = true;
            footstepSource.volume = sfxVolume;
        }

        if (musicSource == null) return;
        musicSource.clip   = backgroundMusic;
        musicSource.loop   = true;
        musicSource.volume = musicVolume;
        if (backgroundMusic != null)
            musicSource.Play();
    }

    // ── Player ───────────────────────────────────────────────────────────────
    // Call every Update from PlayerController, passing current movement state.
    public void UpdateFootsteps(bool isMoving, bool isSprinting, bool isGrounded)
    {
        if (footstepSource == null) return;

        if (isMoving && isGrounded)
        {
            AudioClip target = (isSprinting && footstepRunClip != null) ? footstepRunClip : footstepClip;
            if (footstepSource.clip != target)
            {
                footstepSource.clip = target;
                footstepSource.Play();
            }
            else if (!footstepSource.isPlaying)
                footstepSource.Play();
        }
        else
        {
            if (footstepSource.isPlaying)
                footstepSource.Stop();
        }
    }

    public void PlayJump() => Play(jumpClip);

    // ── Interaction ──────────────────────────────────────────────────────────
    public void PlaySitAtTable()    => Play(sitAtTableClip);
    public void PlayBottleClink()   => Play(bottleClinkClip);

    // ── Bowl ─────────────────────────────────────────────────────────────────
    public void PlayBowlShake()     => Play(bowlShakeClip);
    public void PlayBowlLift()      => Play(bowlLiftClip);

    // ── Dice ─────────────────────────────────────────────────────────────────
    public void PlayDiceRoll()      => Play(diceRollClip);
    public void PlayCharmFlip()     => Play(charmFlipClip);

    // ── Betting ──────────────────────────────────────────────────────────────
    public void PlayMarkPlace()     => Play(markPlaceClip);
    public void PlayMarkRemove()    => Play(markRemoveClip);

    // ── Win / Lose ────────────────────────────────────────────────────────────
    // bigWinClip plays only when every winning mark hit all 3 dice (perfect roll)
    public void PlayWinSound(int totalHits, int totalWinningMarks)
    {
        bool isPerfect = totalWinningMarks > 0 && totalHits >= totalWinningMarks * 3;
        Play(isPerfect ? bigWinClip : smallWinClip);
    }

    public void PlayWinRound()      => Play(winRoundClip);
    public void PlayLoseRound()     => Play(loseRoundClip);
    public void PlayLoseAllBets()   => Play(loseAllBetsClip);

    // ── Bar ───────────────────────────────────────────────────────────────────
    public void PlayButtonClick()   => Play(buttonClickClip);
    public void PlayBuyDrink()      => Play(buyDrinkClip);
    public void PlayDeny()          => Play(denyClip);

    // ── Internal ─────────────────────────────────────────────────────────────
    void Play(AudioClip clip)
    {
        if (clip != null && sfxSource != null)
            sfxSource.PlayOneShot(clip);
    }
}
