using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EndOfRoundView : View
{
    [SerializeField] private Button nextButton;
    [SerializeField] private TMP_Text titleText;

    private void Start()
    {
        GameManager.Instance.FavorsInResolvingOrder.Clear();
        UpdateVisuals();
    }

    public void StartNextRound()
    {
        GameManager.Instance.EndRound();
    }

    private void UpdateVisuals()
    {
        titleText.text = $"Final results of Round {GameManager.Instance.RoundCounter}";
    }
}