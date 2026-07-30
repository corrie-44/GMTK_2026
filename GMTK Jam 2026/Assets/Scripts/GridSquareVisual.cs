using UnityEngine;
using MoreMountains.Feedbacks;
using UnityEngine.EventSystems;
using TMPro;
public class GridSquareVisual : MonoBehaviour
{
    private GridSquare _gridSqaure;
    public GridSquare GridSquare => _gridSqaure;
    //[SerializeField] PaletteSO ColorPalette; 
    [SerializeField] GameObject hoverVisual;
    [SerializeField] private TMP_Text goalText;
    [SerializeField] private GameObject goalParent;
    [SerializeField] private Transform diodeVisual;
    [SerializeField] private GameObject splitterVisual;
    [SerializeField] private GameObject gateObject;
    [SerializeField] private TMP_Text gateText; 
    [SerializeField] private MMF_Player diodeFeedbacks;
    [SerializeField] private MMF_Player gateFeedbacks;
    [SerializeField] private GameObject wallVisual;
    [SerializeField] private GameObject buttonVisual;
    
    public void Init(GridSquare gridSquare)
    {
        _gridSqaure = gridSquare;
        _gridSqaure.OnSquareUpdated += UpdateSquareVisual;
        _gridSqaure.Visual = this;
        goalParent.SetActive(false);
        diodeVisual.gameObject.SetActive(false);
        splitterVisual.SetActive(false);
        gateObject.SetActive(false);
        wallVisual.SetActive(false);
        buttonVisual.SetActive(false);
    }


    public void UpdateSquareVisual(GridSquare square)
    {
        if(GridSquare.SquareType == GridSquareType.GOAL)
        {
            goalText.text = square.Element.Substring(1);
            goalParent.SetActive(true);
        }

        if(GridSquare.SquareType == GridSquareType.DIODE)
        {
            //Quaternion forwardRot = Quaternion.LookRotation(new Vector3(GridSquare.DiodeDirection.x, 0, GridSquare.DiodeDirection.y), Vector3.down);
            Vector3 dir = new Vector3(GridSquare.DiodeDirection.x, 0, GridSquare.DiodeDirection.y);
            if (dir.x != 0) dir *= -1; //Don't know why, just go with it
            Quaternion fromTo = Quaternion.FromToRotation(diodeVisual.forward, dir);
            diodeVisual.rotation *= fromTo; 
            diodeVisual.gameObject.SetActive(true);
        }

        if(GridSquare.SquareType == GridSquareType.SPLITTER)
        {
            splitterVisual.SetActive(true);
        }

        if(GridSquare.SquareType == GridSquareType.GATE)
        {
            gateObject.SetActive(true);
            gateText.text = square.Element.Substring(2, square.Element.Length - 2);
            if (square.gateType == GateType.COLOR) gateText.color = GameManager.Instance.Palette.Colors[(int)square.GateValue];
        }

        if(GridSquare.SquareType == GridSquareType.WALL)
        {
            wallVisual.SetActive(true);
        }

        if(GridSquare.SquareType == GridSquareType.BUTTON)
        {
            buttonVisual.SetActive(true);
        }

        if (GridSquare.SquareType == GridSquareType.FUNC)
        {
            gateObject.SetActive(true);
            gateText.text = square.Element.Substring(2, square.Element.Length - 2);
            //if (square.gateType == GateType.COLOR) gateText.color = GameManager.Instance.Palette.Colors[(int)square.GateValue];
        }
    }

    public void SetHover(bool hover)
    {
        hoverVisual.SetActive(hover);
    }

    public void DiodeBump()
    {
        diodeFeedbacks.PlayFeedbacks(); 
    }

    public void GateBump()
    {
        gateFeedbacks.PlayFeedbacks(); 
    }

    public void ToggleWall(bool toggle)
    {
        wallVisual.SetActive(toggle);
    }
}
