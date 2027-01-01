using System;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Host-authoritative bridge between the local GameManager and Unity Netcode for GameObjects.
/// Keeps match state, player stats, dice rolls, selections, and favor choices in sync without
/// rewriting the core gameplay logic.
/// </summary>
public class NetworkGameBridge : NetworkBehaviour
{
    public static NetworkGameBridge Instance { get; private set; }

    // synchronized core game state (set by Server/Host only by default)
    public NetworkVariable<int> CurrentState = new NetworkVariable<int>((int)GameState.MainMenu);
    public NetworkVariable<int> RoundCounter = new NetworkVariable<int>(1);
    public NetworkVariable<int> ActivePlayerIndex = new NetworkVariable<int>(0); // 0 = Player1 (Host), 1 = Player2 (Client)

    public NetworkVariable<int> Player1Health = new NetworkVariable<int>(15);
    public NetworkVariable<int> Player2Health = new NetworkVariable<int>(15);
    public NetworkVariable<int> Player1Tokens = new NetworkVariable<int>(0);
    public NetworkVariable<int> Player2Tokens = new NetworkVariable<int>(0);

    // local events that 3D dice, animations, or UI views can subscribe to
    public event Action<int, int[]> OnDiceRolledSynced;         // (playerIndex, faceIndices[6])
    public event Action<int, int, bool> OnDieSelectionSynced;   // (playerIndex, dieIndex, isSelected)
    public event Action<int, string, int> OnFavorSelectedSynced; // (playerIndex, favorName, optionIndex)

    /// <summary>returns 0 for the Host (Player1) and 1 for the Client (Player2).</summary>
    public int LocalPlayerIndex => IsHost ? 0 : 1;

    /// <summary>returns true if the network object is spawned and it is this player's turn.</summary>
    public bool IsMyTurn => IsSpawned && ActivePlayerIndex.Value == LocalPlayerIndex;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public override void OnNetworkSpawn()
    {
        // subscribe to NetworkVariable changes on both Host and Client
        CurrentState.OnValueChanged += HandleStateChanged;
        RoundCounter.OnValueChanged += HandleRoundChanged;
        ActivePlayerIndex.OnValueChanged += HandleActivePlayerChanged;

        Player1Health.OnValueChanged += HandlePlayer1HealthChanged;
        Player2Health.OnValueChanged += HandlePlayer2HealthChanged;
        Player1Tokens.OnValueChanged += HandlePlayer1TokensChanged;
        Player2Tokens.OnValueChanged += HandlePlayer2TokensChanged;

        // only the Server/Host forwards local GameManager events into NetworkVariables
        if (IsServer && GameManager.Instance != null)
        {
            GameManager.OnGameStateChanged += ServerOnLocalGameStateChanged;
            GameManager.OnActivePlayerChanged += ServerOnLocalActivePlayerChanged;
            SyncAllStatsFromGameManager();
        }
    }

    public override void OnNetworkDespawn()
    {
        CurrentState.OnValueChanged -= HandleStateChanged;
        RoundCounter.OnValueChanged -= HandleRoundChanged;
        ActivePlayerIndex.OnValueChanged -= HandleActivePlayerChanged;

        Player1Health.OnValueChanged -= HandlePlayer1HealthChanged;
        Player2Health.OnValueChanged -= HandlePlayer2HealthChanged;
        Player1Tokens.OnValueChanged -= HandlePlayer1TokensChanged;
        Player2Tokens.OnValueChanged -= HandlePlayer2TokensChanged;

        if (IsServer && GameManager.Instance != null)
        {
            GameManager.OnGameStateChanged -= ServerOnLocalGameStateChanged;
            GameManager.OnActivePlayerChanged -= ServerOnLocalActivePlayerChanged;
        }
    }

    // SERVER -> CLIENTS (State & Stats Synchronization)

    private void ServerOnLocalGameStateChanged(GameState newState)
    {
        CurrentState.Value = (int)newState;
        RoundCounter.Value = GameManager.Instance.RoundCounter;
        SyncAllStatsFromGameManager();
    }

    private void ServerOnLocalActivePlayerChanged(Player activePlayer)
    {
        ActivePlayerIndex.Value = (activePlayer == GameManager.Instance.Player1) ? 0 : 1;
    }

    /// <summary>
    /// Copies current health and token values from the Host's GameManager into NetworkVariables.
    /// Safe to call on the server at any point after resolving combat or favor effects.
    /// </summary>
    public void SyncAllStatsFromGameManager()
    {
        if (!IsServer || GameManager.Instance == null) return;

        if (GameManager.Instance.Player1 != null)
        {
            Player1Health.Value = GameManager.Instance.Player1.Health;
            Player1Tokens.Value = GameManager.Instance.Player1.FavorTokens;
        }

        if (GameManager.Instance.Player2 != null)
        {
            Player2Health.Value = GameManager.Instance.Player2.Health;
            Player2Tokens.Value = GameManager.Instance.Player2.FavorTokens;
        }
    }

    // CLIENTS -> SERVER -> ALL (Player Actions via RPCs)

