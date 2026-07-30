using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using System.Linq;
using UnityEngine.Events; 

public class PathNode
{
    public GridSquare Square; 
    public PathNode From;
    public PathNode To; 
    public PathNode(GridSquare square, PathNode from)
    {
        Square = square;
        From = from;
    }
}

public class PathInfo
{
    public TimeBundle PathBundle;
    public List<PathNode> Nodes;
    public PathNode LastNode => Last();
    public PathNode SecondLast => Last(2);

    public PathInfo(TimeBundle bundle, GridSquare startSquare)
    {
        PathBundle = bundle;
        Nodes = new();
        AddNode(startSquare);
    }

    public void AddNode(GridSquare square)
    {
        PathNode node = new PathNode(square, Last());
        if (LastNode != null) LastNode.To = node;
        Nodes.Add(node);
    }

    public void RemoveNodeFrom(GridSquare square)
    {
        int index = Nodes.FindIndex(n => n.Square == square);
        if(index >= 0)
        {
            int range = Nodes.Count - index;
            Nodes.RemoveRange(index, range);
        }
        
    }

    private PathNode Last(int from = 1)
    {
        if (Nodes.Count < from) return null;
        return Nodes[Nodes.Count - from];
    }
}

public class BoardManager : Singleton<BoardManager>
{
    [SerializeField] private Transform boardParent;
    [SerializeField] private GameObject gridTilePrefab;
    [SerializeField] private TimeBundle timeBundlePrefab; 
    [SerializeField] private float cellSize = 1;
    [SerializeField] private AnimationCurve moveCurve;
    [SerializeField] private float stepTime = 1;

    public UnityEvent OnLevelReset; 

    [Header("Data")]
    List<Level> _levels; 
    public TextAsset levelData;
    public int levelIndex;

    private int _activeLevelIndex;

    public List<TimeBundle> TimeBundles = new(); 
    //public List<Vector2Int> SpawnPositions = new(); 
    private Board _board; 
    public Board Board => _board;

    GridSquare _hoverSquare;

    Camera mainCam;

    List<GridSquareVisual> gridCells = new();

    bool _drawingPath = false;
    PathInfo _activePath;

    private bool _isPlaying = false;
    public bool IsPlaying => _isPlaying; 

    void Start()
    {
        mainCam = Camera.main;

        _levels = LevelReader.GetLevels(levelData);

        CreateLevel(levelIndex);
    }

    public void RefreshLevel()
    {
        StopAllCoroutines(); 
        _isPlaying = false;

        foreach(GridSquare square in Board.Cells.Values)
        {
            square.Bundles.Clear(); 
        }

        for (int i = 0; i < TimeBundles.Count; i++)
        {
            TimeBundles[i].Refresh(); 
        }
        OnLevelReset?.Invoke(); 
    }

