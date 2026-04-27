using UnityEngine;
using System.Collections.Generic;

public class DiceSystem : MonoBehaviour
{
    public enum Symbol { Shrimp, Crab, Fish, Rooster, Gourd, Tiger }

    [Header("Dice Settings")]
    [SerializeField] private int numberOfDice = 3;

    [Header("Weight Settings")]
    [Tooltip("Total weight pool — always stays at this value")]
    [SerializeField] private float poolSize       = 30f;
    [Tooltip("Base weight each symbol starts with (poolSize / 6)")]
    [SerializeField] private float baseWeight     = 5f;
    [Tooltip("Soft cap — non-charmed symbols never go below this weight")]
    [SerializeField] private float symbolFloor    = 1f;

    [Header("Payout")]
    [SerializeField] private int payoutPerMatch = 10;

    private Symbol[] currentRoll    = new Symbol[3];
    private Symbol[] preCharmRoll   = new Symbol[3];
    private bool[]   charmTriggered = new bool[3];

    private Symbol?[] forcedRoll        = new Symbol?[3];
    private bool      forcedRollEnabled = false;

    // ==================== CHARM SYSTEM ====================

    public enum TriggerType
    {
        Rolls,          // expires after N rolls (default)
        OnUse,          // fires immediately on purchase, never added to activeCharms
        OnLastTurn,     // fires every time turns hit 0, re-arms each time
        OnZeroPayout,   // fires when payout == 0, sets next-roll multiplier
        OnPerfectRoll,  // fires when all markers hit all 3 dice
        OnChance,       // X% chance to fire after each roll
    }

    public enum PayoutModType
    {
        None,
        FlatPerSymbolHit,  // +$X per die showing target symbol (Donut, Gold Nugget, Pearl)
        FlatOnWin,         // +$X on any winning roll (Lucky Penny)
        MatchingDice2,     // +$X when any 2 dice show the same symbol (Mirror)
        MatchingDice3,     // +$X when all 3 dice show the same symbol (Crown)
        OddMarkers,        // +$X when odd total winning markers (Rabbit Foot)
        EvenMarkers,       // +$X when even total winning markers (Horseshoe)
        StackedMarkers,    // +$X per marker when 2+ markers on same correct symbol (Magnet)
        ConsecutiveWin,    // +X% payout per consecutive win streak (Candle)
    }

    [System.Serializable]
    public class Charm
    {
        public string     name;
        public Symbol     symbol;
        public float      bonusPercent;
        public List<int>  targetDice;
        public int        rollsRemaining;  // -1 = permanent (Rolls type) or infinite triggers

        // Trigger fields
        public TriggerType triggerType      = TriggerType.Rolls;
        public float       triggerChance    = 1f;
        public int         triggerCount     = -1;
        public int         bonusTurns       = 0;
        public int         bonusPayout      = 0;
        public float       payoutMultiplier = 1f;
        public bool        freezesOthers    = false;

        // Payout modifier fields
        public PayoutModType payoutModType  = PayoutModType.None;
        public float         percentBonus   = 0f;

        // Marker bonus fields
        public int   markerBonus         = 0;
        public float allWeightMultiplier = 1f;
        public int   slotPenalty         = 0;    // reduces max charm slots while active

        public int  ticketCost   = 0;            // original purchase cost, used for shelf refund
        public bool isExtraSlot = false;         // true for ExtraCharmSlot type charms

        public Charm(string name, Symbol symbol, float bonusPercent, List<int> targetDice = null, int rolls = -1)
        {
            this.name           = name;
            this.symbol         = symbol;
            this.bonusPercent   = bonusPercent;
            this.targetDice     = targetDice ?? new List<int>();
            this.rollsRemaining = rolls;
        }

        public bool AffectsDie(int diceIndex)
        {
            return targetDice == null || targetDice.Count == 0 || targetDice.Contains(diceIndex);
        }

