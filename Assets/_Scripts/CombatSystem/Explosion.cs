using UnityEngine;

public class Explosion : MonoBehaviour
{
    [SerializeField] float radius = 4f;
    [SerializeField] float damage = 60f;
    [SerializeField] float stun = 60f;
    [SerializeField] float duration = 0.5f;
    [SerializeField] LayerMask obstacleMask;

    Material material;
    Color startColor;
    float timer;

    private void Start()
    {
        material = GetComponent<Renderer>().material;
        startColor = material.color;
        transform.localScale = Vector3.zero;

        HitRobots();
        HitBoss();
        BreakWalls();
    }

    //球变大的同时慢慢变透明
    private void Update()
    {
        timer += Time.deltaTime;
        float percent = timer / duration;

        transform.localScale = Vector3.one * radius * 2f * Mathf.Sqrt(Mathf.Clamp01(percent));
        material.color = Color.Lerp(startColor, new Color(startColor.r, startColor.g, startColor.b, 0f), percent);

        if (percent >= 1f)
            Destroy(gameObject);
    }

    void HitRobots()
    {
        foreach (var robot in RobotController.All)
        {
            //没人控制的空身体不受伤
            if (robot.IsShutDown || (!robot.IsPlayer && robot.VisionSensor == null)) continue;

            if (Vector3.Distance(robot.ChestPosition, transform.position) > radius) continue;

            //躲在墙后面就炸不到
            if (Physics.Linecast(transform.position, robot.ChestPosition, obstacleMask)) continue;

            robot.Fighter.Hit(damage);
        }
    }

    //Boss个头大，炸到碰撞体的边缘就算
    void HitBoss()
    {
        foreach (var col in Physics.OverlapSphere(transform.position, radius, LayerMask.GetMask("Enemy")))
        {
            var boss = col.GetComponent<BossController>();
            if (boss == null) continue;

            if (Physics.Linecast(transform.position, col.bounds.center, obstacleMask)) continue;

            boss.HitByExplosion(damage, stun);
        }
    }

    void BreakWalls()
    {
        foreach (var col in Physics.OverlapSphere(transform.position, radius, obstacleMask))
        {
            var wall = col.GetComponentInParent<BreakableWall>();
            if (wall != null)
                wall.Break(transform.position);
        }
    }
}