    public void CreateLevel(int index)
    {
#if UNITY_EDITOR
        _levels = LevelReader.GetLevels(levelData);
#endif
        _isPlaying = false; 
        _activeLevelIndex = index; 

        //Destroy bundles
        for(int i = TimeBundles.Count - 1; i >= 0; i--)
        {
            Destroy(TimeBundles[i].gameObject);
        }
        TimeBundles.Clear();

        for (int i = gridCells.Count - 1; i >= 0; i--)
        {
            Destroy(gridCells[i].gameObject);
        }
        gridCells.Clear();

        Level activeLevel = _levels[index];

        _board = new Board(activeLevel.Width, activeLevel.Height, cellSize, GenerationScheme.Filled);

        for (int x = 0; x < activeLevel.Width; x++)
        {
            for (int y = 0; y < activeLevel.Height; y++)
            {
                // 0,0 is 0,3 in tile grid coords 
                // 1,0 is 1,3
                // 2,1 is 2,2
                // x stays the same
                // x, 3-y 
                int listIndex = y * activeLevel.Width + x;
                Vector2Int gridCoord = new Vector2Int(x, (activeLevel.Height - 1) - y);
                //Vector2Int gridCoord = new Vector2Int((activeLevel.Width - 1) - x, (activeLevel.Height - 1) - y);
                // Vector2Int gridCoord = new Vector2Int(x, y);

                string element = activeLevel.Elements[listIndex];
                _board.Cells[gridCoord].Element = element;
            }
        }

        foreach (GridSquare square in _board.Cells.Values)
        {
            if (square.Element != "0")
            {
                GridSquareVisual visual = Instantiate(gridTilePrefab, boardParent).GetComponent<GridSquareVisual>();
                visual.transform.position = Board.GridToWorldPosition(square.GridPosition);
                visual.Init(square);
                gridCells.Add(visual);

                if ("roygbiv".Contains(square.Element[0]))
                {
                    TimeBundle tb = Instantiate(timeBundlePrefab, Board.GridToWorldPosition(square.GridPosition), Quaternion.identity);
                    TimeBundles.Add(tb);
                    int.TryParse(square.Element.Substring(1), out int timeValue);
                    int priority = "roygbiv".IndexOf(square.Element[0]);
                    tb.BundleData = new TimeBundleData(timeValue, priority, square);
                    square.Bundles.Add(tb);
                }

                if (square.Element.Contains("*"))
                {
                    square.SetType(GridSquareType.GOAL);
                }

                if (square.Element.Contains("%")) //Special Tile
                {
                    if(square.Element.Substring(1, 1) == "d")
                    {
                        square.SetType(GridSquareType.DIODE);
                    }

                    if(square.Element.Substring(1,1) == "s")
                    {
                        square.SetType(GridSquareType.SPLITTER);
                    }

                    if(square.Element.Substring(1,1) == "g")
                    {
                        square.SetType(GridSquareType.GATE);
                    }

                    if(square.Element.Substring(1,1) == "w")
                    {
                        square.SetType(GridSquareType.WALL);
                    }

                    if (square.Element.Substring(1, 1) == "b")
                    {
                        square.SetType(GridSquareType.BUTTON);
                    }

                    if (square.Element.Substring(1, 1) == "f")
                    {
                        square.SetType(GridSquareType.FUNC);
                    }
                }
            }
        }

        RefreshLevel(); 
        //OnLevelReset?.Invoke(); 
    }

    public void ResetCurrentLevel()
    {
        StopAllCoroutines();
        CreateLevel(_activeLevelIndex);
    }

    public void NextLevel()
    {
        StopAllCoroutines();
        _activeLevelIndex = _activeLevelIndex + 1;
        _activeLevelIndex = Mathf.Min(_activeLevelIndex, _levels.Count - 1);
        if (_activeLevelIndex >= _levels.Count) return; 
        CreateLevel(_activeLevelIndex);
    }

    public void PreviousLevel()
    {
        StopAllCoroutines();
        _activeLevelIndex = _activeLevelIndex - 1;
        _activeLevelIndex = Mathf.Max(_activeLevelIndex, 0);
        //if (_activeLevelIndex < _levels.Count) return;
        CreateLevel(_activeLevelIndex);
    }

