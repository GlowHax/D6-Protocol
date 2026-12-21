using System;
using System.Collections.Generic;

public class Player
{
    public string Name;
    public int Health { get; private set; }
    public int MaxHealth { get; } = 15;

    private int favorTokens;
    public int FavorTokens
    {
        get => favorTokens;
        set
        {
            int clamped = Math.Max(0, value);
            if (favorTokens == clamped) return;
            favorTokens = clamped;
            OnFavorTokensChanged?.Invoke(favorTokens);
        }
    }

    public int TurnCounter = 1;
    public GodFavor[] Godfavors = new GodFavor[3];
    public GodFavor SelectedGodFavor;
    public List<DieInstance> Dice { get; } = new List<DieInstance>();

    public event Action<int, int> OnHealthChanged; // (currentHealth, maxHealth)
    public event Action<int> OnFavorTokensChanged; // (currentTokens)
    public event Action OnDiceChanged;

    public Player(string name)
    {
        Name = name;
        Health = MaxHealth;
    }

    public void NotifyDiceChanged() => OnDiceChanged?.Invoke();

    public void ResetDiceForRound(DieData[] diceDefinitions)
    {
        Dice.Clear();
        foreach (DieData def in diceDefinitions)
        {
            Dice.Add(new DieInstance(def));
        }
        TurnCounter = 1;
        SelectedGodFavor = null;
        OnDiceChanged?.Invoke();
    }

    public void ChangeHealth(int difference)
    {
        int newHealth = Math.Clamp(Health + difference, 0, MaxHealth);
        Health = newHealth;
        OnHealthChanged?.Invoke(Health, MaxHealth);
    }
}