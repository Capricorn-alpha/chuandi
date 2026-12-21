using System;
using Unity.VisualScripting;
using UnityEngine;

public class VisionSensor : MonoBehaviour
{
    [SerializeField] RobotController enemy;

    private void Awake()
    {
        enemy.VisionSensor = this;
    }

    // 只有玩家现在控制的身体才算目标
    bool IsPlayer(MeleeFighter fighter)
    {
        return RobotController.Player != null && RobotController.Player.Fighter == fighter;
    }

    // 判断一个点在不在视野的trigger里面
    public bool Contains(Vector3 position)
    {
        var col = GetComponent<Collider>();
        return (col.ClosestPoint(position) - position).sqrMagnitude < 0.0001f;
    }

    private void OnTriggerEnter(Collider other)
    {
        var fighter = other.GetComponent<MeleeFighter>();
        if (fighter != null && IsPlayer(fighter) && !enemy.TargetsInRange.Contains(fighter))
        {
            enemy.TargetsInRange.Add(fighter);
            EnemyManager.i.AddEnemyInRange(enemy);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        var fighter = other.GetComponent<MeleeFighter>();
        if (fighter != null && enemy.TargetsInRange.Contains(fighter))
        {
            enemy.TargetsInRange.Remove(fighter);
            EnemyManager.i.RemoveEnemyInRange(enemy);
        }
    }
}
