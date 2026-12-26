using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "Robot")]
public class RobotData : ScriptableObject
{

    [field: Header("Movement")]
    [field: SerializeField] public float MoveSpeed { get; private set; } = 5f;
    [field: SerializeField] public float RotationSpeed { get; private set; } = 500f;
    [field: SerializeField] public float Fov { get; private set; } = 180f;

    [field: Header("Combat")]
    [field: SerializeField] public float MaxHealth { get; private set; } = 100f;

    [field: Header("Hacking")]
    [field: SerializeField] public bool Hackable { get; private set; } = true;
    [field: SerializeField] public float TimeLimit { get; private set; } = 8f;

    [field: SerializeField] public List<HackPuzzleData> Puzzles { get; private set; }

    public HackMatrix CreateMartix()
    {
        var puzzle = Puzzles[Random.Range(0, Puzzles.Count)];
        return new HackMatrix(puzzle);
    }
}
