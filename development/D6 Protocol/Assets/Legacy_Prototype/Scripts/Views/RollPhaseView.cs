using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RollPhaseView : View
{
    [SerializeField] private Button rollButton;
    [SerializeField] private Button endTurnButton;
    [SerializeField] private TMP_Text roundsHeader;
    [SerializeField] private Transform diceResultsLayout;

    [SerializeField] private Die diePrefab;

    private void Start()
    {
        InitEndTurnButton();
        RefreshView();
    }

    public void RefreshView()
    {
        InitRollButton();

        rollButton.gameObject.SetActive(true);
        endTurnButton.gameObject.SetActive(false);

        Player activePlayer = GameManager.Instance.PlayerOrder.First.Value;
        Player otherPlayer = GameManager.Instance.PlayerOrder.Last.Value;

        roundsHeader.text = "Round " + GameManager.Instance.RoundCounter;

        ClearDiceLayout();

        foreach (DieInstance dieData in activePlayer.Dice)
        {
            if (!dieData.IsSelected)
            {
                Die die = Instantiate(diePrefab, diceResultsLayout);
                die.Bind(dieData, interactable: false);
                rollButton.onClick.AddListener(() =>
                {
                    die.Roll();
                    die.ToggleInteractability(true);
                });
            }
        }
    }

    private void ClearDiceLayout()
    {
        for (int i = 0; i < diceResultsLayout.childCount; i++)
        {
            Destroy(diceResultsLayout.GetChild(i).gameObject);
        }
    }

    private void InitRollButton()
    {
        rollButton.onClick.RemoveAllListeners();
        rollButton.onClick.AddListener(() => 
        { 
            rollButton.gameObject.SetActive(false);
            endTurnButton.gameObject.SetActive(true);
        });
    }
    
    private void InitEndTurnButton()
    {
        endTurnButton.onClick.RemoveAllListeners();
        endTurnButton.onClick.AddListener(() =>
        {
            GameManager.Instance.EndTurn();
            RefreshView();
        });
    }
}