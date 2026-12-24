using UnityEngine;
using System.Collections.Generic;

public class HackScanner : MonoBehaviour
{
    [SerializeField] float scanRadius = 5f;
    [SerializeField] float selectAngle = 10f;
    [SerializeField] LayerMask obstacleMask;

    //扫描范围内可以被骇入的机器人
    public List<RobotController> Visible { get; private set; } = new List<RobotController>();

    //玩家瞄准的机器人
    public RobotController Candidate { get; private set; }

    float refreshTimer = 0f;

    public void ResetScan()
    {
        Visible.Clear();
        Candidate = null;
        refreshTimer = 0f;
    }

    public void Tick(Camera cam)
    {
        refreshTimer -= Time.unscaledDeltaTime;
        if(refreshTimer <= 0)
        {
            refreshTimer = 0.1f;
            Refresh(cam);
        }

        Candidate = FindCandidate(cam);
    }

    void Refresh(Camera cam)
    {
        Visible.Clear();

        var player = RobotController.Player;

        foreach(var robot in RobotController.All)
        {
            if(!robot.CanBeHacked) continue;

            if(Vector3.Distance(robot.transform.position, player.transform.position) > scanRadius) continue;

            //隔着墙就扫描不到可骇入的机器人
            if(Physics.Linecast(player.ChestPosition, robot.ChestPosition, obstacleMask))
                continue;

            Visible.Add(robot);
        }
    }

    RobotController FindCandidate(Camera cam)
    {
        RobotController candidate = null;
        float closestAngle = selectAngle;
        foreach (var robot in Visible)
        {
            if (robot == null || robot.HackOnCooldown) continue;

            Vector3 dirToRobot = (robot.ChestPosition - cam.transform.position).normalized;
            float angle = Vector3.Angle(cam.transform.forward, dirToRobot);
            if (angle < closestAngle)
            {
                closestAngle = angle;
                candidate = robot;
            }
        }
        return candidate;
    }
}
