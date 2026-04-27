using UnityEngine;

/// <summary>
/// Debug cheat menu — press F1 to toggle.
/// Draws its own IMGUI so no canvas setup needed.
/// Attach to any GameObject in the scene.
/// </summary>
public class CheatMenu : MonoBehaviour
{
    [Header("Toggle Key")]
    [SerializeField] private KeyCode toggleKey = KeyCode.F1;

    [Header("Grant Amounts")]
    [SerializeField] private int grantMoneyAmount  = 50;
    [SerializeField] private int grantTicketAmount = 1;
    [SerializeField] private int grantMarkAmount   = 1;
    [SerializeField] private int grantRerollAmount = 1;

    private DiceSystem     diceSystem;
    private BettingManager bettingManager;
    private LevelManager   levelManager;
    private CharmShop      charmShop;

    private bool menuOpen = false;

    private readonly string[] symbolNames = { "Shrimp", "Crab", "Fish", "Rooster", "Gourd", "Tiger" };
    private readonly DiceSystem.Symbol[] symbols =
    {
        DiceSystem.Symbol.Shrimp, DiceSystem.Symbol.Crab,   DiceSystem.Symbol.Fish,
        DiceSystem.Symbol.Rooster, DiceSystem.Symbol.Gourd, DiceSystem.Symbol.Tiger
    };

    private int[] dieChoice = { 0, 0, 0 };

