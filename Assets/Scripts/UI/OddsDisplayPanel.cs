using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class OddsDisplayPanel : MonoBehaviour
{
    [System.Serializable]
    public class SymbolRow
    {
        public TextMeshProUGUI symbolText;
        public TextMeshProUGUI payoutText;
        public TextMeshProUGUI chanceText;
    }

    [Header("Rows — one per symbol, top to bottom")]
    [SerializeField] private SymbolRow[] rows = new SymbolRow[6];

    private static readonly DiceSystem.Symbol[] SymbolOrder =
    {
        DiceSystem.Symbol.Shrimp,
        DiceSystem.Symbol.Crab,
        DiceSystem.Symbol.Fish,
        DiceSystem.Symbol.Rooster,
        DiceSystem.Symbol.Gourd,
        DiceSystem.Symbol.Tiger,
    };

    private static readonly Color ColorBoosted  = new Color(0.3f, 1f,   0.4f);  // green
    private static readonly Color ColorNormal   = Color.white;
    private static readonly Color ColorReduced  = new Color(1f,   0.5f, 0.5f);  // red

    // Fixed per-symbol colors matching the betting table animals
    private static readonly Dictionary<DiceSystem.Symbol, Color> SymbolColors =
        new Dictionary<DiceSystem.Symbol, Color>
        {
            { DiceSystem.Symbol.Shrimp,  new Color(1f,   0.35f, 0.65f) },  // pink/magenta
            { DiceSystem.Symbol.Crab,    new Color(1f,   0.5f,  0.1f)  },  // orange
            { DiceSystem.Symbol.Fish,    new Color(0.2f, 0.6f,  1f)    },  // blue
            { DiceSystem.Symbol.Rooster, new Color(1f,   0.25f, 0.25f) },  // red
            { DiceSystem.Symbol.Gourd,   new Color(0.3f, 0.85f, 0.3f)  },  // green
            { DiceSystem.Symbol.Tiger,   new Color(1f,   0.65f, 0.1f)  },  // amber
        };

    private DiceSystem diceSystem;
    private float      baseChance;

    void Start()
    {
        diceSystem = FindObjectOfType<DiceSystem>();
        baseChance = 1f / SymbolOrder.Length;   // 16.67% with no charms
    }

    void Update()
    {
        if (diceSystem == null) return;

        Dictionary<DiceSystem.Symbol, float> chances = diceSystem.GetAverageSymbolChances();

        for (int i = 0; i < rows.Length && i < SymbolOrder.Length; i++)
        {
            SymbolRow row    = rows[i];
            DiceSystem.Symbol sym = SymbolOrder[i];
            float chance     = chances.ContainsKey(sym) ? chances[sym] : baseChance;
            int   payout     = GetEffectivePayout(sym);
            Color col        = chance > baseChance + 0.005f ? ColorBoosted
                             : chance < baseChance - 0.005f ? ColorReduced
                             : ColorNormal;

            Color symCol = SymbolColors.ContainsKey(sym) ? SymbolColors[sym] : ColorNormal;
            if (row.symbolText != null) { row.symbolText.text  = sym.ToString(); row.symbolText.color = symCol; }
            if (row.payoutText != null) { row.payoutText.text  = $"${payout}";   row.payoutText.color = col; }
            if (row.chanceText != null) { row.chanceText.text  = $"{chance * 100f:F1}%"; row.chanceText.color = col; }
        }
    }

    // Base $10 + any FlatPerSymbolHit charm bonuses for this symbol
    int GetEffectivePayout(DiceSystem.Symbol symbol)
    {
        int total = 10;
        foreach (var charm in diceSystem.activeCharms)
            if (charm.payoutModType == DiceSystem.PayoutModType.FlatPerSymbolHit && charm.symbol == symbol)
                total += charm.bonusPayout;
        return total;
    }
}
