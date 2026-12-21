using UnityEngine;

public class DieInstance
{
    public DieData Definition { get; }
    public DieFace CurrentFace { get; private set; }
    public bool IsSelected { get; set; }
    public bool IsLocked { get; set; }

    public DieInstance(DieData definition)
    {
        Definition = definition;
    }

    public void Roll()
    {
        if (IsLocked || IsSelected) return;
        CurrentFace = Definition.Faces[Random.Range(0, Definition.Faces.Length)];
    }
}