        public string GetShortDescription(int streakCount = 0)
        {
            if (isExtraSlot) return "+1 charm slot [∞]";

            string dur = rollsRemaining == -1 ? "∞" : rollsRemaining.ToString();
            string uses = triggerCount < 0 ? "∞" : triggerCount.ToString();

            switch (triggerType)
            {
                case TriggerType.OnLastTurn:    return $"+{bonusTurns}T on last turn";
                case TriggerType.OnZeroPayout:  return $"x{payoutMultiplier:0} next roll [{uses}]";
                case TriggerType.OnPerfectRoll: return $"+${bonusPayout} perfect [{uses}]";
                case TriggerType.OnChance:      return $"+{bonusTurns}T {triggerChance * 100:0}%/roll";
                case TriggerType.OnUse:         return $"+{bonusTurns}T (used)";
            }

            if (freezesOthers) return "Freeze all [∞]";
            if (markerBonus > 0)
            {
                string slot = slotPenalty > 0 ? $" / -{slotPenalty} slot" : "";
                return $"+{markerBonus} marker{slot} [{dur}]";
            }

            switch (payoutModType)
            {
                case PayoutModType.FlatPerSymbolHit: return $"+${bonusPayout}/{symbol} die [{dur}]";
                case PayoutModType.FlatOnWin:        return $"+${bonusPayout}/win [{dur}]";
                case PayoutModType.MatchingDice2:    return $"+${bonusPayout} pair [{dur}]";
                case PayoutModType.MatchingDice3:    return $"+${bonusPayout} triple [{dur}]";
                case PayoutModType.OddMarkers:       return $"+${bonusPayout} odd [{dur}]";
                case PayoutModType.EvenMarkers:      return $"+${bonusPayout} even [{dur}]";
                case PayoutModType.StackedMarkers:   return $"+${bonusPayout}/stacked [{dur}]";
                case PayoutModType.ConsecutiveWin:
                    string streak = streakCount > 0 ? $" ×{streakCount}" : "";
                    return $"+{percentBonus * 100:0}%/streak [{dur}]{streak}";
            }

            return $"+{bonusPercent * 100:0}% {symbol} [{dur}]";
        }
    }

    public List<Charm> activeCharms = new List<Charm>();

    private float pendingPayoutMultiplier = 1f;

    // ==================== CHARM SLOTS ====================

    [Header("Charm Slots")]
    [SerializeField] private int baseCharmSlots = 5;
    private int bonusCharmSlots = 0;

    public int  GetMaxCharmSlots()  => Mathf.Max(1, baseCharmSlots + bonusCharmSlots - GetTotalSlotPenalty());
    public int  GetCharmCount()     => activeCharms.Count;
    public bool CanAddCharm()       => activeCharms.Count < GetMaxCharmSlots();
    public void AddCharmSlots(int amount) { bonusCharmSlots += amount; }
    public void RemoveCharmSlots(int amount) { bonusCharmSlots = Mathf.Max(0, bonusCharmSlots - amount); }

    public int GetTotalSlotPenalty()
    {
        int penalty = 0;
        foreach (var c in activeCharms) penalty += c.slotPenalty;
        return penalty;
    }

    // ==================== FORCED ROLL (CHEAT) ====================

    public void SetForcedRoll(Symbol d0, Symbol d1, Symbol d2)
    {
        forcedRoll[0] = d0; forcedRoll[1] = d1; forcedRoll[2] = d2;
        forcedRollEnabled = true;
    }

    public void ClearForcedRoll()
    {
        forcedRollEnabled = false;
        for (int i = 0; i < forcedRoll.Length; i++) forcedRoll[i] = null;
    }

    public bool IsForcedRollEnabled() => forcedRollEnabled;

    // ==================== ROLLING ====================

