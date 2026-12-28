using UnityEngine;

public class AutoDoor : MonoBehaviour
{
    [SerializeField] Transform door;
    [SerializeField] float openHeight = 3.2f;
    [SerializeField] float openSpeed = 3f;

    Collider zone;
    Vector3 closedPosition;
    Vector3 openPosition;
    bool isOpen;

    private void Awake()
    {
        zone = GetComponent<Collider>();
        closedPosition = door.position;
        openPosition = door.position + Vector3.up * openHeight;
    }

    private void Update()
    {
        if (RobotController.Player == null) return;

        if (zone.bounds.Contains(RobotController.Player.ChestPosition))
            isOpen = true;

        var targetPosition = isOpen ? openPosition : closedPosition;
        door.position = Vector3.MoveTowards(door.position, targetPosition, openSpeed * Time.deltaTime);
    }

    public void Open()
    {
        isOpen = true;
    }

    //关上之后再走到门口还会打开
    public void Close()
    {
        isOpen = false;
    }
}
