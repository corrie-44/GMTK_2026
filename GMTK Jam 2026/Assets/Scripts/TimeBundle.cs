using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using TMPro;
using MoreMountains.Feedbacks;
using UnityEngine.UI; 
public class TimeBundleData
{
    public float Time;
    public int Priority;
    public Vector2Int GridPosition;
    public int PathIndex; 

    private float startTime;
    private int startPriority;
    private Vector2Int startPosition;
    public GridSquare StartSquare;

    public TimeBundleData(float time, int priority, GridSquare startSquare)
    {
        Time = time;
        Priority = priority;
        GridPosition = startSquare.GridPosition;
        PathIndex = 0; 
        
        StartSquare = startSquare;
        startTime = Time;
        startPriority = Priority;
        startPosition = GridPosition;
    }

    public void Reset()
    {
        PathIndex = 0; 
        Time = startTime;
        Priority = startPriority;
        GridPosition = StartSquare.GridPosition; 
    }
}

public class TimeBundle : MonoBehaviour
{
    public TimeBundleData BundleData;

    public List<Vector2Int> Moves;

    public LineRenderer lineRend;

    public PathInfo pathInfo;
    public TMP_Text timeDisplayText;
    public Renderer rend;
    public Image Image; 
    public GameObject visual;
    public MMF_Player eatFeedback; 

    //public List<Color> priorityColors = new();
    //public PaletteSO ColorPalette; 

    public bool Alive => BundleData.Time > 0;

    private void Start()
    {
        timeDisplayText.text = BundleData.Time.ToString();
        PaletteSO palette = GameManager.Instance.Palette; 
        Image.color = palette.Colors[BundleData.Priority];
        rend.material.color = palette.Colors[BundleData.Priority];
        lineRend.startColor = palette.Colors[BundleData.Priority];
        lineRend.endColor = palette.Colors[BundleData.Priority];
        lineRend.gameObject.SetActive(false);
        //Refresh(); 
        //lineRend.material.SetFloat("_Offset", BundleData.Priority);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            Move(); 
        }
    }

    public void UpdatePath(PathInfo pathInfo)
    {
        // Vector3[] positions = new Vector3[pathInfo.Nodes.Count]; 
        lineRend.gameObject.SetActive(true);
        lineRend.positionCount = pathInfo.Nodes.Count;
        var foo = pathInfo.Nodes.ToArray();
        Vector3[] positions = new Vector3[foo.Length];
        for (int i = 0; i < foo.Length; i++)
        {
            float offsetAmt = (float)BoardManager.Instance.TimeBundles.IndexOf(this) / (Mathf.Max(((float)BoardManager.Instance.TimeBundles.Count - 1),1));
            float t = Mathf.Lerp(-1, 1, offsetAmt);
            Vector3 offsetVector = (Vector3.forward + Vector3.right).normalized * t * 0.1f;
            Vector3 upVector = Vector3.up * 0.1f * (BundleData.Priority+1) / 7f; 
            Vector3 pos = BoardManager.Instance.Board.GridToWorldPosition(foo[i].Square.GridPosition) + upVector + offsetVector;
            //lineRend.SetPosition(i, pos);
            positions[i] = pos; 
        }
        lineRend.SetPositions(positions);
    }

    public void Move()
    {
        StartCoroutine(TakePath());
    }

    IEnumerator TakePath()
    {
        for (int i = 0; i < pathInfo.Nodes.Count - 1; i++)
        {
            yield return StartCoroutine(MoveCoroutine(
                pathInfo.Nodes[i].Square.Visual.transform.position,
                pathInfo.Nodes[i + 1].Square.Visual.transform.position));
            pathInfo.Nodes[i].Square.Bundles.Remove(this);
            pathInfo.Nodes[i + 1].Square.Bundles.Add(this);
        }
    }

    public IEnumerator MoveCoroutine(Vector3 start, Vector3 end)
    {
        float timer = 0; 
        while(timer < 1)
        {
            float t = timer / 1;
            transform.position = Vector3.Lerp(start, end, t);
            timer += Time.deltaTime;
            yield return null; 
        }
    }

    public void MovePath(float t)
    {
        if (pathInfo == null || pathInfo.Nodes.Count == 0) return; 
        if (BundleData.PathIndex >= pathInfo.Nodes.Count - 1) return;
        if (CanMoveToNextNode() == false) return;
        Vector3 start = pathInfo.Nodes[BundleData.PathIndex].Square.Visual.transform.position;
        Vector3 end = pathInfo.Nodes[BundleData.PathIndex + 1].Square.Visual.transform.position;
        transform.position = Vector3.Lerp(start, end, t);
    }

    public void UpdateGridPosition()
    {
        if (pathInfo == null || pathInfo.Nodes.Count == 0) return;
        if (BundleData.PathIndex >= pathInfo.Nodes.Count - 1) return;
        if (CanMoveToNextNode() == false) return; 
        pathInfo.Nodes[BundleData.PathIndex].Square.Bundles.Remove(this);
        pathInfo.Nodes[BundleData.PathIndex + 1].Square.Bundles.Add(this);
        //pathInfo.Nodes[i].bundle = null;
        //pathInfo.Nodes[i + 1].bundle = this;
        BundleData.GridPosition = pathInfo.Nodes[BundleData.PathIndex + 1].Square.GridPosition;
        BundleData.PathIndex++;
    }

    public bool CanMoveToNextNode()
    {
        bool canProgress = true;
        if (pathInfo == null || pathInfo.Nodes.Count == 0) return true; 
        PathNode node = pathInfo.Nodes.Find(n => n.Square.GridPosition == BundleData.GridPosition);
        
        PathNode next = node.To; 
        if(next != null)
        {
            if (next.Square.SquareType == GridSquareType.GATE)
                canProgress = next.Square.EvaluateGate(BundleData);
            if (next.Square.SquareType == GridSquareType.WALL)
                if(next.Square.WallActive) canProgress = false; 
        }
        return canProgress; 
    }

    public void SetTime(float time)
    {
        BundleData.Time = time;
        UpdateTime();
        
    }

    public void AddTime(float time)
    {
        BundleData.Time += time;
        UpdateTime(); 
    }

    private void UpdateTime()
    {
        timeDisplayText.text = BundleData.Time.ToString(); 
        if(BundleData.Time <= 0)
        {
            visual.SetActive(false);
        }
    }

    public void Eat()
    {
        eatFeedback.PlayFeedbacks(); 
    }

    public void Refresh()
    {
        BundleData.Reset();
        this.transform.position = BoardManager.Instance.Board.GridToWorldPosition(BundleData.GridPosition); 
        UpdateTime();
        visual.SetActive(true);
        BundleData.StartSquare.Bundles.Clear();
        BundleData.StartSquare.Bundles.Add(this);
    }
}