    public Symbol[] RollDice()
    {
        for (int i = 0; i < numberOfDice; i++)
        {
            if (forcedRollEnabled && i < forcedRoll.Length && forcedRoll[i].HasValue)
            {
                preCharmRoll[i]   = forcedRoll[i].Value;
                currentRoll[i]    = forcedRoll[i].Value;
                charmTriggered[i] = false;
            }
            else
            {
                currentRoll[i] = RollWeighted(i, out bool charmed, out Symbol preCharm);
                charmTriggered[i] = charmed;
                preCharmRoll[i]   = preCharm;
            }
        }

        ExpireCharms();

        Debug.Log($"Dice: {currentRoll[0]} {currentRoll[1]} {currentRoll[2]}" +
                  (forcedRollEnabled ? " [FORCED]" : ""));
        return currentRoll;
    }

    Symbol RollWeighted(int diceIndex, out bool charmActivated, out Symbol preCharm)
    {
        Symbol[] allSymbols = (Symbol[])System.Enum.GetValues(typeof(Symbol));

        // ── Step 1: charm bonus per symbol ──────────────────────────────────
        var charmBonus = new Dictionary<Symbol, float>();
        float totalBonus = 0f;
        foreach (Symbol s in allSymbols)
        {
            float bonus = baseWeight * GetTotalBonusPercent(diceIndex, s);
            charmBonus[s] = bonus;
            totalBonus   += bonus;
        }

        // ── Step 2: compute final weights with soft cap ──────────────────────
        var weights = new Dictionary<Symbol, float>();

        if (totalBonus <= 0f)
        {
            foreach (Symbol s in allSymbols)
                weights[s] = baseWeight;
        }
        else
        {
            // Give charmed symbols their full boosted weight
            foreach (Symbol s in allSymbols)
                weights[s] = baseWeight + charmBonus[s];

            // Pull weight from non-charmed symbols to keep pool = 30
            var normalSymbols = new List<Symbol>();
            foreach (Symbol s in allSymbols)
                if (charmBonus[s] <= 0f) normalSymbols.Add(s);

            if (normalSymbols.Count > 0)
            {
                float reductionEach = totalBonus / normalSymbols.Count;
                float excessFloor   = 0f;

                foreach (Symbol s in normalSymbols)
                {
                    float reduced = baseWeight - reductionEach;
                    if (reduced < symbolFloor)
                    {
                        excessFloor += symbolFloor - reduced;
                        weights[s]   = symbolFloor;
                    }
                    else
                    {
                        weights[s] = reduced;
                    }
                }

                // Soft cap: if normal symbols hit the floor, pull back from charmed symbols
                if (excessFloor > 0f)
                {
                    var charmedSymbols = new List<Symbol>();
                    foreach (Symbol s in allSymbols)
                        if (charmBonus[s] > 0f) charmedSymbols.Add(s);

                    float pullbackEach = excessFloor / charmedSymbols.Count;
                    foreach (Symbol s in charmedSymbols)
                        weights[s] = Mathf.Max(weights[s] - pullbackEach, baseWeight);
                }
            }
        }

        // ── Step 3: single roll across the pool ─────────────────────────────
        float roll       = Random.Range(0f, poolSize);
        float cumulative = 0f;

        foreach (Symbol s in allSymbols)
        {
            float naturalEnd = cumulative + baseWeight;         // end of natural zone
            float totalEnd   = cumulative + weights[s];         // end of charm zone

            if (roll < totalEnd)
            {
                bool inCharmZone = charmBonus[s] > 0f && roll >= naturalEnd;
                charmActivated   = inCharmZone;

                // Pre-charm face: if charm fired, show a random other symbol first
                preCharm = inCharmZone ? RandomOtherSymbol(s, allSymbols) : s;

                LogRoll(s, roll, cumulative, naturalEnd, totalEnd, inCharmZone);
                return s;
            }

            cumulative = totalEnd;
        }

        // Fallback (shouldn't happen if weights sum to poolSize)
        charmActivated = false;
        preCharm       = allSymbols[0];
        return allSymbols[0];
    }

    // ==================== HELPERS ====================

    float GetTotalBonusPercent(int diceIndex, Symbol symbol)
    {
        float total = 0f;
        foreach (Charm ch in activeCharms)
            if (ch.symbol == symbol && ch.AffectsDie(diceIndex))
                total += ch.bonusPercent;
        return total * GetAllWeightMultiplier();
    }

