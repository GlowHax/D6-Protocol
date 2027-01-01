using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public class UIManager : StaticInstance<UIManager>
{
    [SerializeField] private Transform viewContainer;
    [SerializeField] private GameObject hudRoot;
    [SerializeField] private PlayerInfo player1HUD;
    [SerializeField] private PlayerInfo player2HUD;
    [SerializeField] private TMP_Text notificationText;
    private Dictionary<string, View> views;
    public View CurrentView;

    protected override void Awake()
    {
        base.Awake();
        LoadViews();
        GameManager.OnGameStateChanged += GameManager_OnGameStateChanged;
        GameManager.OnActivePlayerChanged += HandleActivePlayerChanged;
    }

    private void LoadViews()
    {
        views = Resources.LoadAll<View>("Views").ToDictionary(r => r.name, r => r);
    }

    private void GameManager_OnGameStateChanged(GameState state)
    {
        switch (state)
        {
            case GameState.MainMenu:
                hudRoot.SetActive(false);
                ShowView("MainMenu");
                break;
            case GameState.FavorSelection:
                hudRoot.SetActive(false);
                ShowView("FavorSelectionMenu");
                break;
            case GameState.Starting: 
                hudRoot.SetActive(true);
                player1HUD.Bind(GameManager.Instance.Player1);
                player2HUD.Bind(GameManager.Instance.Player2);
                break;
            case GameState.RollPhase:
                ShowView("DiceRollView");
                break;
            case GameState.FavorPhase:
                ShowView("FavorPhaseView");
                break;
            case GameState.ResolutionPhase:
                ShowView("ResolutionPhaseView");
                player1HUD.SetActiveTurn(false);
                player2HUD.SetActiveTurn(false);
                break;
        }
    }

    public void ShowText(string content)
    {
        ClearUI();
        notificationText.text = content;
        Instantiate(notificationText.gameObject, viewContainer.transform);
    }

    private void ClearUI()
    {
        List<GameObject> childObjects = new List<GameObject>();
        for(int i = 0; i < viewContainer.transform.childCount; i++)
        {
            childObjects.Add(viewContainer.transform.GetChild(i).gameObject);
        }

        foreach(GameObject obj in childObjects) 
        {
            Destroy(obj);
        }
        CurrentView = null;
    }

    public View ShowView(string viewName)
    {
        ClearUI();
        if (views.TryGetValue(viewName, out View view))
        {
            CurrentView = Instantiate(view.gameObject, viewContainer.transform).GetComponent<View>();
            return CurrentView;
        }
        return null;
    }

    private void HandleActivePlayerChanged(Player activePlayer)
    {
        player1HUD.SetActiveTurn(activePlayer == GameManager.Instance.Player1);
        player2HUD.SetActiveTurn(activePlayer == GameManager.Instance.Player2);
    }

    private void OnDestroy()
    {
        GameManager.OnGameStateChanged -= GameManager_OnGameStateChanged;
        GameManager.OnActivePlayerChanged -= HandleActivePlayerChanged;
    }
}