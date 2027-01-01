using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[Serializable]
public enum GameState
{
    MainMenu,
    FavorSelection,
    Starting,
    RollPhase,
    FavorPhase,
    ResolutionPhase,
    Pause
}

public class GameManager : StaticInstance<GameManager>
{
    [SerializeField] private GameState State;
    public static event Action<GameState> OnGameStateChanged;

    public Dictionary<string, GodFavorSO> AllGodFavors { get; private set; }

    [NonSerialized] public Player Player1;
    [NonSerialized] public Player Player2;

    public int RoundCounter = 1;
    public LinkedList<Player> PlayerOrder { get; private set; }
    public List<GodFavor> FavorsInResolvingOrder { get; private set; }

    public DieData[] DiceData = new DieData[6];

    [NonSerialized] public Player BeginningPlayer;

    public static event Action<Player> OnActivePlayerChanged;

    public CombatContext CurrentCombat { get; private set; }

    private void Start()
    {
        ChangeState(GameState.MainMenu);
    }

    public void ChangeState(GameState newState)
    {
        State = newState;
        switch (newState)
        {
            case GameState.MainMenu:
                break;

            case GameState.FavorSelection:
                LoadGodFavors();
                Player1 = new Player("Player 1");
                Player2 = new Player("Player 2");
                break;

            case GameState.Starting:
                PlayerOrder = new LinkedList<Player>();
                FavorsInResolvingOrder = new List<GodFavor>();
                RoundCounter = 0;
                PlayerOrder.Clear();
                if (Convert.ToBoolean(new System.Random().Next(2)))
                {
                    PlayerOrder.AddFirst(Player2);
                    PlayerOrder.AddLast(Player1);
                }
                else
                {
                    PlayerOrder.AddFirst(Player1);
                    PlayerOrder.AddLast(Player2);
                }
                OnActivePlayerChanged?.Invoke(PlayerOrder.First.Value);

                OnGameStateChanged?.Invoke(GameState.Starting);
                ChangeState(GameState.RollPhase);
                return;

            case GameState.RollPhase:
                RoundCounter++;
                Player1.ResetDiceForRound(DiceData);
                Player2.ResetDiceForRound(DiceData);
                CurrentCombat = null;
                FavorsInResolvingOrder?.Clear();

                if (RoundCounter > 1 && BeginningPlayer == PlayerOrder.First.Value)
                {
                    SwitchActivePlayer();
                }
                BeginningPlayer = PlayerOrder.First.Value;

                break;

            case GameState.FavorPhase:
                if (PlayerOrder.First.Value != BeginningPlayer)
                {
                    SwitchActivePlayer();
                }
                else
                {
                    OnActivePlayerChanged?.Invoke(PlayerOrder.First.Value);
                }
                break;
                
            case GameState.ResolutionPhase:
                break;

            case GameState.Pause:
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(newState), newState, null);

        }

