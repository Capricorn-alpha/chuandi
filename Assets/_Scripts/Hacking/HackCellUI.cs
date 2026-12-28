using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class HackCellUI : MonoBehaviour, IPointerEnterHandler, IPointerDownHandler
{
    [SerializeField] Image fill;
    [SerializeField] Image icon;

    //顺序和HackCellType一样：空、起点、终点、障碍、错误、模块
    [SerializeField] Sprite[] icons;

    HackMatrixUI matrixUI;
    Vector2Int pos;

    public void Init(HackMatrixUI ui, Vector2Int cellPos, HackCellType type)
    {
        matrixUI = ui;
        pos = cellPos;

        icon.sprite = icons[(int)type];
        icon.gameObject.SetActive(type != HackCellType.Empty);

        if (type == HackCellType.End) icon.color = matrixUI.SuccessColor;
        else if (type == HackCellType.Error) icon.color = matrixUI.ErrorColor;
        else if (type == HackCellType.Blocked) icon.color = Color.gray;
        else if (type == HackCellType.Module) icon.color = matrixUI.ModuleColor;
        else icon.color = matrixUI.PathColor;
    }

    public void ShowFill(Color color, float alpha)
    {
        color.a = alpha;
        fill.color = color;
        fill.gameObject.SetActive(true);
    }

    public void HideFill()
    {
        fill.gameObject.SetActive(false);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if(eventData.button == PointerEventData.InputButton.Left)
            matrixUI.OnCellDown(pos);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        matrixUI.OnCellEnter(pos);
    }
}
