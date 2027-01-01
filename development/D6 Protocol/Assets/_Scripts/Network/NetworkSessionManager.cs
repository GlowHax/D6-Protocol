using System;
using System.Threading.Tasks;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.UI;

// Minimal host/client connection test using Unity Relay and Join Codes.
public class NetworkSessionManager : NetworkBehaviour
{
    [Header("UI References")]
    [SerializeField] private Button hostButton;
    [SerializeField] private Button joinButton;
    [SerializeField] private Button pingButton;
    [SerializeField] private TMP_InputField joinCodeInput;
    [SerializeField] private TMP_Text statusText;

    private const int MaxConnections = 1; // Host + 1 client (2 players total)
    private bool isServicesInitialized;

    private void Start()
    {
        hostButton.onClick.AddListener(OnHostClicked);
        joinButton.onClick.AddListener(OnJoinClicked);
        pingButton.onClick.AddListener(OnPingClicked);
        pingButton.interactable = false;

        SetStatus("Ready. Click Host or enter a Join Code.");
    }

    private async Task EnsureServicesInitializedAsync()
    {
        if (isServicesInitialized) return;

        await UnityServices.InitializeAsync();
        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        isServicesInitialized = true;
    }

    private async void OnHostClicked()
    {
        SetButtonsInteractable(false);
        SetStatus("Creating Relay allocation...");

        try
        {
            await EnsureServicesInitializedAsync();

            Allocation allocation = await RelayService.Instance.CreateAllocationAsync(MaxConnections);
            string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

            var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            transport.SetRelayServerData(
                allocation.RelayServer.IpV4,
                (ushort)allocation.RelayServer.Port,
                allocation.AllocationIdBytes,
                allocation.Key,
                allocation.ConnectionData
            );

            bool started = NetworkManager.Singleton.StartHost();
            if (started)
            {
                joinCodeInput.text = joinCode;
                SetStatus($"Hosting! Share Join Code: {joinCode}");
            }
            else
            {
                SetStatus("Failed to start Host.");
                SetButtonsInteractable(true);
            }
        }
        catch (Exception ex)
        {
            SetStatus($"Host error: {ex.Message}");
            SetButtonsInteractable(true);
        }
    }

    private async void OnJoinClicked()
    {
        string code = joinCodeInput.text.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(code))
        {
            SetStatus("Please enter a valid Join Code first.");
            return;
        }

        SetButtonsInteractable(false);
        SetStatus($"Joining {code}...");

        try
        {
            await EnsureServicesInitializedAsync();

            JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(code);

            var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            transport.SetRelayServerData(
                joinAllocation.RelayServer.IpV4,
                (ushort)joinAllocation.RelayServer.Port,
                joinAllocation.AllocationIdBytes,
                joinAllocation.Key,
                joinAllocation.ConnectionData,
                joinAllocation.HostConnectionData
            );

            bool started = NetworkManager.Singleton.StartClient();
            if (!started)
            {
                SetStatus("Failed to start Client.");
                SetButtonsInteractable(true);
            }
        }
        catch (Exception ex)
        {
            SetStatus($"Join error: {ex.Message}");
            SetButtonsInteractable(true);
        }
    }

    public override void OnNetworkSpawn()
    {
        pingButton.interactable = true;
        string role = IsHost ? "Host (Player 1)" : "Client (Player 2)";
        SetStatus($"Connected as {role}. Clients online: {NetworkManager.Singleton.ConnectedClientsIds.Count}");
    }

    private void OnPingClicked()
    {
        if (!IsSpawned) return;
        SendPingServerRpc($"Hello from {(IsHost ? "Host" : "Client")} at {Time.time:F1}s");
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void SendPingServerRpc(string message)
    {
        BroadcastPingClientRpc(message);
    }

    [Rpc(SendTo.Everyone)]
    private void BroadcastPingClientRpc(string message)
    {
        SetStatus($"[Network Ping] {message}");
    }

    private void SetButtonsInteractable(bool interactable)
    {
        hostButton.interactable = interactable;
        joinButton.interactable = interactable;
    }

    private void SetStatus(string text)
    {
        if (statusText != null) statusText.text = text;
        Debug.Log($"[NetworkSessionManager] {text}");
    }
}