using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class VictoryView : View
{
    [SerializeField] private TMP_Text victoryText;
    [SerializeField] private Button mainMenuButton;

    private void Start()
    {
        mainMenuButton.onClick.AddListener(() => GameManager.Instance.ChangeState(GameState.MainMenu));
    }

    public void ShowWinner(string winnerName)
    {
        victoryText.text = $"{winnerName} WON THE GAME!";
    }
}
