using UnityEngine;

[CreateAssetMenu(menuName = "Robot")]
public class RobotData : ScriptableObject
{

    [field: Header("Movement")]
    [field: SerializeField] public float MoveSpeed { get; private set; } = 5f;
    [field: SerializeField] public float RotationSpeed { get; private set; } = 500f;
    [field: SerializeField] public float Fov { get; private set; } = 180f;

    [field: Header("Hacking")]
    [field: SerializeField] public bool Hackable { get; private set; } = true;

    //Hacking Matrix Settings
    [field: SerializeField] public Vector2Int MatrixSizeRange { get; private set; } = new Vector2Int(3, 5);
    [field: SerializeField] public Vector2Int BlockedRange { get; private set; } = new Vector2Int(1, 3);
    [field: SerializeField] public int ErrorNodes { get; private set; } = 1;

    [field: SerializeField] public float TimeLimit { get; private set; } = 8f;
    
    //public HackMatrix CreateMatrix()
    //{

    //}
}
