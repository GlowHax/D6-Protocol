using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
[CreateAssetMenu(fileName = "New DieData", menuName = "DieData")]
public class DieData : ScriptableObject
{
    public int ID;
    public DieFace[] Faces = new DieFace[6];
}
