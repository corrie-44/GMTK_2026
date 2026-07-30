using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq; 
public enum GridSquareType
{
    EMPTY,
    BASIC,
    START,
    GOAL,
    DIODE,
    GATE,
    SPLITTER,
    COLORCHANGER,
    STRAYTIME,
    WALL,
    BUTTON,
    FUNC,
}
public enum GateType
{
    EQUAL,
    NEQUAL,
    LESS,
    GREATER,
    COLOR,
}

public enum FuncType
{
    ADD,
    SUB,
    MULT,
    DIV,
    MOD
}
public class GridSquare
{
    private Vector2Int _gridPosition;
    public Vector2Int GridPosition => _gridPosition;

    private GridSquareType _squareType = GridSquareType.BASIC; 
    public GridSquareType SquareType => _squareType;

    public Action<GridSquare> OnSquareUpdated;

    public Color DebugColor = Color.black;

    public GridSquareVisual Visual;

    public List<TimeBundle> Bundles = new(); 
    public TimeBundle bundle => GetBundle();

    //Special characteristics 
    public string Element;
    public int GoalValue = -1;
    public Vector2Int DiodeDirection = Vector2Int.zero;
    public int SplitterID = -1;
    public GateType gateType = GateType.EQUAL;
    public float GateValue = -1;
    public FuncType funcType = FuncType.ADD;
    public float funcValue = -1; 

    public int WallID = -1;
    public bool WallActive = false; 
    public int ButtonID = -1; 

    TimeBundle GetBundle()
    {
        if (Bundles.Count == 0) return null;
        return Bundles.FirstOrDefault(b => b.Alive);
        //return Bundles[0];
    }

    public GridSquare(Vector2Int gridPosition)
    {
        _gridPosition = gridPosition;
    }

    public void SetType(GridSquareType type)
    {
        _squareType = type;
        
        if (type == GridSquareType.GOAL) int.TryParse(Element.Substring(1), out GoalValue);

        if(type == GridSquareType.DIODE)
        {
            string compassDirection = Element.Substring(2, 1);
            switch (compassDirection)
            {
                case "N":
                    DiodeDirection = new Vector2Int(0,1); 
                    break;
                case "E":
                    DiodeDirection = new Vector2Int(-1, 0);
                    break;
                case "S":
                    DiodeDirection = new Vector2Int(0, -1);
                    break;
                case "W":
                    DiodeDirection = new Vector2Int(1, 0);
                    break;
                default:
                    break;
            }
        }

        if(type == GridSquareType.SPLITTER)
        {
            string splitterIDstring = Element.Substring(2, 1);
            int.TryParse(splitterIDstring, out SplitterID);
        }

        if(type == GridSquareType.GATE)
        {
            string equalityString = Element.Substring(2, 1);
            if (equalityString == "=") gateType = GateType.EQUAL;
            else if (equalityString == "!") gateType = GateType.NEQUAL;
            else if (equalityString == "<") gateType = GateType.LESS;
            else if (equalityString == ">") gateType = GateType.GREATER;
            else if (equalityString == "c") gateType = GateType.COLOR; 
            string gateValueString = Element.Substring(3, Element.Length - 3);
            if(float.TryParse(gateValueString, out GateValue)){}
            else
            {
                GateValue = "roygbiv".IndexOf(gateValueString);
            }
        }

        if(type == GridSquareType.WALL)
        {
            string wallIDString = Element.Substring(2, 1);
            int.TryParse(wallIDString, out WallID);
            WallActive = true; 
        }

        if (type == GridSquareType.BUTTON)
        {
            string buttonIDstring = Element.Substring(2, 1);
            int.TryParse(buttonIDstring, out ButtonID);
        }

        if(type == GridSquareType.FUNC)
        {
            string funcString = Element.Substring(2, 1);
            if (funcString == "+") funcType = FuncType.ADD;
            else if (funcString == "-") funcType = FuncType.SUB;
            else if (funcString == "x") funcType = FuncType.MULT;
            else if (funcString == "/") funcType = FuncType.DIV;
            else if (funcString == "%") funcType = FuncType.MOD;
            string funcValueString = Element.Substring(3, Element.Length - 3);
            if (float.TryParse(funcValueString, out funcValue)) { }
        }

        OnSquareUpdated?.Invoke(this);
    }

    public bool EvaluateGate(TimeBundleData data)
    {
        bool result; 
        switch (gateType)
        {
            case GateType.EQUAL:
                result = data.Time == GateValue;
                break; 
            case GateType.NEQUAL:
                result = data.Time != GateValue;
                break;
            case GateType.LESS:
                result = data.Time < GateValue;
                break;
            case GateType.GREATER:
                result = data.Time > GateValue;
                break;
            case GateType.COLOR:
                result = data.Priority == GateValue;
                break;
            default:
                result = false;
                break;
        }
        //if (!result) Visual.GateBump(); 
        return result;
    }

    public float Func(float input)
    {
        float output = input; 
        switch (funcType)
        {
            case FuncType.ADD:
                output += funcValue; 
                break;
            case FuncType.SUB:
                output -= funcValue; 
                break;
            case FuncType.MULT:
                output *= funcValue; 
                break;
            case FuncType.DIV:
                output = output / funcValue; 
                break;
            case FuncType.MOD:
                output = output % funcValue; 
                break;
            default:
                break;
        }
        return output; 
    }

    public void ToggleWall( bool toggle)
    {
        WallActive = toggle;
        Visual.ToggleWall(toggle);
    }
}
