using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Orlog/GodFavors/Odin's Sacrifice")]
public class OdinsSacrificeSO : GodFavorSO
{
    public override bool RequiresPlayerInput => true;

    public override string Execute(GodFavorContext context)
    {
        int maxSacrifice = Math.Max(0, context.Owner.Health - 1);
        int sacrificed = Math.Clamp(context.InputValue, 0, maxSacrifice);
        int gainedTokens = sacrificed * context.SelectedOption.Value;

        context.Owner.ChangeHealth(-sacrificed);
        context.Owner.FavorTokens += gainedTokens;

        return $"-{sacrificed} Health, +{gainedTokens} Tokens";
    }
}