    private void Update()
    {
        UpdateHoveredSquare();

        if (Input.GetKeyDown(KeyCode.R))
        {
            ResetCurrentLevel();
        }

        if (_isPlaying) return; 

        if (Input.GetMouseButtonDown(0))
        {
            if(_hoverSquare != null && _hoverSquare.bundle != null) //If you click on a bundle
            {
                _drawingPath = true;
                _activePath = new PathInfo(_hoverSquare.bundle, _hoverSquare);
                _hoverSquare.bundle.pathInfo = _activePath;
                _activePath.PathBundle.UpdatePath(_activePath);
            }
            else if (_hoverSquare != null && _hoverSquare.bundle == null) //If you click on a path
            {
                List<TimeBundle> bundlesWithPaths = new(); 
                foreach (TimeBundle tb in TimeBundles)
                {
                    if (tb == null) continue;
                    if (tb.pathInfo == null) continue;
                    if (tb.pathInfo.Nodes.Count < 1) continue;
                    if (tb.pathInfo.Nodes.Exists(n => n.Square == _hoverSquare))
                    {
                        bundlesWithPaths.Add(tb); 
                        
                    }
                }

                if(bundlesWithPaths.Count == 1)
                {
                    _activePath = bundlesWithPaths[0].pathInfo;
                    _drawingPath = true;
                    _activePath.RemoveNodeFrom(_hoverSquare);
                    _activePath.AddNode(_hoverSquare);
                    _activePath.PathBundle.UpdatePath(_activePath);
                }
                else if(bundlesWithPaths.Count > 1)
                {
                    _activePath = bundlesWithPaths.OrderBy(n => n.BundleData.Priority).ToList()[0].pathInfo;
                    _drawingPath = true;
                    _activePath.RemoveNodeFrom(_hoverSquare);
                    _activePath.AddNode(_hoverSquare);
                    _activePath.PathBundle.UpdatePath(_activePath);
                }
                
            }

            
        }

        if (Input.GetMouseButtonUp(0))
        {
            _drawingPath = false; 
        }
    }

    void UpdateHoveredSquare()
    {
        Ray mouseRay = mainCam.ScreenPointToRay(Input.mousePosition);
        Plane groundPlane = new Plane(Vector3.up, 0);
        groundPlane.Raycast(mouseRay, out float distance);
        Vector3 intersectPoint = mouseRay.origin + mouseRay.direction * distance;

        bool valid = Board.Cells.TryGetValue(Board.WorldToGridPosition(intersectPoint), out GridSquare square);
        // GridSquareVisual visual = Board.Cells[Board.WorldToGridPosition(intersectPoint)].Visual;

        //Skip orthoganal square if the mouse is moving at an angle, to allow diagonal dragging
        if (valid && _hoverSquare != null)
        {
            Vector3 delta = _hoverSquare.Visual.transform.position - square.Visual.transform.position;
            Vector3 mouseDelta = _hoverSquare.Visual.transform.position - intersectPoint;
            if (Board.GetOrthogonalNeighbours(_hoverSquare).Contains(square))
            {
                float dot = Vector3.Dot(delta.normalized, mouseDelta.normalized);
                if (Mathf.Abs(dot) < 0.9f)
                {
                    return;
                }
            }
        }
        
        if (!valid)
        {
            if (_hoverSquare != null && _hoverSquare.Visual != null)
               _hoverSquare.Visual.SetHover(false);
            _hoverSquare = null; 
            return;
        }

        if(square != _hoverSquare)
        {
            if(_hoverSquare != null && _hoverSquare.Visual != null)
                _hoverSquare.Visual.SetHover(false);

            GridSquare lastSquare = _hoverSquare; 
            //if (_hoverSquare == null) return; 
            _hoverSquare = square;

            if (_hoverSquare != null && _hoverSquare.Visual != null)
                _hoverSquare.Visual.SetHover(true);

            HoveredSquareChanged(lastSquare); 
        }
    }

    void HoveredSquareChanged(GridSquare lastSquare)
    {
        if (Input.GetMouseButton(0) && _drawingPath && !_isPlaying)
        {
            if (_hoverSquare.Element == "0") return; 
            if (_activePath.LastNode == null) return; 

            

            if (Board.GetNeighbours(_activePath.LastNode.Square).Contains(_hoverSquare))
            {
                //Erase if retracing steps 
                if(_activePath.Nodes.Count > 1 && _hoverSquare == _activePath.SecondLast.Square)
                {
                    _activePath.RemoveNodeFrom(_activePath.LastNode.Square);
                    _activePath.PathBundle.UpdatePath(_activePath);
                    return; 
                }

                //Don't draw over previous line
                if (_activePath.Nodes.Any(n => n.Square == _hoverSquare))
                {
                    return;
                }

                //Don't go over wrong direction diodes
                if (_hoverSquare.SquareType == GridSquareType.DIODE)
                {
                    Vector2Int delta = _hoverSquare.GridPosition - lastSquare.GridPosition;
                    if (Vector2.Dot(delta, _hoverSquare.DiodeDirection) <= 0)
                    {
                        _hoverSquare.Visual.DiodeBump(); 
                        return;
                    }
                }


                _activePath.AddNode(_hoverSquare);
                _activePath.PathBundle.UpdatePath(_activePath);
            }
            else
            {
                _drawingPath = false; 
            }
        }
    }

