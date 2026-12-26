using UnityEngine;
using UnityEngine.UI;

//敌人头顶的血条
public class EnemyHealthBar : MonoBehaviour
{
    RobotController robot;
    Canvas canvas;
    Slider slider;
    Transform cam;

    private void Awake()
    {
        robot = GetComponentInParent<RobotController>();
        canvas = GetComponent<Canvas>();
        slider = GetComponent<Slider>();
        cam = Camera.main.transform;
    }

    //等镜头移动完再转过去
    private void LateUpdate()
    {
        //被骇入过的和倒下的不显示
        canvas.enabled = !robot.IsPlayer && !robot.IsShutDown && !robot.Fighter.IsDead;

        slider.value = robot.Fighter.Health / robot.Class.MaxHealth;
        transform.rotation = cam.rotation;
    }
}
