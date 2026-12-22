using System;
using System.Collections.Generic;

public class PlayerCombatStats
{
    // die symbol counters in a round
    public int Axes;
    public int Arrows;
    public int Helmets;
    public int Shields;
    public int Hands;
    public int GoldenDice;

    // modifications for constellations & optional rules
    public int BonusMeleeDamage;
    public int BonusRangedDamage;
    public int BonusDirectDamage;        // not blockable by other dice
    public int TokenPerGoldenDie = 1;
    public int BonusStealTokens;
    public int DamageReflection;         // reflects up to X incoming damage
    public bool IgnoreEnemyDefense;
    public bool PreventDamageThisRound;
    public bool CancelFavorSteal;        // opponent cannot steal tokens this round

    // resulting stats at runtime (assigned in ApplyRoundResults)
    public int BlockedAxes;
    public int BlockedArrows;
    public int BlockedTotal => BlockedAxes + BlockedArrows;
    public int DamageDealt;
    public int DamageTaken;
    public int TokensGainedFromGold;
    public int TokensStolen;
}

public class CombatContext
{
    public Player FirstPlayer { get; }
    public Player SecondPlayer { get; }
    public Dictionary<Player, PlayerCombatStats> Stats { get; } = new Dictionary<Player, PlayerCombatStats>();

    // for effects after the attack-/block-calculation
    public List<Action<CombatContext>> PostCombatCallbacks { get; } = new List<Action<CombatContext>>();

    public CombatContext(Player firstPlayer, Player secondPlayer)
    {
        FirstPlayer = firstPlayer;
        SecondPlayer = secondPlayer;
        Stats[firstPlayer] = CountDice(firstPlayer);
        Stats[secondPlayer] = CountDice(secondPlayer);
    }

    private PlayerCombatStats CountDice(Player player)
    {
        var stats = new PlayerCombatStats();
        foreach (DieInstance die in player.Dice)
        {
            if (die.CurrentFace == null) continue;
            if (die.CurrentFace.isGolden) stats.GoldenDice++;

            switch (die.CurrentFace.type)
            {
                case DieFaceType.Axe: stats.Axes++; break;
                case DieFaceType.Arrow: stats.Arrows++; break;
                case DieFaceType.Helmet: stats.Helmets++; break;
                case DieFaceType.Shield: stats.Shields++; break;
                case DieFaceType.Hand: stats.Hands++; break;
            }
        }
        return stats;
    }
}