using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FavorResolutionView : View
{
    [SerializeField] private TMP_Text favorTitleText;
    [SerializeField] private TMP_Text effectText;
    [SerializeField] private Image iconImage;
    [SerializeField] private Button nextButton;

    public void Show(GodFavor favor, string resultText)
    {
        favorTitleText.text = $"{favor.Name} ({favor.Owner.Name})";
        effectText.text = resultText;

        if (iconImage != null && favor.Data.Icon != null)
            iconImage.sprite = favor.Data.Icon;

        nextButton.onClick.RemoveAllListeners();
        nextButton.onClick.AddListener(() => {
            if(GameManager.Instance.Player1.Health <= 0 || GameManager.Instance.Player2.Health <= 0)
            {
                GameManager.Instance.EndRound();
            }
            else
            {
                GameManager.Instance.ResolveNextGodFavor();

            }
        });
    }
}
