using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerInfo : MonoBehaviour
{
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private HealthBar healthBar;
    [SerializeField] private TMP_Text favorTokenText;
    [SerializeField] private Transform diceLayout;
    [SerializeField] private Die diePrefab;
    [SerializeField] private Image frameImage;

    private Player boundPlayer;

    public void SetActiveTurn(bool isActive)
    {
        if (frameImage != null)
            frameImage.color = isActive ? Color.yellow : Color.gray;
    }

    public void Bind(Player player)
    {
        Unbind();
        boundPlayer = player;
        if (boundPlayer == null) return;

        nameText.text = boundPlayer.Name;
        healthBar.SetHealth(boundPlayer.Health, boundPlayer.MaxHealth);
        favorTokenText.text = boundPlayer.FavorTokens.ToString();

        boundPlayer.OnHealthChanged += HandleHealthChanged;
        boundPlayer.OnFavorTokensChanged += HandleTokensChanged;
        boundPlayer.OnDiceChanged += RefreshDice;
        RefreshDice();
    }

    private void Unbind()
    {
        if (boundPlayer == null) return;
        boundPlayer.OnHealthChanged -= HandleHealthChanged;
        boundPlayer.OnFavorTokensChanged -= HandleTokensChanged;
        boundPlayer.OnDiceChanged -= RefreshDice;
        boundPlayer = null;
    }

    private void HandleHealthChanged(int current, int max) => healthBar.SetHealth(current, max);
    private void HandleTokensChanged(int tokens) => favorTokenText.text = tokens.ToString();

    private void RefreshDice()
    {
        for (int i = diceLayout.childCount - 1; i >= 0; i--)
        {
            Destroy(diceLayout.GetChild(i).gameObject);
        }

        if (boundPlayer == null) return;

        foreach (DieInstance dieData in boundPlayer.Dice)
        {
            if (dieData.IsSelected)
            {
                Die die = Instantiate(diePrefab, diceLayout);
                die.Bind(dieData, interactable: false);
            }
        }
    }

    private void OnDestroy() => Unbind();
}
