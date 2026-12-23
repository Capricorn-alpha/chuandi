using UnityEngine;

[CreateAssetMenu(menuName = "Hack Puzzle")]
public class HackPuzzleData : ScriptableObject
{
    [TextArea(3, 5)]
    [SerializeField] string layout = "S..\n.#.\n..E";

    public string[] GetRows()
    {
        var rows = layout.Trim().Split('\n');

        for (int i = 0; i < rows.Length; i++)
            rows[i] = rows[i].Trim();

        return rows;
    }
}
