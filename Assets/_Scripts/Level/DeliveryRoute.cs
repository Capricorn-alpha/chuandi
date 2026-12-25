using UnityEngine;

//运输机器人从起点走到终点，一直循环
public class DeliveryRoute : MonoBehaviour
{
    [SerializeField] Transform startPoint;
    [SerializeField] Transform endPoint;
    [SerializeField] HackingController hacking;

    [SerializeField] float speed = 1.4f;
    [SerializeField] float hiddenLength = 2.1f;

    [SerializeField] float stopDistance = 0.8f;
    [SerializeField] LayerMask robotMask;

    RobotController robot;
    HackScanner scanner;

    private void Awake()
    {
        robot = GetComponent<RobotController>();
        scanner = hacking.GetComponent<HackScanner>();
    }

    private void Update()
    {
        //被玩家控制过就不再走了
        if (robot.IsPlayer || robot.IsShutDown)
        {
            enabled = false;
            return;
        }

        Vector3 route = endPoint.position - startPoint.position;
        Vector3 dir = route.normalized;
        float walked = Vector3.Dot(transform.position - startPoint.position, dir);

        //路线两头在墙里，不能骇入
        if (walked < hiddenLength || walked > route.magnitude - hiddenLength)
            robot.StartHackCooldown(0.1f);

        //挨打或者被骇入的时候停下
        if (robot.Fighter.InAction || IsBeingHacked()) return;

        if (walked >= route.magnitude)
            transform.position = startPoint.position;
        else
            transform.position += dir * speed * Time.deltaTime;
    }

    //玩家是不是正在骇入它
    bool IsBeingHacked()
    {
        if (scanner.Candidate != robot) return false;

        return hacking.State == HackState.Hacking || hacking.State == HackState.Hacked;
    }
}
