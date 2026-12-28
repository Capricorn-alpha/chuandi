using UnityEngine;

//自爆模块启动之后在屏幕上提示
public class ModuleHud : MonoBehaviour
{
    [SerializeField] GameObject hint;

    private void Update()
    {
        var player = RobotController.Player;

        hint.SetActive(player != null && player.TryGetComponent(out SelfDestruct selfDestruct) && selfDestruct.IsArmed);
    }
}
