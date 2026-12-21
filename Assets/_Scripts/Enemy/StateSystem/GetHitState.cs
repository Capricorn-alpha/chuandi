using UnityEngine;
using System.Collections;

public class GetHitState : State<RobotController>
{
    [SerializeField] float stunTime = 0.5f;

    RobotController enemy;

    public override void Enter(RobotController owner)
    {
        enemy = owner;
        enemy.Fighter.OnHitEnd += () => StartCoroutine(GoToCombatMovement());
    }

    IEnumerator GoToCombatMovement()
    {
        yield return new WaitForSeconds(stunTime);
        enemy.ChangeState(RobotState.CombatMovement);
    }
}
