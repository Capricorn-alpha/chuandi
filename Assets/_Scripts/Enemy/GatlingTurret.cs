using UnityEngine;

//墙上的机枪炮台，枪口一直跟着玩家的意识，意识换了身体，它要过一会才转过去
public class GatlingTurret : MonoBehaviour
{
    [SerializeField] Transform body;
    [SerializeField] Transform head;
    [SerializeField] Transform[] barrels;
    [SerializeField] ParticleSystem[] tracers;
    [SerializeField] LayerMask hitMask;

    //意识进了这个房间才会开火
    [SerializeField] Collider zone;

    [Header("Aiming")]
    [SerializeField] float turnSpeed = 90f;
    [SerializeField] float switchDelay = 1.5f;

    [Header("Firing")]
    [SerializeField] float damage = 12f;
    [SerializeField] float fireInterval = 0.1f;
    [SerializeField] float fireAngle = 5f;
    [SerializeField] float range = 40f;
    [SerializeField] float spinSpeed = 720f;

    //激光从两根枪管中间射出来，子弹也按这条线判断
    [Header("Laser")]
    [SerializeField] LineRenderer laser;
    [SerializeField] Transform laserDot;

    Hackable target;
    float switchTimer;
    float fireTimer;

    private void Update()
    {
        UpdateTarget();
        ShowLaser(target != null);

        if (target == null)
        {
            SetFiring(false);
            return;
        }

        Vector3 direction = target.ChestPosition - laser.transform.position;
        TurnTo(direction);

        bool hasHit = Physics.Raycast(laser.transform.position, head.forward, out RaycastHit hit, range, hitMask, QueryTriggerInteraction.Ignore);
        DrawLaser(hasHit ? hit.point : laser.transform.position + head.forward * range);

        //转过去的路上不开火
        bool isAimed = Vector3.Angle(head.forward, direction) < fireAngle;
        SetFiring(isAimed);

        if (isAimed)
            Fire(hit.collider);
    }

    //意识去了别的地方，枪口还会在原来的目标上停一会
    void UpdateTarget()
    {
        Hackable mind = Machine.Current;
        if (mind == null) mind = RobotController.Player;

        if (mind != null && !zone.bounds.Contains(mind.ChestPosition))
            mind = null;

        if (target == null || mind == target)
        {
            target = mind;
            switchTimer = switchDelay;
            return;
        }

        switchTimer -= Time.deltaTime;
        if (switchTimer <= 0)
            target = mind;
    }

    void TurnTo(Vector3 direction)
    {
        Vector3 angles = Quaternion.LookRotation(direction).eulerAngles;
        float step = turnSpeed * Time.deltaTime;

        //炮身只左右转，枪管只上下抬
        body.rotation = Quaternion.Euler(0, Mathf.MoveTowardsAngle(body.eulerAngles.y, angles.y, step), 0);
        head.localRotation = Quaternion.Euler(Mathf.MoveTowardsAngle(head.localEulerAngles.x, angles.x, step), 0, 0);
    }

    void Fire(Collider other)
    {
        foreach (var barrel in barrels)
            barrel.Rotate(0, 0, spinSpeed * Time.deltaTime);

        fireTimer -= Time.deltaTime;
        if (fireTimer > 0) return;

        fireTimer = fireInterval;

        //只伤害玩家现在的身体，空着的身体要是被打坏，后面就没有身体可以换了
        var player = RobotController.Player;
        if (other != null && other.gameObject == player.gameObject)
            player.Fighter.Hit(damage, false);
    }

    void SetFiring(bool firing)
    {
        foreach (var tracer in tracers)
        {
            if (firing && !tracer.isEmitting) tracer.Play();
            else if (!firing && tracer.isEmitting) tracer.Stop();
        }
    }

    void ShowLaser(bool visible)
    {
        laser.enabled = visible;
        laserDot.gameObject.SetActive(visible);
    }

    void DrawLaser(Vector3 endPoint)
    {
        laser.SetPosition(0, laser.transform.position);
        laser.SetPosition(1, endPoint);
        laserDot.position = endPoint;
    }

    //枪身被绳子拴住，再也转不动
    public void Stop()
    {
        ShowLaser(false);
        SetFiring(false);
        enabled = false;
    }
}
