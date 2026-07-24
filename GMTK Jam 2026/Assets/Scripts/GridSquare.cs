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
    STRAYTIME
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
    GateType gateType = GateType.EQUAL;
    public float GateValue = -1; 
    enum GateType
    {
        EQUAL,
        NEQUAL,
        LESS,
        GREATER,
    }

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
            string gateValueString = Element.Substring(3, Element.Length - 3);
            float.TryParse(gateValueString, out GateValue);
        }

        OnSquareUpdated?.Invoke(this);
    }

    public bool EvaluateGate(float input)
    {
        bool result; 
        switch (gateType)
        {
            case GateType.EQUAL:
                result = input == GateValue;
                break; 
            case GateType.NEQUAL:
                result = input != GateValue;
                break;
            case GateType.LESS:
                result = input < GateValue;
                break;
            case GateType.GREATER:
                result = input > GateValue;
                break;
            default:
                result = false;
                break;
        }
        //if (!result) Visual.GateBump(); 
        return result;
    }
}
