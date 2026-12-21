using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


[Serializable]
[CreateAssetMenu(fileName = "New GodFavorData", menuName = "GodFavorData")]
public class GodFavorData : ScriptableObject
{
    public string Name;
    public FavorOption[] Options = new FavorOption[3];
    public int Priority;
    public ResolveEffect EffectResolutionTime;
    [Multiline(8)] public string Description;
    public View view;
}

