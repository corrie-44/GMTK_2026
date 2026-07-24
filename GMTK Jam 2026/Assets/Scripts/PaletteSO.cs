using UnityEngine;

[CreateAssetMenu(fileName = "PaletteSO", menuName = "Scriptable Objects/PaletteSO")]
public class PaletteSO : ScriptableObject
{
    public Color[] Colors = new Color[7]; 
}
