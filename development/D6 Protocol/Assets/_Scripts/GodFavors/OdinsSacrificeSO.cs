using UnityEngine;

[CreateAssetMenu(menuName = "Orlog/GodFavors/Odin's Sacrifice")]
public class OdinsSacrificeSO : GodFavorSO
{
    public override bool RequiresPlayerInput => true;

    public override string Execute(GodFavorContext context)
    {
        int sacrificed = context.InputValue;
        int gainedTokens = sacrificed * context.SelectedOption.Value;
        context.Owner.ChangeHealth(-sacrificed);
        context.Owner.FavorTokens += gainedTokens;
        return $"-{sacrificed} Health, +{gainedTokens} Tokens";
    }
}