    public void ExecutePaths()
    {
        _isPlaying = true; 
        StartCoroutine(ExecutePathsCoroutine());
    }

    IEnumerator ExecutePathsCoroutine()
    {
        int index = 0;
        float timer = 0;
        float moveTime = stepTime;
        int outcome = 0; 
        while (outcome == 0)
        {
            //outcome = GameStatus();
            /*switch (outcome)
            {
                case 0:
                    break;
                case 1:
                    Debug.Log("WINNER");
                    LevelBeaten(); 
                    yield break;
                case -1:
                    Debug.Log("LOST");
                    RefreshLevel();
                    yield break;  
                default:
                    break;
            }
            */


            

            foreach (TimeBundle tb in TimeBundles)
            {
                yield return null;
                timer += Time.deltaTime;
                //if (!tb.CanMoveToNextNode()) continue; 
                if (tb.Alive)
                    tb.MovePath(moveCurve.Evaluate(timer / moveTime));
            }

            if(timer > moveTime)
            {
                foreach (TimeBundle tb in TimeBundles)
                {
                    if (tb.Alive)
                    {
                        //if(tb.CanMoveToNextNode())
                            tb.UpdateGridPosition();
                        //tb.AddTime(-1);
                    }
                }

                MergeCheck();
                SplitterCheck();
                ButtonCheck();
                FuncCheck(); 

                outcome = GameStatus();
                switch (outcome)
                {
                    case 0:
                        break;
                    case 1:
                        Debug.Log("WINNER");
                        LevelBeaten();
                        yield break;
                    case -1:
                        Debug.Log("LOST");
                        RefreshLevel();
                        yield break;
                    default:
                        break;
                }

                foreach (TimeBundle tb in TimeBundles)
                {
                    if (tb.Alive)
                    {
                        //if(tb.CanMoveToNextNode())
                        //tb.UpdateGridPosition();
                        //tb.AddTime(-1);
                    }
                }

                timer = 0;
                index++; 
            }
        }
    }

    void MergeCheck()
    {
        foreach (GridSquare square in Board.Cells.Values)
        {
            List<TimeBundle> livingBundles = square.Bundles.Where(tb => tb.Alive).ToList();
            if (livingBundles.Count > 1)
            {
                bool allSameFrom = true;
                foreach (TimeBundle t in livingBundles)
                {
                    foreach (TimeBundle tother in livingBundles)
                    {
                        if (t == tother) continue;
                        if (t.pathInfo.Nodes[t.BundleData.PathIndex].From != tother.pathInfo.Nodes[t.BundleData.PathIndex].From)
                            allSameFrom = false; 
                    }
                }

                if (allSameFrom) continue; 

                int max = livingBundles.Min(b => b.BundleData.Priority);
                TimeBundle activeBundle = livingBundles.First(b => b.BundleData.Priority == max);
                float sum = livingBundles.Sum(t => t.BundleData.Time);
                foreach(TimeBundle t in livingBundles)
                {
                    t.SetTime(Mathf.FloorToInt(sum / livingBundles.Count));
                    t.Eat(); 
                    //if (t == activeBundle) continue; 
                    if(t.BundleData.Priority > max)
                    {
                        //Debug.Log("here + " + t.BundleData.Time);
                        //activeBundle.Eat(); 

                        //activeBundle.AddTime(t.BundleData.Time + 1); //+1 to offset losing time, it feels wierd if 2 and 3 appear to merge to make 4
                        //t.AddTime(-t.BundleData.Time);
                    }
                }
            }
        }
    }

