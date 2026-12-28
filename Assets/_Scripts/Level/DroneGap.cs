using UnityEngine;
using System.Collections.Generic;

//走廊断掉的地方，只有会飞的无人机能过去
public class DroneGap : MonoBehaviour
{
    [SerializeField] List<Collider> airWalls;

    //无人机脚下看不见的地板
    [SerializeField] Collider bridge;

    private void Update()
    {
        if (RobotController.Player == null) return;

        bool canFly = RobotController.Player.TryGetComponent(out SelfDestruct _);

        bridge.enabled = canFly;

        foreach (var airWall in airWalls)
            airWall.enabled = !canFly;
    }
}