    void Start()
    {
        diceSystem     = FindObjectOfType<DiceSystem>();
        bettingManager = FindObjectOfType<BettingManager>();
        levelManager   = FindObjectOfType<LevelManager>();
        charmShop      = FindObjectOfType<CharmShop>();
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleKey))
            menuOpen = !menuOpen;
    }

    void OnGUI()
    {
        if (!menuOpen) return;

        GUI.color = new Color(0f, 0f, 0f, 0.88f);
        GUI.DrawTexture(new Rect(10, 10, 310, 580), Texture2D.whiteTexture);
        GUI.color = Color.white;

        GUILayout.BeginArea(new Rect(20, 20, 290, 560));

        // ── Title ──
        GUIStyle title = new GUIStyle(GUI.skin.label)
        {
            fontSize = 16, fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(1f, 0.85f, 0.2f) }
        };
        GUIStyle header = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
        GUIStyle hint   = new GUIStyle(GUI.skin.label)
        {
            fontSize = 10,
            normal   = { textColor = Color.gray }
        };

        GUILayout.Label("CHEAT MENU  [F1]", title);
        GUILayout.Space(4);

        // ── Forced roll status ──
        bool forced = diceSystem != null && diceSystem.IsForcedRollEnabled();
        GUIStyle status = new GUIStyle(GUI.skin.label)
        {
            normal = { textColor = forced ? new Color(0.3f, 1f, 0.3f) : new Color(1f, 0.4f, 0.4f) }
        };
        GUILayout.Label(forced ? "● Forced Roll: ON" : "● Forced Roll: OFF", status);
        GUILayout.Space(6);

        // ── Dice picker ──
        GUILayout.Label("Dice Force:", header);
        for (int i = 0; i < 3; i++)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Die {i + 1}:", GUILayout.Width(45));
            if (GUILayout.Button("◄", GUILayout.Width(28)))
                dieChoice[i] = (dieChoice[i] + symbols.Length - 1) % symbols.Length;
            GUILayout.Label(symbolNames[dieChoice[i]], GUILayout.Width(68));
            if (GUILayout.Button("►", GUILayout.Width(28)))
                dieChoice[i] = (dieChoice[i] + 1) % symbols.Length;
            GUILayout.EndHorizontal();
        }

        GUILayout.Space(4);
        GUILayout.Label("Presets:", header);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("All Same"))  dieChoice[1] = dieChoice[2] = dieChoice[0];
        if (GUILayout.Button("All Shrimp")) { dieChoice[0] = dieChoice[1] = dieChoice[2] = 0; }
        if (GUILayout.Button("All Diff"))  { dieChoice[0] = 0; dieChoice[1] = 1; dieChoice[2] = 2; }
        GUILayout.EndHorizontal();

        GUILayout.Space(4);
        GUILayout.BeginHorizontal();
        GUI.backgroundColor = new Color(0.3f, 1f, 0.3f);
        if (GUILayout.Button("Apply Force"))
            diceSystem?.SetForcedRoll(symbols[dieChoice[0]], symbols[dieChoice[1]], symbols[dieChoice[2]]);
        GUI.backgroundColor = new Color(1f, 0.4f, 0.4f);
        if (GUILayout.Button("Clear Force"))
            diceSystem?.ClearForcedRoll();
        GUI.backgroundColor = Color.white;
        GUILayout.EndHorizontal();
        GUILayout.Label("Applies to next roll only.", hint);

        GUILayout.Space(10);

        // ── Money ──
        GUILayout.Label("Money:", header);
        GUILayout.BeginHorizontal();
        GUI.backgroundColor = new Color(1f, 0.85f, 0.2f);
        if (GUILayout.Button($"+${grantMoneyAmount}"))       bettingManager?.AddMoney(grantMoneyAmount);
        if (GUILayout.Button($"+${grantMoneyAmount * 5}"))   bettingManager?.AddMoney(grantMoneyAmount * 5);
        if (GUILayout.Button($"+${grantMoneyAmount * 10}"))  bettingManager?.AddMoney(grantMoneyAmount * 10);
        GUI.backgroundColor = new Color(1f, 0.4f, 0.4f);
        if (GUILayout.Button("Reset $0")) bettingManager?.ResetMoney(0);
        GUI.backgroundColor = Color.white;
        GUILayout.EndHorizontal();

        GUILayout.Space(10);

        // ── Tickets ──
        int tickets = levelManager != null ? levelManager.GetTickets() : 0;
        GUILayout.Label($"Tickets:  (have {tickets})", header);
        GUILayout.BeginHorizontal();
        GUI.backgroundColor = new Color(0.4f, 0.8f, 1f);
        if (GUILayout.Button($"+{grantTicketAmount}"))
            levelManager?.AddTickets(grantTicketAmount);
        if (GUILayout.Button($"+{grantTicketAmount * 5}"))
            levelManager?.AddTickets(grantTicketAmount * 5);
        if (GUILayout.Button($"+{grantTicketAmount * 10}"))
            levelManager?.AddTickets(grantTicketAmount * 10);
        GUI.backgroundColor = Color.white;
        GUILayout.EndHorizontal();

        GUILayout.Space(10);

        // ── Markers ──
        int maxMarks = bettingManager != null ? bettingManager.GetMaxMarks() : 0;
        GUILayout.Label($"Max Markers:  (have {maxMarks})", header);
        GUILayout.BeginHorizontal();
        GUI.backgroundColor = new Color(0.8f, 0.5f, 1f);
        if (GUILayout.Button($"+{grantMarkAmount}"))
            bettingManager?.AddMaxMarks(grantMarkAmount);
        if (GUILayout.Button($"+{grantMarkAmount * 3}"))
            bettingManager?.AddMaxMarks(grantMarkAmount * 3);
        GUI.backgroundColor = new Color(1f, 0.4f, 0.4f);
        if (GUILayout.Button("Reset 3"))
            bettingManager?.SetMaxMarks(3);
        GUI.backgroundColor = Color.white;
        GUILayout.EndHorizontal();

        GUILayout.Space(10);

        // ── Rerolls ──
        int rerolls = charmShop != null ? charmShop.GetRerollsRemaining() : 0;
        GUILayout.Label($"Shop Rerolls:  (have {rerolls})", header);
        GUILayout.BeginHorizontal();
        GUI.backgroundColor = new Color(0.4f, 1f, 0.7f);
        if (GUILayout.Button($"+{grantRerollAmount}"))
            charmShop?.AddRerolls(grantRerollAmount);
        if (GUILayout.Button($"+{grantRerollAmount * 3}"))
            charmShop?.AddRerolls(grantRerollAmount * 3);
        if (GUILayout.Button("Reroll Shop"))
            charmShop?.Refresh();
        GUI.backgroundColor = Color.white;
        GUILayout.EndHorizontal();

        GUILayout.EndArea();
    }
}
