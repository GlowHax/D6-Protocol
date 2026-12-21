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

    public Player Player1;
    public Player Player2;

    public int RoundCounter = 1;
    public LinkedList<Player> PlayerOrder { get; private set; }
    public List<GodFavor> FavorsInResolvingOrder { get; private set; }

    public DieData[] DiceData = new DieData[6];

    public Player BeginningPlayer;

    public static event Action<Player> OnActivePlayerChanged;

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
        Player losingPlayer = null;
        foreach (Player player in PlayerOrder)
        {
            if (player.Health <= 0)
            {
                losingPlayer = player;
            }
        }
        if (losingPlayer != null)
        {
            Player winner = (losingPlayer == Player1) ? Player2 : Player1;
            var victoryView = UIManager.Instance.ShowView("VictoryView") as VictoryView;
            victoryView?.ShowWinner(winner.Name);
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
        else if(State == GameState.ResolutionPhase)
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
            GameManager.Instance.EndRound();
        } 
    }

    private void ResolveSingleFavor(GodFavor favor)
    {
        Player owner = favor.Owner;
        Player opponent = (owner == Player1) ? Player2 : Player1;
        FavorOption option = favor.SelectedOption;

        OnActivePlayerChanged?.Invoke(owner);

        if (owner.FavorTokens < option.Cost)
        {
            UIManager.Instance.ShowView("NotEnoughFavorTokenView");
            var notEnoughView = UIManager.Instance.CurrentView as NotEnoughFavorTokenView;
            notEnoughView?.Init(favor);
            return;
        }

        owner.FavorTokens -= option.Cost;
        var context = new GodFavorContext
        {
            Owner = owner,
            Opponent = opponent,
            SelectedOption = option
        };

        if (favor.Data.RequiresPlayerInput && favor.Data is OdinsSacrificeSO)
        {
            var oSView = UIManager.Instance.ShowView("OdinsSacrificeView") as OdinsSacrificeView;
            if (oSView != null)
            {
                oSView.TitleText.text = $"Odin's Sacrifice ({owner.Name})";
                oSView._Slider.maxValue = owner.Health - 1;
                oSView._Slider.onValueChanged.RemoveAllListeners();
                oSView._Slider.onValueChanged.AddListener(v =>
                    oSView.FavorTokenCounterText.text = $"+{v * option.Value} favor tokens");
                oSView.NextButton.onClick.RemoveAllListeners();
                oSView.NextButton.onClick.AddListener(() =>
                {
                    context.InputValue = (int)oSView._Slider.value;
                    favor.Data.Execute(context);
                    ResolveNextGodFavor();
                });
            }
            return;
        }

        string resultText = favor.Data.Execute(context);
        var resView = UIManager.Instance.ShowView("FavorResolutionView") as FavorResolutionView;
        resView?.Show(favor, resultText);
    }

    ///<summary>returns winner if there is any</summary>
    public void ApplyRoundResults()
    {
        Player otherPlayer = (BeginningPlayer == Player1) ? Player2 : Player1;

        var combat = new CombatContext(BeginningPlayer, otherPlayer);
        var firstStats = combat.Stats[BeginningPlayer];
        var secondStats = combat.Stats[otherPlayer];

        // 1. Gold-Dice -> Favor Tokens
        BeginningPlayer.FavorTokens += firstStats.GoldenDice;
        otherPlayer.FavorTokens += secondStats.GoldenDice;

        // 2. Attacks (beginner first, then other player)
        int damageToOther = Math.Max(0, firstStats.Axes - secondStats.Helmets)
                          + Math.Max(0, firstStats.Arrows - secondStats.Shields);
        otherPlayer.ChangeHealth(-damageToOther);

        int damageToFirst = Math.Max(0, secondStats.Axes - firstStats.Helmets)
                          + Math.Max(0, secondStats.Arrows - firstStats.Shields);
        BeginningPlayer.ChangeHealth(-damageToFirst);

        // 3. Hands 
        int stolenFromOther = Math.Min(firstStats.Hands, otherPlayer.FavorTokens);
        otherPlayer.FavorTokens -= stolenFromOther;
        BeginningPlayer.FavorTokens += stolenFromOther;

        int stolenFromFirst = Math.Min(secondStats.Hands, BeginningPlayer.FavorTokens);
        BeginningPlayer.FavorTokens -= stolenFromFirst;
        otherPlayer.FavorTokens += stolenFromFirst;
    }

    public void AddGodFavorToResolutionList(GodFavor favor)
    {
        FavorsInResolvingOrder.Add(favor);
        FavorsInResolvingOrder.Sort((a, b) => a.Data.Priority.CompareTo(b.Data.Priority));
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