    float GetAllWeightMultiplier()
    {
        float mult = 1f;
        foreach (var c in activeCharms)
            if (c.allWeightMultiplier != 1f) mult *= c.allWeightMultiplier;
        return mult;
    }

    // Returns 0-1 probability for each symbol on a given die (default die 0)
    public Dictionary<Symbol, float> GetSymbolChances(int diceIndex = 0)
    {
        Symbol[] allSymbols = (Symbol[])System.Enum.GetValues(typeof(Symbol));
        var charmBonus = new Dictionary<Symbol, float>();
        float totalBonus = 0f;

        foreach (Symbol s in allSymbols)
        {
            float bonus = baseWeight * GetTotalBonusPercent(diceIndex, s);
            charmBonus[s] = bonus;
            totalBonus   += bonus;
        }

        var weights = new Dictionary<Symbol, float>();

        if (totalBonus <= 0f)
        {
            foreach (Symbol s in allSymbols) weights[s] = baseWeight;
        }
        else
        {
            foreach (Symbol s in allSymbols) weights[s] = baseWeight + charmBonus[s];

            var normalSymbols = new List<Symbol>();
            foreach (Symbol s in allSymbols)
                if (charmBonus[s] <= 0f) normalSymbols.Add(s);

            if (normalSymbols.Count > 0)
            {
                float reductionEach = totalBonus / normalSymbols.Count;
                float excessFloor   = 0f;

                foreach (Symbol s in normalSymbols)
                {
                    float reduced = baseWeight - reductionEach;
                    if (reduced < symbolFloor) { excessFloor += symbolFloor - reduced; weights[s] = symbolFloor; }
                    else weights[s] = reduced;
                }

                if (excessFloor > 0f)
                {
                    var charmedSymbols = new List<Symbol>();
                    foreach (Symbol s in allSymbols)
                        if (charmBonus[s] > 0f) charmedSymbols.Add(s);
                    float pullbackEach = excessFloor / charmedSymbols.Count;
                    foreach (Symbol s in charmedSymbols)
                        weights[s] = Mathf.Max(weights[s] - pullbackEach, baseWeight);
                }
            }
        }

        var chances = new Dictionary<Symbol, float>();
        foreach (var kvp in weights)
            chances[kvp.Key] = kvp.Value / poolSize;
        return chances;
    }

    // Average probability across all dice — correct when charms target only specific dice
    public Dictionary<Symbol, float> GetAverageSymbolChances()
    {
        Symbol[] allSymbols = (Symbol[])System.Enum.GetValues(typeof(Symbol));
        var total = new Dictionary<Symbol, float>();
        foreach (Symbol s in allSymbols) total[s] = 0f;

        for (int d = 0; d < numberOfDice; d++)
        {
            var perDie = GetSymbolChances(d);
            foreach (Symbol s in allSymbols)
                total[s] += perDie[s];
        }

        var avg = new Dictionary<Symbol, float>();
        foreach (Symbol s in allSymbols)
            avg[s] = total[s] / numberOfDice;
        return avg;
    }

    public int GetTotalMarkerBonus()
    {
        int bonus = 0;
        foreach (var c in activeCharms)
            bonus += c.markerBonus;
        return bonus;
    }

    Symbol RandomOtherSymbol(Symbol exclude, Symbol[] allSymbols)
    {
        Symbol result;
        do { result = allSymbols[Random.Range(0, allSymbols.Length)]; }
        while (result == exclude);
        return result;
    }

    void LogRoll(Symbol s, float roll, float rangeStart, float naturalEnd, float totalEnd, bool charmed)
    {
        if (charmed)
            Debug.Log($"  → {s} [CHARM] roll={roll:F2} charm zone [{naturalEnd:F2}–{totalEnd:F2}]");
        else
            Debug.Log($"  → {s} roll={roll:F2} natural zone [{rangeStart:F2}–{naturalEnd:F2}]");
    }