    void SplitterCheck()
    {
        List<GridSquare> splitterSquares = Board.Cells.Values.Where(s => s.SquareType == GridSquareType.SPLITTER).ToList();
        List<int> IDs = new(); 
        foreach(GridSquare square in splitterSquares)
        {
            foreach (GridSquare otherSquare in splitterSquares)
            {
                if (square == otherSquare) continue;
                if (IDs.Contains(square.SplitterID) || IDs.Contains(otherSquare.SplitterID)) continue;

                if (square.bundle != null && otherSquare.bundle != null)
                {
                    if (square.SplitterID == otherSquare.SplitterID)
                    {
                        IDs.Add(square.SplitterID);
                        //Split time values 
                        float avg = Mathf.Floor((square.bundle.BundleData.Time + otherSquare.bundle.BundleData.Time) / 2);
                        square.bundle.Eat();
                        square.bundle.SetTime(avg);

                        otherSquare.bundle.Eat();
                        otherSquare.bundle.SetTime(avg);
                    }
                }
            }
        }
    }

    void ButtonCheck()
    {
        List<GridSquare> buttonSquares = Board.Cells.Values.Where(s => s.SquareType == GridSquareType.BUTTON).ToList();
        List<GridSquare> wallSquares = Board.Cells.Values.Where(s => s.SquareType == GridSquareType.WALL).ToList();
        foreach(GridSquare button in buttonSquares)
        {
            if(button.bundle != null)
            {
                foreach(GridSquare wall in wallSquares)
                {
                    if (button.ButtonID == wall.WallID) wall.ToggleWall(false);
                }
            }
            else
            {
                foreach (GridSquare wall in wallSquares)
                {
                    if (button.ButtonID == wall.WallID) wall.ToggleWall(true);
                }
            }
        }
    }

    void FuncCheck()
    {
        List<GridSquare> funcSqures = Board.Cells.Values.Where(s => s.SquareType == GridSquareType.FUNC).ToList();
        foreach (GridSquare f in funcSqures)
        {
            foreach(TimeBundle tb in f.Bundles)
            {
                tb.Eat(); 
                tb.SetTime(f.Func(tb.BundleData.Time));
            }
        }
    }

    void LevelBeaten()
    {
        _isPlaying = false;
        StopAllCoroutines();
        StartCoroutine(LevelBeatenCoroutine());
    }

    IEnumerator LevelBeatenCoroutine()
    {
        yield return new WaitForSeconds(0.5f);
        NextLevel(); 
    }

    int GameStatus()
    {
        int status = 0; //0: game continues, 1: victory, -1: fail state 
        int numGoalSquares = Board.Cells.Values.Where(s => s.SquareType == GridSquareType.GOAL).Count();
       
        //If there are more bundles alive than there are goals, the game is still going
        if (TimeBundles.Where(t => t.Alive).Count() > numGoalSquares) return 0;

        //If there are no living bundles, the round is failed
        if (TimeBundles.Where(t => t.Alive).Count() == 0) return -1;

        int numGoalsSatisfied = 0; 
        foreach (GridSquare square in Board.Cells.Values)
        {
            if(square.SquareType == GridSquareType.GOAL && square.Bundles.Count > 0)
            {
                foreach(TimeBundle tb in square.Bundles)
                {
                    if (tb.Alive == false) continue;
                    if (tb.BundleData.Time == square.GoalValue)
                    {
                        numGoalsSatisfied += 1;
                    }
                }
            }
        }

        if (numGoalsSatisfied == numGoalSquares) return 1;

        //If everything is at the end of their paths
        if (TimeBundles.Where(t => t.pathInfo.Nodes[t.BundleData.PathIndex].To == null).Count() == TimeBundles.Count) return -1; 

        return status; 
    }


}
