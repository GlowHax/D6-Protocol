using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class OdinsSacrificeView : View
{
    public TMP_Text TitleText;
    public Slider _Slider;
    public TMP_Text HPCounterText;
    public TMP_Text FavorTokenCounterText;
    public Button NextButton;

    private int tokensPerHealth = 1;

    public void Init(GodFavor favor, Action<int> onConfirm)
    {
        Player owner = favor.Owner;
        tokensPerHealth = favor.SelectedOption.Value;

        TitleText.text = $"Odin's Sacrifice ({owner.Name})";

        _Slider.wholeNumbers = true;
        _Slider.minValue = 0;
        _Slider.maxValue = Math.Max(0, owner.Health - 1);
        _Slider.value = 0;

        _Slider.onValueChanged.RemoveAllListeners();
        _Slider.onValueChanged.AddListener(_ => UpdateCounters());
        UpdateCounters();

        NextButton.onClick.RemoveAllListeners();
        NextButton.interactable = true;
        NextButton.onClick.AddListener(() =>
        {
            NextButton.interactable = false; // schützt vor Doppelklick
            onConfirm?.Invoke((int)_Slider.value);
        });
    }

    public void UpdateCounters()
    {
        int sacrificed = (int)_Slider.value;
        int gained = sacrificed * tokensPerHealth;

        HPCounterText.text = $"-{sacrificed} O2";
        FavorTokenCounterText.text = $"+{gained} Tokens";
    }
}