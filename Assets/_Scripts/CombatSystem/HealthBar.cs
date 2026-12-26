using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour
{
    Slider slider;

    private void Awake()
    {
        slider = GetComponent<Slider>();
    }

    private void Update()
    {
        var player = RobotController.Player;
        if (player == null) return;

        //换身体之后显示的是新身体的血量
        slider.value = player.Fighter.Health / player.Class.MaxHealth;
    }
}
