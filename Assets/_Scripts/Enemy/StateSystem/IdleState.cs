using UnityEngine;

public class IdleState : State<RobotController>
{
    RobotController enemy;
    public override void Enter(RobotController owner)
    {
        enemy = owner;

        enemy.Animator.SetBool("combatMode", false);
    }

    public override void Execute()
    {
        foreach (var target in enemy.TargetsInRange)
        {
            var vecToTarget = target.transform.position - enemy.transform.position;
            float angle = Vector3.Angle(transform.forward, vecToTarget);

            if (angle <= enemy.Fov/2)
            {
                enemy.Target = target;
                enemy.ChangeState(RobotState.CombatMovement);
                break;
            }
        }

        enemy.Target = enemy.FindTarget();

        if(enemy.Target != null)
        {
            enemy.ChangeState(RobotState.CombatMovement);
        }
    }

    public override void Exit()
    {
        
    }
}
