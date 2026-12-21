using System;
using UnityEngine;

public enum ResolveEffect
{
    BeforeResolutionPhase,
    AfterResolutionPhase
}

[Serializable]
public class FavorOption
{
    public int Cost;
    public int Value;
    public string ButtonText;
}

public class GodFavorContext
{
    public Player Owner;
    public Player Opponent;
    public FavorOption SelectedOption;
    public CombatContext Combat; // null in BeforeResolution, filled in Resolution (or before!)
    public int InputValue;
}

public abstract class GodFavorSO : ScriptableObject
{
    public string Name;
    public Sprite Icon;
    public FavorOption[] Options = new FavorOption[3];
    public int Priority;
    public ResolveEffect EffectResolutionTime;
    [Multiline(5)] public string Description;

    public virtual bool RequiresPlayerInput => false;

    /// <summary>
    /// executes the effect and gives back a short UI-text (e. g. "+4 Health").
    /// </summary>
    public abstract string Execute(GodFavorContext context);
}