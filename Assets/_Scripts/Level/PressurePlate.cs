using UnityEngine;

//压板，有机器人站在上面灯就亮，走开就灭
public class PressurePlate : MonoBehaviour
{
    [SerializeField] Renderer plate;
    [SerializeField] Renderer lamp; //可以不填

    [SerializeField] Material offMaterial;
    [SerializeField] Material onMaterial;

    //没通电的时候用的颜色，一直通电的压板不用填
    [SerializeField] Material idleMaterial;

    public bool IsPressed { get; private set; }

    Collider zone;

    private void Awake()
    {
        zone = GetComponent<Collider>();
    }

    private void Update()
    {
        IsPressed = HasRobot();
        SetMaterial(IsPressed ? onMaterial : offMaterial);
    }

    private void OnDisable()
    {
        IsPressed = false;

        if (idleMaterial != null)
            SetMaterial(idleMaterial);
    }

    void SetMaterial(Material material)
    {
        plate.sharedMaterial = material;

        if (lamp != null)
            lamp.sharedMaterial = material;
    }

    //意识离开之后，留在原地的身体也能压住
    bool HasRobot()
    {
        foreach (var robot in RobotController.All)
        {
            if (!robot.Fighter.IsDead && zone.bounds.Contains(robot.ChestPosition))
                return true;
        }

        return false;
    }
}
