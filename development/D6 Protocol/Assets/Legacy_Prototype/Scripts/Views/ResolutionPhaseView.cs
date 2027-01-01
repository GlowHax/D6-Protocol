using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ResolutionPhaseView : View
{
    [SerializeField] private Button applyButton;
    [SerializeField] private Button nextButton;

    [SerializeField] private Die diePrefab;

    public void Apply()
    {
        GameManager.Instance.ApplyRoundResults();

        applyButton.interactable = false;
        applyButton.gameObject.SetActive(false);
        nextButton.gameObject.SetActive(true);
    }

    public void Next()
    {
        if(GameManager.Instance.FavorsInResolvingOrder.Count > 0)
        {
            GameManager.Instance.ResolveNextGodFavor();
        }
        else
        {
            GameManager.Instance.EndRound();
        }
    }
}