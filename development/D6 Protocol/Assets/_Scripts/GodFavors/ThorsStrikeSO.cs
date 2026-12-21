using UnityEngine;

[CreateAssetMenu(menuName = "Orlog/GodFavors/Thor's Strike")]
public class ThorsStrikeSO : GodFavorSO
{
    public override string Execute(GodFavorContext context)
    {
        context.Opponent.ChangeHealth(-context.SelectedOption.Value);
        return $"{context.Opponent.Name}: -{context.SelectedOption.Value} Health";
    }
}
