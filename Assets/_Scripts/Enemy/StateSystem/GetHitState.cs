using UnityEngine;
using System.Collections;

public class GetHitState : State<EnemyController>
{
    [SerializeField] float stunTime = 0.5f;

    EnemyController enemy;

    public override void Enter(EnemyController owner)
    {
        enemy = owner;
        enemy.Fighter.OnHitEnd += () => StartCoroutine(GoToCombatMovement());
    }

    IEnumerator GoToCombatMovement()
    {
        yield return new WaitForSeconds(stunTime);
        enemy.ChangeState(EnemyState.CombatMovement);
    }
}
