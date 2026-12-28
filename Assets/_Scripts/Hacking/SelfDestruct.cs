using System.Collections;
using UnityEngine;

//无人机的自爆模块，骇入时经过模块格才会启动
public class SelfDestruct : MonoBehaviour
{
    [SerializeField] GameObject explosionPrefab;
    [SerializeField] Light warningLight;

    [SerializeField] float countdown = 2f;
    [SerializeField] float lureRadius = 8f;
    [SerializeField] float blinkInterval = 0.12f;

    public bool IsArmed { get; private set; }

    RobotController robot;
    bool isCounting;

    private void Awake()
    {
        robot = GetComponent<RobotController>();
    }

    public void Arm()
    {
        IsArmed = true;
    }

    private void Update()
    {
        //没被骇入的时候也悬停着，玩家才看得到，用完了才落地关机
        robot.Animator.SetBool("powerOn", !robot.IsShutDown || isCounting);

        if (isCounting) return;

        //被打坏之后模块也没用了
        if (robot.Fighter.IsDead)
            IsArmed = false;

        warningLight.enabled = IsArmed;

        //意识离开之后才开始倒计时
        if (IsArmed && robot.IsShutDown)
            StartCoroutine(Explode());
    }

    IEnumerator Explode()
    {
        isCounting = true;
        LureEnemies();

        float timer = 0f;
        while (timer < countdown)
        {
            timer += Time.deltaTime;
            warningLight.enabled = Mathf.Repeat(timer, blinkInterval * 2f) < blinkInterval;

            //马上就要炸了，不能再骇入
            robot.StartHackCooldown(0.1f);

            yield return null;
        }

        ReleaseEnemies();

        Instantiate(explosionPrefab, robot.ChestPosition, Quaternion.identity);
        Destroy(gameObject);
    }

    //附近的敌人都改成追无人机
    void LureEnemies()
    {
        foreach (var enemy in RobotController.All)
        {
            //只有敌人才有视野
            if (enemy.VisionSensor == null || enemy.IsPlayer || enemy.IsShutDown || enemy.Fighter.IsDead) continue;

            if (Vector3.Distance(enemy.transform.position, transform.position) > lureRadius) continue;

            enemy.Target = robot.Fighter;
            enemy.ChangeState(RobotState.CombatMovement);
        }

        //Boss也会追过来
        var boss = BossController.i;
        if (boss != null && Vector3.Distance(boss.transform.position, transform.position) <= lureRadius)
            boss.Lure = transform;
    }

    //无人机马上就没了，没炸死的敌人要重新找目标
    void ReleaseEnemies()
    {
        foreach (var enemy in RobotController.All)
        {
            if (enemy.Target != robot.Fighter) continue;

            enemy.Target = null;
            enemy.ChangeState(RobotState.CombatMovement);
        }
    }
}
