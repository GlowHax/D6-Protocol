using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FavorPhaseView : View
{
    [SerializeField] private Button nextButton;
    [SerializeField] private Button[] favorOptionButtons = new Button[9];
    [SerializeField] private TMP_Text[] favorTitleTexts = new TMP_Text[3];

    [System.NonSerialized] private Player choosingPlayer;

    private void Start()
    {
        choosingPlayer = GameManager.Instance.BeginningPlayer;
        InitFavorSelection();
    }

    private void InitFavorSelection()
    {
        int difference = 0;
        for (int i = 0; i < choosingPlayer.Godfavors.Length; i++)
        {
            favorTitleTexts[i].text = choosingPlayer.Godfavors[i].Data.Name;
            for(int j = 0; j < choosingPlayer.Godfavors[i].Data.Options.Length; j++)
            {
                GodFavor favor = choosingPlayer.Godfavors[i];
                FavorOption option = favor.Data.Options[j];
                favorOptionButtons[j+difference].GetComponentInChildren<TMP_Text>().text = option.ButtonText;

                if(choosingPlayer.FavorTokens >= option.Cost || 
                    choosingPlayer.Godfavors[i].Data.EffectResolutionTime == ResolveEffect.AfterResolutionPhase)
                {
                    favorOptionButtons[j + difference].onClick.RemoveAllListeners();
                    favorOptionButtons[j + difference].onClick.AddListener(() =>
                    {
                        SelectOption(favor, option);
                        Next();
                    });
                    favorOptionButtons[j + difference].interactable = true;
                }
                else
                {
                    favorOptionButtons[j + difference].interactable = false;
                }
            }
            difference += 3;
        }
    }

    public void SelectOption(GodFavor favor, FavorOption option)
    {
        favor.SelectedOption = option;
        choosingPlayer.SelectedGodFavor = favor;
        GameManager.Instance.AddGodFavorToResolutionList(favor);
    }

    public void Next()
    {
        if(choosingPlayer == GameManager.Instance.BeginningPlayer)
        {
            if(choosingPlayer == GameManager.Instance.PlayerOrder.First.Value)
            {
                GameManager.Instance.SwitchActivePlayer();
            }
            choosingPlayer = GameManager.Instance.PlayerOrder.First.Value;
            InitFavorSelection();
        }
        else
        {
            GameManager.Instance.SwitchActivePlayer();
            GameManager.Instance.ResolveNextGodFavor();
        }
    }
}