        OnGameStateChanged?.Invoke(State);
    }

    private void LoadGodFavors()
    {
        AllGodFavors = Resources.LoadAll<GodFavorSO>("GodFavors").ToDictionary(r => r.Name, r => r);
    }

    public void SwitchActivePlayer()
    {
        Player nextPlayer = PlayerOrder.Last.Value;
        PlayerOrder.RemoveLast();
        PlayerOrder.AddFirst(nextPlayer);
        OnActivePlayerChanged?.Invoke(nextPlayer);
    }

    public void EndRound()
    {
        CurrentCombat = null;
        FavorsInResolvingOrder.Clear();

        bool p1Dead = Player1.Health <= 0;
        bool p2Dead = Player2.Health <= 0;

        if (p1Dead || p2Dead)
        {
            string winnerName;
            if (p1Dead && p2Dead)
            {
                // Tie-Breaker, if both players drop to 0 health at the same time
                winnerName = (BeginningPlayer == Player1) ? Player2.Name : Player1.Name;
            }
            else
            {
                winnerName = p1Dead ? Player2.Name : Player1.Name;
            }

            var victoryView = UIManager.Instance.ShowView("VictoryView") as VictoryView;
            victoryView?.ShowWinner(winnerName);
        }
        else
        {
            ChangeState(GameState.RollPhase);
        }
    }

    public void ResolveNextGodFavor()
    {
        if (Player1.Health <= 0 || Player2.Health <= 0)
        {
            EndRound();
            return;
        }

        if (State == GameState.FavorPhase)
        {
            PrepareFavorResolutionIfNeeded();

            foreach (GodFavor favor in FavorsInResolvingOrder)
            {
                if (favor.Data.EffectResolutionTime == ResolveEffect.BeforeResolutionPhase)
                {
                    FavorsInResolvingOrder.Remove(favor);
                    ResolveSingleFavor(favor);
                    return;
                }
            }
            ChangeState(GameState.ResolutionPhase);
        }
        else if (State == GameState.ResolutionPhase)
        {
            foreach (GodFavor favor in FavorsInResolvingOrder)
            {
                if (favor.Data.EffectResolutionTime == ResolveEffect.AfterResolutionPhase)
                {
                    FavorsInResolvingOrder.Remove(favor);
                    ResolveSingleFavor(favor);
                    return;
                }
            }
            EndRound();
        }
    }

    private void PrepareFavorResolutionIfNeeded()
    {
        if (CurrentCombat != null) return;

        Player otherPlayer = (BeginningPlayer == Player1) ? Player2 : Player1;
        CurrentCombat = new CombatContext(BeginningPlayer, otherPlayer);
        SortFavorsForResolution();
    }

    private void ResolveSingleFavor(GodFavor favor)
    {
        Player owner = favor.Owner;
        Player opponent = (owner == Player1) ? Player2 : Player1;
        FavorOption option = favor.SelectedOption;

        OnActivePlayerChanged?.Invoke(owner);

        if (favor.IsCancelled)
        {
            var cancelledView = UIManager.Instance.ShowView("FavorResolutionView") as FavorResolutionView;
            cancelledView?.Show(favor, "Blocked / Cancelled!");
            return;
        }

        if (owner.FavorTokens < option.Cost)
        {
            var notEnoughView = UIManager.Instance.ShowView("NotEnoughFavorTokenView") as NotEnoughFavorTokenView;
            notEnoughView?.Init(favor);
            return;
        }

        owner.FavorTokens -= option.Cost;
        var context = new GodFavorContext
        {
            Owner = owner,
            Opponent = opponent,
            SelectedOption = option,
            Combat = CurrentCombat,
            OpponentFavor = opponent.SelectedGodFavor
        };

        if (favor.Data.RequiresPlayerInput && favor.Data is OdinsSacrificeSO)
        {
            var oSView = UIManager.Instance.ShowView("OdinsSacrificeView") as OdinsSacrificeView;
            if (oSView != null)
            {
                oSView.Init(favor, inputValue =>
                {
                    context.InputValue = inputValue;
                    favor.Data.Execute(context);
                    ResolveNextGodFavor();
                });
                return;
            }
        }

        string resultText = favor.Data.Execute(context);
        var resView = UIManager.Instance.ShowView("FavorResolutionView") as FavorResolutionView;
        resView?.Show(favor, resultText);
    }

    ///<summary>returns winner if there is any</summary>
    public void ApplyRoundResults()
    {
        Player first = BeginningPlayer;
        Player second = (first == Player1) ? Player2 : Player1;

        CurrentCombat ??= new CombatContext(first, second);
        PlayerCombatStats firstStats = CurrentCombat.Stats[first];
        PlayerCombatStats secondStats = CurrentCombat.Stats[second];

        // 1. Gold-Würfel -> Stern-Tokens
        firstStats.TokensGainedFromGold = firstStats.GoldenDice * firstStats.TokenPerGoldenDie;
        secondStats.TokensGainedFromGold = secondStats.GoldenDice * secondStats.TokenPerGoldenDie;
        first.FavorTokens += firstStats.TokensGainedFromGold;
        second.FavorTokens += secondStats.TokensGainedFromGold;

        // 2. Angriffe (Erstziehender greift zuerst an)
        ApplyAttack(first, firstStats, second, secondStats);

        // Nur gegenangreifen, wenn beide Seiten noch leben
        if (second.Health > 0 && first.Health > 0)
        {
            ApplyAttack(second, secondStats, first, firstStats);
        }

        // 3. UFO / Hände (Tokens stehlen)
        if (first.Health > 0 && second.Health > 0)
        {
            ApplySteal(first, firstStats, second, secondStats);
            ApplySteal(second, secondStats, first, firstStats);
        }

        // 4. Nach-Kampf-Callbacks aus aktiven Sternbildern (z. B. Venus)
        foreach (var callback in CurrentCombat.PostCombatCallbacks)
        {
            callback?.Invoke(CurrentCombat);
        }
    }

    private void ApplyAttack(
    Player attacker, PlayerCombatStats attackerStats,
    Player defender, PlayerCombatStats defenderStats)
    {
        int totalAxes = Math.Max(0, attackerStats.Axes + attackerStats.BonusMeleeDamage);
        int totalArrows = Math.Max(0, attackerStats.Arrows + attackerStats.BonusRangedDamage);

        int effectiveHelmets = attackerStats.IgnoreEnemyDefense ? 0 : Math.Max(0, defenderStats.Helmets);
        int effectiveShields = attackerStats.IgnoreEnemyDefense ? 0 : Math.Max(0, defenderStats.Shields);

        int blockedAxes = Math.Min(totalAxes, effectiveHelmets);
        int blockedArrows = Math.Min(totalArrows, effectiveShields);

        defenderStats.BlockedAxes += blockedAxes;
        defenderStats.BlockedArrows += blockedArrows;

        int unblockedDamage = (totalAxes - blockedAxes)
                            + (totalArrows - blockedArrows)
                            + Math.Max(0, attackerStats.BonusDirectDamage);

        if (defenderStats.PreventDamageThisRound)
        {
            unblockedDamage = 0;
        }

        if (unblockedDamage > 0)
        {
            int previousHp = defender.Health;
            defender.ChangeHealth(-unblockedDamage);
            int actualDamage = previousHp - defender.Health;

            attackerStats.DamageDealt += actualDamage;
            defenderStats.DamageTaken += actualDamage;

            // Optionale Schadensreflexion (z. B. Saturn)
            if (defenderStats.DamageReflection > 0 && attacker.Health > 0)
            {
                int reflected = Math.Min(actualDamage, defenderStats.DamageReflection);
                attacker.ChangeHealth(-reflected);
            }
        }
    }

    private void ApplySteal(
    Player thief, PlayerCombatStats thiefStats,
    Player victim, PlayerCombatStats victimStats)
    {
        if (victimStats.CancelFavorSteal) return;

        int stealPower = Math.Max(0, thiefStats.Hands + thiefStats.BonusStealTokens);
        int stolen = Math.Min(stealPower, victim.FavorTokens);

        victim.FavorTokens -= stolen;
        thief.FavorTokens += stolen;
        thiefStats.TokensStolen += stolen;
    }

    public void AddGodFavorToResolutionList(GodFavor favor)
    {
        favor.IsCancelled = false;
        FavorsInResolvingOrder.Add(favor);
        SortFavorsForResolution();
    }

    private void SortFavorsForResolution()
    {
        FavorsInResolvingOrder.Sort((a, b) =>
        {
            int prio = a.Data.Priority.CompareTo(b.Data.Priority);
            if (prio != 0) return prio; // niedrigere Priorität zuerst

            // Tie-Breaker: Spieler, der diese Runde eröffnet hat, zuerst
            bool aFirst = a.Owner == BeginningPlayer;
            bool bFirst = b.Owner == BeginningPlayer;
            if (aFirst == bFirst) return 0;
            return aFirst ? -1 : 1;
        });
    }

    public void EndTurn()
    {
        PlayerOrder.First.Value.TurnCounter++;
        PlayerOrder.First.Value.NotifyDiceChanged();

        bool activePlayerNoPicksLeft = false;
        bool nextPlayerNoPicksLeft = false;

        if(PlayerOrder.First.Value.Dice.All(d => d.IsSelected))
        {
            activePlayerNoPicksLeft = true;
        }

        if(PlayerOrder.Last.Value.Dice.All(d => d.IsSelected))
        {
            nextPlayerNoPicksLeft= true;
        }

        if (activePlayerNoPicksLeft && nextPlayerNoPicksLeft)
        {
            ChangeState(GameState.FavorPhase);
        }
        else if(!nextPlayerNoPicksLeft)
        {
            SwitchActivePlayer();
        }
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}