using UnityEngine;

[CreateAssetMenu(menuName = "Orlog/GodFavors/Idunn's Rejuvenation")]
public class IdunnsRejuvenationSO : GodFavorSO
{
    public override string Execute(GodFavorContext context)
    {
        int previous = context.Owner.Health;
        context.Owner.ChangeHealth(context.SelectedOption.Value);
        int healed = context.Owner.Health - previous;
        return $"+{healed} Health";
    }
}