    /// <summary>requests the server to broadcast the rolled face indices (0-5) for the active player.</summary>
    public void RequestSubmitRoll(int[] faceIndices)
    {
        if (!IsMyTurn) return;
        SubmitRollServerRpc(LocalPlayerIndex, faceIndices);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void SubmitRollServerRpc(int playerIndex, int[] faceIndices)
    {
        // reject spoofed or out-of-turn requests
        if (playerIndex != ActivePlayerIndex.Value) return;
        BroadcastRollClientRpc(playerIndex, faceIndices);
    }

    [Rpc(SendTo.Everyone)]
    private void BroadcastRollClientRpc(int playerIndex, int[] faceIndices)
    {
        OnDiceRolledSynced?.Invoke(playerIndex, faceIndices);
    }

    /// <summary>requests the server to lock or unlock a specific die for the active player.</summary>
    public void RequestSetDieSelection(int dieIndex, bool isSelected)
    {
        if (!IsMyTurn) return;
        SetDieSelectionServerRpc(LocalPlayerIndex, dieIndex, isSelected);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void SetDieSelectionServerRpc(int playerIndex, int dieIndex, bool isSelected)
    {
        if (playerIndex != ActivePlayerIndex.Value) return;

        Player target = (playerIndex == 0) ? GameManager.Instance.Player1 : GameManager.Instance.Player2;
        if (target != null && dieIndex >= 0 && dieIndex < target.Dice.Count)
        {
            target.Dice[dieIndex].IsSelected = isSelected;
        }

        BroadcastDieSelectionClientRpc(playerIndex, dieIndex, isSelected);
    }

    [Rpc(SendTo.Everyone)]
    private void BroadcastDieSelectionClientRpc(int playerIndex, int dieIndex, bool isSelected)
    {
        // clients mirror the updated selection state in their local Player model
        if (!IsServer && GameManager.Instance != null)
        {
            Player target = (playerIndex == 0) ? GameManager.Instance.Player1 : GameManager.Instance.Player2;
            if (target != null && dieIndex >= 0 && dieIndex < target.Dice.Count)
            {
                target.Dice[dieIndex].IsSelected = isSelected;
                target.NotifyDiceChanged();
            }
        }

        OnDieSelectionSynced?.Invoke(playerIndex, dieIndex, isSelected);
    }

    /// <summary>requests the server to end the active player's turn.</summary>
    public void RequestEndTurn()
    {
        if (!IsMyTurn) return;
        EndTurnServerRpc(LocalPlayerIndex);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void EndTurnServerRpc(int playerIndex)
    {
        if (playerIndex != ActivePlayerIndex.Value) return;
        GameManager.Instance.EndTurn();
        SyncAllStatsFromGameManager();
    }

    /// <summary>requests the server to broadcast the player's chosen favor ability and tier.</summary>
    public void RequestSelectFavor(string favorName, int optionIndex)
    {
        if (!IsMyTurn) return;
        SelectFavorServerRpc(LocalPlayerIndex, favorName, optionIndex);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void SelectFavorServerRpc(int playerIndex, string favorName, int optionIndex)
    {
        BroadcastFavorSelectionClientRpc(playerIndex, favorName, optionIndex);
    }

    [Rpc(SendTo.Everyone)]
    private void BroadcastFavorSelectionClientRpc(int playerIndex, string favorName, int optionIndex)
    {
        OnFavorSelectedSynced?.Invoke(playerIndex, favorName, optionIndex);
    }

    // LOCAL REACTIONS TO NETWORK VARIABLES (Clients only)

    private void HandleStateChanged(int previous, int current)
    {
        if (IsServer || GameManager.Instance == null) return;
        GameManager.Instance.ChangeState((GameState)current);
    }

    private void HandleRoundChanged(int previous, int current)
    {
        if (IsServer || GameManager.Instance == null) return;
        GameManager.Instance.RoundCounter = current;
    }

    private void HandleActivePlayerChanged(int previous, int current)
    {
        if (IsServer || GameManager.Instance == null) return;

        // Align the client's local PlayerOrder with the Host's active player
        Player expectedFirst = (current == 0) ? GameManager.Instance.Player1 : GameManager.Instance.Player2;
        if (GameManager.Instance.PlayerOrder != null && GameManager.Instance.PlayerOrder.First.Value != expectedFirst)
        {
            GameManager.Instance.SwitchActivePlayer();
        }
    }

    private void HandlePlayer1HealthChanged(int previous, int current) => ApplyPlayerStats(0, current, Player1Tokens.Value);
    private void HandlePlayer2HealthChanged(int previous, int current) => ApplyPlayerStats(1, current, Player2Tokens.Value);
    private void HandlePlayer1TokensChanged(int previous, int current) => ApplyPlayerStats(0, Player1Health.Value, current);
    private void HandlePlayer2TokensChanged(int previous, int current) => ApplyPlayerStats(1, Player2Health.Value, current);

    private void ApplyPlayerStats(int playerIndex, int health, int tokens)
    {
        if (IsServer || GameManager.Instance == null) return;

        Player target = (playerIndex == 0) ? GameManager.Instance.Player1 : GameManager.Instance.Player2;
        if (target == null) return;

        int healthDelta = health - target.Health;
        if (healthDelta != 0) target.ChangeHealth(healthDelta);
        target.FavorTokens = tokens;
    }
}