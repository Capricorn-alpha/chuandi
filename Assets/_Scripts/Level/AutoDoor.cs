using UnityEngine;

public class AutoDoor : MonoBehaviour
{
    [SerializeField] Transform door;
    [SerializeField] float openHeight = 3.2f;
    [SerializeField] float openSpeed = 3f;

    Collider zone;
    Vector3 openPosition;
    bool isOpen;

    private void Awake()
    {
        zone = GetComponent<Collider>();
        openPosition = door.position + Vector3.up * openHeight;
    }

    private void Update()
    {
        if (RobotController.Player == null) return;

        if (zone.bounds.Contains(RobotController.Player.ChestPosition))
            isOpen = true;

        if (isOpen)
            door.position = Vector3.MoveTowards(door.position, openPosition, openSpeed * Time.deltaTime);
    }
}
