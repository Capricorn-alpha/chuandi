using UnityEngine;
using System.Collections.Generic;

public enum HackCellType 
{
    Empty,
    Start,
    End,
    Blocked,
    Error,
    Module
}

public enum HackStepResult
{
    None,
    Added,
    Removed,
    Error,
    Completed
}

public class HackMatrix
{
    public int Width { get; private set; }
    public int Height { get; private set; }

    public List<Vector2Int> Path { get; private set; } = new List<Vector2Int>();
    public bool IsComplete { get; private set; }

    //路径有没有经过自爆模块
    public bool HasPassedModule => Path.Exists(pos => GetCell(pos) == HackCellType.Module);

    HackCellType[,] cells;

    public HackMatrix(HackPuzzleData puzzle)
    {
        var rows = puzzle.GetRows();
        Width = rows[0].Length;
        Height = rows.Length;
        cells = new HackCellType[Width, Height];

        var start = Vector2Int.zero;

        for(int y = 0; y < Height; y++)
        {
            for(int x = 0; x < Width && x < rows[y].Length; x++)
            {
                cells[x, y] = ToCellType(rows[y][x]);
                if (cells[x, y] == HackCellType.Start)
                    start = new Vector2Int(x, y);
            }
        }
        Path.Add(start);
    }

    HackCellType ToCellType(char c)
    {
        switch (c)
        {
            case 'S': return HackCellType.Start;
            case 'E': return HackCellType.End;
            case 'X': return HackCellType.Error;
            case '#': return HackCellType.Blocked;
            case 'B': return HackCellType.Module;
            default: return HackCellType.Empty;
        }
    }

    public HackCellType GetCell(Vector2Int pos)
    {
        return cells[pos.x, pos.y];
    }

    public HackStepResult TryStep(Vector2Int pos)
    {
        if(IsComplete || !IsInside(pos)) return HackStepResult.None;

        //退回上一步
        if(Path.Count > 1 && pos == Path[Path.Count - 2])
        {
            Path.RemoveAt(Path.Count - 1);
            return HackStepResult.Removed;
        }

        //只能走相邻的格子，不能重复经过同一个格子
        var dir = pos - Path[Path.Count - 1];
        if(Mathf.Abs(dir.x) + Mathf.Abs(dir.y) != 1) return HackStepResult.None;
        if (Path.Contains(pos)) return HackStepResult.None;

        var cell = GetCell(pos);

        if(cell == HackCellType.Blocked) return HackStepResult.None;
        if(cell == HackCellType.Error) return HackStepResult.Error;

        Path.Add(pos);

        if(cell == HackCellType.End)
        {
            IsComplete = true;
            return HackStepResult.Completed;
        }

        return HackStepResult.Added;
    }

    //松开鼠标或者碰到错误节点时，重置路径
    public void ResetPath()
    {
        Path.RemoveRange(1, Path.Count - 1);
        IsComplete = false;
    }

    //防止玩家鼠标越界拖动，导致路径错误
    bool IsInside(Vector2Int pos)
    {
        return pos.x >= 0 && pos.x < Width && pos.y >= 0 && pos.y < Height;
    }
}
