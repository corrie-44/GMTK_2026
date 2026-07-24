using UnityEngine;
using UnityEngine.UI; 
public class UIColorReference : MonoBehaviour
{
    public Image[] images = new Image[7];
    private void Start()
    {
        for (int i = 0; i < images.Length; i++)
        {
            images[i].color = GameManager.Instance.Palette.Colors[i];
        }
    }
}