    void ExpireCharms()
    {
        bool frozen = false;
        foreach (var c in activeCharms)
            if (c.freezesOthers) { frozen = true; break; }

        for (int i = activeCharms.Count - 1; i >= 0; i--)
        {
            var c = activeCharms[i];
            if (c.triggerType != TriggerType.Rolls) continue;
            if (frozen && !c.freezesOthers) continue;

            if (c.rollsRemaining > 0)
            {
                c.rollsRemaining--;
                if (c.rollsRemaining <= 0)
                    activeCharms.RemoveAt(i);
            }
        }
    }

    // ==================== TRIGGER FIRE METHODS ====================

    // Called after UseTurn() when turns hit 0.
    public int FireLastTurnCharms()
    {
        int bonus = 0;
        for (int i = activeCharms.Count - 1; i >= 0; i--)
        {
            var c = activeCharms[i];
            if (c.triggerType != TriggerType.OnLastTurn) continue;
            bonus += c.bonusTurns;
            Debug.Log($"[Charm] {c.name} triggered — +{c.bonusTurns} turn(s)");
            ConsumeTrigger(i);
        }
        return bonus;
    }

    // Called after each roll.
    public int FireChanceCharms()
    {
        int bonus = 0;
        for (int i = activeCharms.Count - 1; i >= 0; i--)
        {
            var c = activeCharms[i];
            if (c.triggerType != TriggerType.OnChance) continue;
            if (Random.value <= c.triggerChance)
            {
                bonus += c.bonusTurns;
                Debug.Log($"[Charm] {c.name} triggered ({c.triggerChance * 100:0}% chance) — +{c.bonusTurns} turn(s)");
                ConsumeTrigger(i);
            }
        }
        return bonus;
    }

    // Called when payout == 0. Sets a multiplier for the NEXT roll.
    public void NotifyZeroPayout()
    {
        for (int i = activeCharms.Count - 1; i >= 0; i--)
        {
            var c = activeCharms[i];
            if (c.triggerType != TriggerType.OnZeroPayout) continue;
            pendingPayoutMultiplier = c.payoutMultiplier;
            Debug.Log($"[Charm] {c.name} triggered — next roll x{c.payoutMultiplier}");
            ConsumeTrigger(i);
        }
    }

    // Called after payout is calculated. Returns and resets the pending multiplier.
    public float ConsumePendingMultiplier()
    {
        float m = pendingPayoutMultiplier;
        pendingPayoutMultiplier = 1f;
        return m;
    }

    // Called after calculating hits. Returns flat bonus payout.
    public int FirePerfectRollCharms(bool isPerfect)
    {
        if (!isPerfect) return 0;
        int bonus = 0;
        for (int i = activeCharms.Count - 1; i >= 0; i--)
        {
            var c = activeCharms[i];
            if (c.triggerType != TriggerType.OnPerfectRoll) continue;
            bonus += c.bonusPayout;
            Debug.Log($"[Charm] {c.name} triggered (perfect roll) — +${c.bonusPayout}");
            ConsumeTrigger(i);
        }
        return bonus;
    }

    void ConsumeTrigger(int index)
    {
        var c = activeCharms[index];
        if (c.triggerCount < 0) return;
        c.triggerCount--;
        if (c.triggerCount <= 0)
        {
            Debug.Log($"[Charm] {c.name} expired (trigger count reached)");
            activeCharms.RemoveAt(index);
        }
    }

    // ==================== PAYOUT MODIFIER CHARMS ====================

    private int consecutiveWins = 0;
    public int GetConsecutiveWins() => consecutiveWins;

    public void NotifyRollResult(bool wasWin)
    {
        if (wasWin) consecutiveWins++;
        else        consecutiveWins = 0;
    }

