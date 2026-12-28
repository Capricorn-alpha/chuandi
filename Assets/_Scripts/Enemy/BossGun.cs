using System;
using UnityEngine;

//Boss右手的机枪：激光跟着玩家的意识扫，被绳子拴住就停火，挣脱之后把那一侧的机关打掉，两侧都打完就废了
public class BossGun : MonoBehaviour
{
    [SerializeField] Transform muzzle;
    [SerializeField] ParticleSystem tracer;
    [SerializeField] LineRenderer laser;
    [SerializeField] Transform laserDot;
    [SerializeField] LayerMask hitMask;

    [Header("Aiming")]
    [SerializeField] float turnSpeed = 60f;
    [SerializeField] float switchDelay = 1.8f;

    [Header("Firing")]
    [SerializeField] float damage = 15f;
    [SerializeField] float fireInterval = 0.1f;
    [SerializeField] float fireAngle = 5f;
    [SerializeField] float range = 40f;

    //刚举枪的时候只有激光，给玩家时间躲到掩体后面
    [SerializeField] float warmUpTime = 1.5f;

    //被拴住之后手臂要挨多少伤害才会挣脱
    [Header("Traps")]
    [SerializeField] GameObject target;
    [SerializeField] BossTrap[] traps;
    [SerializeField] float armHealth = 100f;
    [SerializeField] float smashTime = 1f;
    [SerializeField] float smashTurnSpeed = 120f;
    [SerializeField] GameObject breakEffect;

    public event Action<BossTrap> OnTied;
    public event Action<BossTrap> OnFreed;

    public Vector3 AimDirection { get; private set; }
    public bool IsTied { get; private set; }
    public bool HasTrapsLeft => Array.Exists(traps, t => !t.IsBroken);

    //正在挣脱或者砸机关的时候，不能再拴一次
    public bool CanBeTied => trap == null && HasTrapsLeft;

    BossHealth health;
    Hackable aimTarget;
    bool isFiring;
    float switchTimer;
    float fireTimer;
    float warmUpTimer;

    //现在起作用的是哪一侧的机关
    BossTrap trap;
    Machine smashTarget;
    float armDamage;
    float smashTimer;

    private void Awake()
    {
        health = GetComponent<BossHealth>();

        target.SetActive(false);
        StopFire();
    }

    public void StartFire()
    {
        isFiring = true;
        aimTarget = null;
        warmUpTimer = warmUpTime;
        AimDirection = transform.forward;

        target.SetActive(true);
        ShowLaser(true);
    }

    public void StopFire()
    {
        isFiring = false;
        smashTarget = null;
        ShowLaser(false);
        SetTracer(false);
    }

    //挣脱之后瞄准机枪塔或者十字弓，打一会就打坏了
    public void Smash(Machine machine)
    {
        isFiring = true;
        smashTarget = machine;
        smashTimer = smashTime;
        warmUpTimer = 0f;
        AimDirection = transform.forward;

        ShowLaser(true);
    }

    private void Update()
    {
        if (CanBeTied) CheckRopes();
        else if (IsTied && armDamage >= armHealth) BreakFree();
    }

    //枪口和靶子跟着动画走，所以放在LateUpdate
    private void LateUpdate()
    {
        //绳子要一直连到枪上
        if (IsTied) trap.PullRope(target.transform.position);

        if (!isFiring) return;

        if (smashTarget == null) UpdateTarget();

        Hackable current = smashTarget != null ? smashTarget : aimTarget;
        Vector3 direction = current.ChestPosition - muzzle.position;
        AimDirection = Vector3.RotateTowards(AimDirection, direction.normalized, GetTurnSpeed() * Mathf.Deg2Rad * Time.deltaTime, 0f);

        bool hasHit = Physics.Raycast(muzzle.position, AimDirection, out RaycastHit hit, range, hitMask, QueryTriggerInteraction.Ignore);
        DrawLaser(hasHit ? hit.point : muzzle.position + AimDirection * range);

        //扫过去的路上不开火
        warmUpTimer -= Time.deltaTime;
        bool isAimed = warmUpTimer <= 0 && Vector3.Angle(AimDirection, direction) < fireAngle;
        SetTracer(isAimed);

        if (!isAimed) return;

        if (smashTarget != null) HitMachine();
        else Fire(hit.collider);
    }

    float GetTurnSpeed()
    {
        if (smashTarget != null) return smashTurnSpeed;

        //手臂受过一次伤，枪会转得慢一些
        return Array.Exists(traps, t => t.IsBroken) ? turnSpeed / 2f : turnSpeed;
    }

    //意识换了地方，枪口还会在原来的目标上停一会
    void UpdateTarget()
    {
        Hackable mind = Machine.Current;
        if (mind == null) mind = RobotController.Player;

        if (aimTarget == null || mind == aimTarget)
        {
            aimTarget = mind;
            switchTimer = switchDelay;
            return;
        }

        switchTimer -= Time.deltaTime;
        if (switchTimer <= 0)
            aimTarget = mind;
    }

    void Fire(Collider other)
    {
        fireTimer -= Time.deltaTime;
        if (fireTimer > 0) return;

        fireTimer = fireInterval;

        //和机枪炮台一样，只伤害玩家现在的身体
        var player = RobotController.Player;
        if (Machine.Current == null && other != null && other.gameObject == player.gameObject)
            player.Fighter.Hit(damage, false);
    }

    void HitMachine()
    {
        smashTimer -= Time.deltaTime;
        if (smashTimer > 0) return;

        smashTarget.Break(breakEffect);
        StopFire();

        //这一侧打完了，可以去拴另一侧
        if (trap.IsBroken)
            trap = null;
    }

    void CheckRopes()
    {
        trap = Array.Find(traps, t => t.HasRope);
        if (trap == null) return;

        IsTied = true;
        armDamage = 0f;
        OnTied?.Invoke(trap);
    }

    void BreakFree()
    {
        IsTied = false;
        trap.BreakRope();
        OnFreed?.Invoke(trap);
    }

    //机枪塔打中了枪上的靶子，手臂被拴住的时候才会受伤
    public void HitArm(float damage)
    {
        if (!IsTied) return;

        armDamage += damage;
        health.TakeDamage(damage);
    }

    //两侧的机关都用完，枪也撑不住炸掉了
    public void Break()
    {
        target.SetActive(false);
        Instantiate(breakEffect, muzzle.position, Quaternion.identity);
    }

    void SetTracer(bool firing)
    {
        if (firing && !tracer.isEmitting) tracer.Play();
        else if (!firing && tracer.isEmitting) tracer.Stop();
    }

    void ShowLaser(bool visible)
    {
        laser.enabled = visible;
        laserDot.gameObject.SetActive(visible);
    }

    void DrawLaser(Vector3 endPoint)
    {
        laser.SetPosition(0, muzzle.position);
        laser.SetPosition(1, endPoint);
        laserDot.position = endPoint;
        tracer.transform.rotation = Quaternion.LookRotation(AimDirection);
    }
}
