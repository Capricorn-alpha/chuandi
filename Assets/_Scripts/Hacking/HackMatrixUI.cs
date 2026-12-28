using System;
using TMPro;
using UnityEngine;
using UnityEngine.Experimental.GlobalIllumination;
using UnityEngine.UI;

public class HackMatrixUI : MonoBehaviour
{
    [SerializeField] GameObject panel;
    [SerializeField] GridLayoutGroup grid;
    [SerializeField] HackCellUI cellPrefab;
    [SerializeField] Image timerFill;

    [SerializeField] Color pathColor = Color.cyan;
    [SerializeField] Color successColor = Color.green;
    [SerializeField] Color errorColor = Color.red;
    [SerializeField] Color moduleColor = new Color(1f, 0.55f, 0.1f);

    public Color PathColor => pathColor;
    public Color SuccessColor => successColor;
    public Color ErrorColor => errorColor;
    public Color ModuleColor => moduleColor;

    public event Action OnCompleted;
    public event Action OnFailed;

    HackMatrix matrix;
    HackCellUI[,] cells;
    bool isDragging;

    private void Awake()
    {
        panel.SetActive(false);
    }

    private void Update()
    {
        if(isDragging && !Input.GetMouseButton(0))
        {
            isDragging = false;
            matrix.ResetPath();
            Refresh(pathColor);
        }
    }

    public void Show(HackMatrix newMatrix)
    {
        matrix = newMatrix;
        isDragging = false;

        CreateCells();
        Refresh(pathColor);
        SetTimer(1f);

        panel.SetActive(true);
    }

    public void Hide()
    {
        isDragging = false;
        panel.SetActive(false);
    }

    public void SetTimer(float percent)
    {
        timerFill.fillAmount = percent;
        timerFill.color = percent <= 0.3f ? errorColor : pathColor;
    }

    void Refresh(Color color)
    {
        foreach (var cell in cells)
            cell.HideFill();

        var path = matrix.Path;

        for (int i = 0; i < path.Count; i++)
        {
            float alpha = i == path.Count - 1 ? 1f : 0.5f;
            cells[path[i].x, path[i].y].ShowFill(color, alpha);
        }
    }

    void CreateCells()
    {
        foreach (Transform child in grid.transform)
            Destroy(child.gameObject);

        float gridWidth = ((RectTransform)grid.transform).rect.width;
        grid.cellSize = Vector2.one * (gridWidth / matrix.Width);
        grid.constraintCount = matrix.Width;

        cells = new HackCellUI[matrix.Width, matrix.Height];

        for(int y = 0; y < matrix.Height; y++)
        {
            for(int x = 0; x < matrix.Width; x++)
            {
                var pos = new Vector2Int(x, y);
                var cell = Instantiate(cellPrefab, grid.transform);
                cell.Init(this, pos, matrix.GetCell(pos));
                cells[x, y] = cell;
            }
        }
    }

    public void OnCellDown(Vector2Int pos)
    {
        if (matrix.IsComplete || pos != matrix.Path[0]) return;

        isDragging = true;
        matrix.ResetPath();
        Refresh(pathColor);
    }

    public void OnCellEnter(Vector2Int pos)
    {
        if (!isDragging) return;

        var result = matrix.TryStep(pos);

        if (result == HackStepResult.Added || result == HackStepResult.Removed)
        {
            Refresh(pathColor);
        }
        else if (result == HackStepResult.Error)
        {
            isDragging = false;
            Refresh(errorColor);
            OnFailed?.Invoke();
        }
        else if (result == HackStepResult.Completed)
        {
            isDragging = false;
            Refresh(successColor);
            timerFill.color = successColor;
            OnCompleted?.Invoke();
        }
    }
}