    // Call after base payout + trigger bonuses are applied.
    // winningMarks = total marks placed on symbols that appeared on at least one die.
    public int CalculateCharmBonusPayout(Dictionary<Symbol, int> bets, Symbol[] results, int basePayout, int winningMarks)
    {
        if (basePayout <= 0) return 0;

        var diceCounts = new Dictionary<Symbol, int>();
        foreach (Symbol s in System.Enum.GetValues(typeof(Symbol))) diceCounts[s] = 0;
        foreach (Symbol s in results) diceCounts[s]++;

        int bonus = 0;

        foreach (var charm in activeCharms)
        {
            if (charm.payoutModType == PayoutModType.None) continue;

            switch (charm.payoutModType)
            {
                case PayoutModType.FlatPerSymbolHit:
                    if (bets.ContainsKey(charm.symbol) && bets[charm.symbol] > 0)
                        bonus += diceCounts[charm.symbol] * charm.bonusPayout;
                    break;

                case PayoutModType.FlatOnWin:
                    bonus += charm.bonusPayout;
                    break;

                case PayoutModType.MatchingDice2:
                    foreach (var kvp in diceCounts)
                        if (kvp.Value >= 2) { bonus += charm.bonusPayout; break; }
                    break;

                case PayoutModType.MatchingDice3:
                    foreach (var kvp in diceCounts)
                        if (kvp.Value >= 3) { bonus += charm.bonusPayout; break; }
                    break;

                case PayoutModType.OddMarkers:
                    if (winningMarks % 2 != 0) bonus += charm.bonusPayout;
                    break;

                case PayoutModType.EvenMarkers:
                    if (winningMarks > 0 && winningMarks % 2 == 0) bonus += charm.bonusPayout;
                    break;

                case PayoutModType.StackedMarkers:
                    foreach (var kvp in bets)
                        if (kvp.Value >= 2 && diceCounts[kvp.Key] > 0)
                            bonus += kvp.Value * charm.bonusPayout;
                    break;

                case PayoutModType.ConsecutiveWin:
                    if (consecutiveWins > 0)
                        bonus += Mathf.RoundToInt(basePayout * charm.percentBonus * consecutiveWins);
                    break;
            }
        }

        return bonus;
    }

    // ==================== PAYOUT ====================

    public int CalculatePayout(Dictionary<Symbol, int> bets)
    {
        var counts = new Dictionary<Symbol, int>();
        foreach (Symbol s in System.Enum.GetValues(typeof(Symbol))) counts[s] = 0;
        foreach (Symbol rolled in currentRoll) counts[rolled]++;

        int payout = 0;
        foreach (var kvp in bets)
        {
            if (kvp.Value <= 0) continue;
            int hits = counts[kvp.Key];
            if (hits > 0) payout += kvp.Value * hits * payoutPerMatch;
        }

        Debug.Log($"Payout: ${payout}");
        return payout;
    }

    // ==================== PUBLIC API ====================

    public Symbol[] GetCurrentRoll()  => currentRoll;
    public Symbol[] GetPreCharmRoll() => (Symbol[])preCharmRoll.Clone();
    public bool[]   GetCharmFlags()   => (bool[])charmTriggered.Clone();

    public void AddCharm(string name, Symbol symbol, float bonusPercent, List<int> targetDice = null, int rolls = -1)
    {
        activeCharms.Add(new Charm(name, symbol, bonusPercent, targetDice, rolls));
        Debug.Log($"Charm added: {name} (+{bonusPercent * 100}% weight to {symbol})");
    }

    public void AddCharm(Charm charm)
    {
        activeCharms.Add(charm);
        Debug.Log($"Charm added: {charm.name} (trigger: {charm.triggerType})");
    }

    public void RemoveCharm(Charm charm)
    {
        if (activeCharms.Remove(charm))
        {
            if (charm.markerBonus > 0)
            {
                BettingManager bm = FindObjectOfType<BettingManager>();
                bm?.AddMaxMarks(-charm.markerBonus);
            }

            Debug.Log($"Charm removed: {charm.name}");
            ShelfManager.Instance?.UnregisterCharm(charm);
        }
    }

    public void ResetAllCharms()
    {
        activeCharms.Clear();
        consecutiveWins         = 0;
        pendingPayoutMultiplier = 1f;
        bonusCharmSlots         = 0;
        Debug.Log("All charms reset.");
        ShelfManager.Instance?.Refresh();
    }
}
