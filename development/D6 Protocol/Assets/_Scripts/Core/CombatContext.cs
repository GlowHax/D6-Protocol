using System.Collections.Generic;

public class PlayerCombatStats
{
    public int Axes;
    public int Arrows;
    public int Helmets;
    public int Shields;
    public int Hands;
    public int GoldenDice;
}

public class CombatContext
{
    public Dictionary<Player, PlayerCombatStats> Stats { get; } = new Dictionary<Player, PlayerCombatStats>();

    public CombatContext(Player p1, Player p2)
    {
        Stats[p1] = CountDice(p1);
        Stats[p2] = CountDice(p2);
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