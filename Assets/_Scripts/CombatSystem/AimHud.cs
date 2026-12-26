using UnityEngine;

public class AimHud : MonoBehaviour
{
    [SerializeField] GameObject crosshair;

    private void Update()
    {
        var player = RobotController.Player;

        crosshair.SetActive(player != null && player.Combat.AimMode);
    }
}
