using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class EnemyManager : MonoBehaviour
{
    [SerializeField] Vector2 timeRangeBetweenAttacks = new Vector2(1, 4);
    CombatController player => RobotController.Player.Combat;
    public static EnemyManager i { get; private set; }
    private void Awake()
    {
        i = this;
    }

    public List<RobotController> enemiesInRange = new List<RobotController>();
    float notAttackingTimer = 2f;

    public void AddEnemyInRange(RobotController enemy)
    {
        if (!enemiesInRange.Contains(enemy))
        {
            enemiesInRange.Add(enemy);
        }
    }

    float timer = 0f;

    public void RemoveEnemyInRange(RobotController enemy)
    {
        enemiesInRange.Remove(enemy);

        if(enemy == player.TargetEnemy)
        {
            enemy.MeshHighlighter?.HighlightMesh(false);
            player.TargetEnemy = GetCloseEnemyToPlayer();
            player.TargetEnemy?.MeshHighlighter.HighlightMesh(true);
        }
        
    }

    private void Update()
    {
        if (enemiesInRange.Count == 0) return;

        if (!enemiesInRange.Any(e => e.IsInState(RobotState.Attack)))
        {
            if(notAttackingTimer > 0)
                notAttackingTimer -= Time.deltaTime;
            
            if(notAttackingTimer <= 0)
            {
                var attackingEnemy = SelectEnemyForAttack();

                if(attackingEnemy != null)
                {
                    attackingEnemy.ChangeState(RobotState.Attack);
                    notAttackingTimer = Random.Range(timeRangeBetweenAttacks.x, timeRangeBetweenAttacks.y);
                }
            }
        }

        if(timer >= 0.1f)
        {
            timer = 0f;
            var closestEnemy = GetCloseEnemyToPlayer();
            if (closestEnemy != null && closestEnemy != player.TargetEnemy)
            {
                var prevEnemy = player.TargetEnemy;
                player.TargetEnemy = closestEnemy;

                player?.TargetEnemy?.MeshHighlighter.HighlightMesh(true);
                prevEnemy?.MeshHighlighter?.HighlightMesh(false);
            }
        }


        timer += Time.deltaTime;
    }

    RobotController SelectEnemyForAttack()
    {
        return enemiesInRange.OrderByDescending(e => e.CombatMovementTimer).FirstOrDefault(e => e.Target != null && e.IsInState(RobotState.CombatMovement));
    }

    public RobotController GetAttackingEnemy()
    {
        return enemiesInRange.FirstOrDefault(e => e.IsInState(RobotState.Attack));
    }

    public RobotController GetCloseEnemyToPlayer()
    {
        var targetingDir = player.GetTargetingDir();

        float minDistance = Mathf.Infinity;
        RobotController closetEnemy = null;

        foreach (var enemy in enemiesInRange)
        {
            var vecToEnemy = enemy.transform.position - player.transform.position;
            vecToEnemy.y = 0f;

            float angle = Vector3.Angle(targetingDir, vecToEnemy);
            float distance = vecToEnemy.magnitude;

            //背后的敌人直接算距离，不然正后方的会比面前的还优先
            if (angle < 90f)
                distance *= Mathf.Sin(angle * Mathf.Deg2Rad);

            if(distance < minDistance)
            {
                minDistance = distance;
                closetEnemy = enemy;
            }
        }

        return closetEnemy;
    }
}
