using UnityEngine;
using System.Collections.Generic;

public class HackScanner : MonoBehaviour
{
    [SerializeField] float scanRadius = 5f;
    [SerializeField] float selectAngle = 10f;
    [SerializeField] LayerMask obstacleMask;

    //扫描范围内可以被骇入的机器人
    public List<Hackable> Visible { get; private set; } = new List<Hackable>();

    //玩家瞄准的机器人
    public Hackable Candidate { get; private set; }

    //从谁身上往外扫描，平时是玩家，意识在Boss或者炮台里的时候就是Boss或者炮台
    Hackable origin;

    float refreshTimer = 0f;

    public void ResetScan(Hackable from)
    {
        origin = from;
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

        foreach(var robot in RobotController.All)
            AddIfVisible(robot);

        foreach(var machine in Machine.All)
            AddIfVisible(machine);

        if(BossController.i != null)
            AddIfVisible(BossController.i);
    }

    void AddIfVisible(Hackable robot)
    {
        if(!robot.CanBeHacked) return;

        if(Vector3.Distance(robot.transform.position, origin.transform.position) > scanRadius) return;

        //隔着墙就扫描不到可骇入的机器人
        if(Physics.Linecast(origin.ChestPosition, robot.ChestPosition, obstacleMask)) return;

        Visible.Add(robot);
    }

    Hackable FindCandidate(Camera cam)
    {
        Hackable candidate = null;
        float closestAngle = float.MaxValue;
        foreach (var robot in Visible)
        {
            if (robot == null || !robot.CanBeHacked || robot.HackOnCooldown) continue;

            Vector3 dirToRobot = (robot.ChestPosition - cam.transform.position).normalized;
            float angle = Vector3.Angle(cam.transform.forward, dirToRobot);
            if (angle < selectAngle + robot.ExtraSelectAngle && angle < closestAngle)
            {
                closestAngle = angle;
                candidate = robot;
            }
        }
        return candidate;
    }
}
