using NUnit.Framework;
using System.Collections;
using UnityEngine;
using System.Collections.Generic;

public class AttackState : State<RobotController>
{
    [SerializeField] float attackDistance = 2f;

    bool isAttacking;

    RobotController enemy;
    public override void Enter(RobotController owner)
    {
        enemy = owner;

        enemy.NavAgent.stoppingDistance = attackDistance;
    }

    public override void Execute()
    {
        if (isAttacking) return;

        enemy.NavAgent.SetDestination(enemy.Target.transform.position);

        if (Vector3.Distance(enemy.Target.transform.position, enemy.transform.position) <= attackDistance + 0.03f)
            StartCoroutine(Attack(Random.Range(0, enemy.Fighter.Attacks.Count + 1)));

    }

    IEnumerator Attack(int comboCount = 1)
    {
        isAttacking = true;
        enemy.Animator.applyRootMotion = true;

        enemy.Fighter.TryToAttack();

        for (int i = 1; i < comboCount; i++)
        {
            yield return new WaitUntil(() => enemy.Fighter.AttackState == AttackStates.Cooldown);
            enemy.Fighter.TryToAttack();
        }

        yield return new WaitUntil(() => enemy.Fighter.AttackState == AttackStates.Idle);

        enemy.Animator.applyRootMotion = false;
        isAttacking = false;

        if (enemy.IsInState(RobotState.Attack))
        {
            enemy.ChangeState(RobotState.RetreatAfterAttack);
        }
    }

    public override void Exit()
    {
        //被反击打断的时候协程还没结束，不停掉的话下次就不会再攻击了
        StopAllCoroutines();
        isAttacking = false;
        enemy.Animator.applyRootMotion = false;

        enemy.NavAgent.ResetPath();
    }
}
