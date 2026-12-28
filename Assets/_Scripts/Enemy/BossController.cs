using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public enum BossState { Waiting, Shooting, Fighting, Kneeling, Hacked, Dead }

//第五关Boss的行动：先站着用机枪扫射，枪废了就追着玩家打，被炸到瘫痪会跪下，被骇入之后打自己
public class BossController : Hackable
{
    public static BossController i { get; private set; }

    [SerializeField] BossIntro intro;
    [SerializeField] Animator animator;
    [SerializeField] Transform leftHand;
    [SerializeField] Transform firePoint;
    [SerializeField] LayerMask obstacleMask;

    [Header("Movement")]
    [SerializeField] float walkSpeed = 2f;
    [SerializeField] float runSpeed = 6f;
    [SerializeField] float runDistance = 8f;
    [SerializeField] float strafeSpeed = 1.6f;
    [SerializeField] float rotationSpeed = 120f;
    [SerializeField] float chaseTime = 3f;

    [Header("Attack")]
    [SerializeField] List<AttackData> closeAttacks;
    [SerializeField] AttackData lungeAttack;
    [SerializeField] float attackDistance = 2.8f;
    [SerializeField] float lungeDistance = 5.5f;
    [SerializeField] float minDistance = 2.2f;
    [SerializeField] float hitRadius = 0.9f;
    [SerializeField] float restTime = 1.5f;

    [Header("Gun")]
    [SerializeField] BossGun gun;
    [SerializeField] Transform gunPoint;

    [Header("Get Hit")]
    [SerializeField] float staggerDamage = 60f;
    [SerializeField] float maxStun = 160f;
    [SerializeField] float kneelTime = 8f;

    //血量掉到这里就锁住，枪废掉、第一次被骇入、第二次被骇入之后才能继续往下打
    [SerializeField] float gunHealth = 600f;
    [SerializeField] float weakHealth = 330f;
    [SerializeField] float lastHealth = 120f;

    //枪废了，场地里剩下的机关要一起毁掉
    public event System.Action OnGunLost;

    public BossState State { get; private set; } = BossState.Waiting;

    //正在被骇入，不会站起来
    public bool IsBeingHacked { get; set; }

    //无人机自爆之前会把Boss引过去
    public Transform Lure { get; set; }

    public bool IsDead => health.IsDead;

    //过场播完之后，一直到Boss倒下
    public bool InFight => State != BossState.Waiting && State != BossState.Dead;

    //瘫痪条走到哪了，跪下之后会慢慢退回去
    public float StunPercent => stun / maxStun;

    BossHealth health;
    NavMeshAgent agent;
    CapsuleCollider body;

    Vector3 startPosition;
    Vector3 prevPos;
    float damageTaken;
    float stun;
    bool wasHacked;

    private void Awake()
    {
        i = this;

        health = GetComponent<BossHealth>();
        agent = GetComponent<NavMeshAgent>();
        body = GetComponent<CapsuleCollider>();
    }

    private void Start()
    {
        intro.OnFinished += StartFight;
        health.OnDamaged += OnDamaged;
        health.OnDeath += Die;
        gun.OnTied += OnGunTied;
        gun.OnFreed += OnGunFreed;
    }

    private void Update()
    {
        if (!agent.enabled) return;

        var velocity = (transform.position - prevPos) / Time.deltaTime;
        animator.SetFloat("forwardSpeed", Vector3.Dot(velocity, transform.forward) / runSpeed, 0.2f, Time.deltaTime);
        animator.SetFloat("strafeSpeed", Vector3.Dot(velocity, transform.right) / strafeSpeed, 0.2f, Time.deltaTime);

        prevPos = transform.position;

        PushRobots();
    }

    //把挡路的机器人往旁边推开，不然它们会被Boss的碰撞体顶到半空
    void PushRobots()
    {
        var center = transform.TransformPoint(body.center);
        float radius = body.radius * transform.localScale.x;

        foreach (var robot in RobotController.All)
        {
            if (robot.Fighter.IsDead) continue;

            var dir = robot.transform.position - center;
            dir.y = 0;

            var controller = robot.CharacterController;
            float overlap = radius + controller.radius + controller.skinWidth - dir.magnitude;
            if (overlap <= 0) continue;

            //没被骇入过的机器人还开着NavMeshAgent，要用它来移动
            if (robot.NavAgent != null && robot.NavAgent.enabled)
                robot.NavAgent.Move(dir.normalized * overlap);
            else
                controller.Move(dir.normalized * overlap + Vector3.down);
        }
    }

    //过场播完才开打，过场里的位置由Timeline控制
    void StartFight()
    {
        startPosition = transform.position;
        prevPos = transform.position;
        agent.enabled = true;

        StartCoroutine(HoldGun());
    }

    //第一阶段：站在掩体中间，用机枪扫射
    IEnumerator HoldGun()
    {
        State = BossState.Shooting;
        health.MinHealth = gunHealth;

        RaiseGun(true);
        yield return BackToGunPoint();

        gun.StartFire();
        while (true)
        {
            Face(gun.AimDirection);
            yield return null;
        }
    }

    IEnumerator BackToGunPoint()
    {
        while (true)
        {
            var offset = gunPoint.position - transform.position;
            offset.y = 0;
            if (offset.magnitude < 0.05f) yield break;

            FaceTarget();
            agent.Move(Vector3.ClampMagnitude(offset, walkSpeed * Time.deltaTime));
            yield return null;
        }
    }

    void OnGunTied(BossTrap trap)
    {
        StopActing();
        StartCoroutine(BeTied(trap));
    }

    //手被绳子拽向十字弓，举着枪动不了，要等手臂挨够打才挣得开
    IEnumerator BeTied(BossTrap trap)
    {
        yield return PlayAction("SwordImpact");
        RaiseGun(true);

        while (true)
        {
            Face(trap.Crossbow.transform.position - transform.position);
            yield return null;
        }
    }

    void OnGunFreed(BossTrap trap)
    {
        StopActing();
        StartCoroutine(SmashTrap(trap));
    }

    //挣断绳子之后，把这一侧的机枪塔和十字弓都打掉
    IEnumerator SmashTrap(BossTrap trap)
    {
        yield return PlayAction("SwordImpact");
        RaiseGun(true);

        yield return Smash(trap.Tower);
        yield return Smash(trap.Crossbow);

        StartCoroutine(gun.HasTrapsLeft ? HoldGun() : LoseGun());
    }

    IEnumerator Smash(Machine machine)
    {
        gun.Smash(machine);
        while (!machine.IsBroken)
        {
            Face(gun.AimDirection);
            yield return null;
        }
    }

    //两侧的机关都打掉之后枪也炸了，吼一声进入第二阶段
    IEnumerator LoseGun()
    {
        gun.Break();
        RaiseGun(false);

        yield return PlayAction("SwordImpact");
        OnGunLost?.Invoke();

        yield return PlayAction("Roar");
        StartCoroutine(Fight());
    }

    void RaiseGun(bool raised)
    {
        animator.SetBool("combatMode", raised);
        animator.SetBool("shooting", raised);
    }

    //第二阶段：追着玩家打
    IEnumerator Fight()
    {
        State = BossState.Fighting;
        health.MinHealth = wasHacked ? lastHealth : weakHealth;

        while (true)
        {
            yield return null;

            if (!HasTarget)
            {
                yield return WaitForTarget();
                continue;
            }

            yield return TurnToTarget();
            yield return ChooseAction();
        }
    }

    IEnumerator ChooseAction()
    {
        if (DistanceToTarget <= attackDistance)
            return Attack(closeAttacks[Random.Range(0, closeAttacks.Count)]);

        if (Lure != null || DistanceToTarget > lungeDistance || Random.value < 0.5f)
            return Chase();

        return Attack(lungeAttack);
    }

    //玩家倒下或者不在房间里，回到中间等着
    IEnumerator WaitForTarget()
    {
        if (RobotController.Player.Fighter.IsDead)
            yield return PlayAction("Roar");

        agent.speed = walkSpeed;
        agent.SetDestination(startPosition);

        yield return new WaitUntil(() => HasTarget);
        agent.ResetPath();
    }

    //玩家在侧面或者背后就先转过去
    IEnumerator TurnToTarget()
    {
        float angle = Vector3.SignedAngle(transform.forward, DirToTarget, Vector3.up);
        if (Lure != null || Mathf.Abs(angle) < 60f) yield break;

        if (Mathf.Abs(angle) > 135f)
            yield return PlayAction("Turn180");
        else
            yield return PlayAction(angle > 0 ? "Turn90R" : "Turn90L");
    }

    //离得远就跑过去，近了就慢慢走，追一会追不上就换别的动作
    IEnumerator Chase()
    {
        agent.speed = Lure != null || DistanceToTarget > runDistance ? runSpeed : walkSpeed;

        float timer = chaseTime;
        while (timer > 0 && HasTarget && DistanceToTarget > attackDistance)
        {
            timer -= Time.deltaTime;
            agent.SetDestination(TargetPosition);
            yield return null;
        }

        agent.ResetPath();
    }

    IEnumerator Attack(AttackData attack)
    {
        animator.CrossFade(attack.AnimName, 0.2f, 1, 0f);
        yield return null;

        float length = animator.GetNextAnimatorStateInfo(1).length;
        float timer = 0f;
        bool hasHit = false;

        while (IsActing)
        {
            timer += Time.deltaTime;
            float normalizedTime = timer / length;

            //起手的时候还会跟着玩家转，打出去就不转了
            if (normalizedTime < attack.ImpactStartTime)
                FaceTarget();
            else if (normalizedTime <= attack.ImpactEndTime && !hasHit)
                hasHit = HitPlayer(attack.Damage);

            yield return null;
        }

        yield return Rest();
    }

    //拳头碰到玩家就扣血，一招只算一次
    bool HitPlayer(float damage)
    {
        //意识在炮台或者火箭里，留下的空身体不会挨打
        if (Machine.Current != null) return false;

        if (!Physics.CheckSphere(leftHand.position, hitRadius, LayerMask.GetMask("Player"))) return false;

        RobotController.Player.Fighter.Hit(damage);
        return true;
    }

    //打完一招绕着玩家走几步，给玩家反击的机会
    IEnumerator Rest()
    {
        animator.SetBool("combatMode", true);

        int strafeDir = Random.Range(0, 2) == 0 ? 1 : -1;
        float timer = restTime;
        while (timer > 0 && Lure == null)
        {
            timer -= Time.deltaTime;
            FaceTarget();
            agent.Move(transform.right * strafeDir * strafeSpeed * Time.deltaTime);
            yield return null;
        }

        animator.SetBool("combatMode", false);
    }

    //挨打攒够伤害才会后仰一下，不然会一直被打断
    void OnDamaged(float damage)
    {
        if (State != BossState.Fighting) return;

        damageTaken += damage;
        if (damageTaken < staggerDamage || IsActing) return;

        damageTaken = 0f;
        StopActing();
        StartCoroutine(Stagger());
    }

    IEnumerator Stagger()
    {
        yield return PlayAction("SwordImpact");
        StartCoroutine(Fight());
    }

    //被火箭和无人机炸到会涨瘫痪条，涨满就跪下，这时候可以骇入
    public void HitByExplosion(float damage, float stunDamage)
    {
        //枪炸坏的时候也会生成爆炸，那只是效果
        if (stunDamage <= 0) return;

        health.TakeDamage(damage);

        //枪废了之后才会涨瘫痪条
        if (State != BossState.Fighting && State != BossState.Kneeling) return;

        if (State == BossState.Fighting)
            stun = Mathf.Min(stun + stunDamage, maxStun);

        StopActing();
        StartCoroutine(State == BossState.Kneeling || stun >= maxStun ? KneelDown() : Stagger());
    }

    IEnumerator KneelDown()
    {
        //已经跪着的话只重新计时
        if (State != BossState.Kneeling)
        {
            State = BossState.Kneeling;
            animator.SetBool("kneeling", true);
            animator.CrossFade("KnockStart", 0.2f, 1, 0f);
        }

        float timer = kneelTime;
        while (timer > 0)
        {
            if (!IsBeingHacked) timer -= Time.deltaTime;
            stun = maxStun * timer / kneelTime;
            yield return null;
        }

        stun = 0f;
        State = BossState.Fighting;
        yield return StandUp();
        StartCoroutine(Fight());
    }

    IEnumerator StandUp()
    {
        animator.SetBool("kneeling", false);

        while (IsActing)
        {
            FaceTarget();
            yield return null;
        }
    }

    //意识进到Boss身体里，Boss站起来等着打自己
    public IEnumerator Possess()
    {
        StopActing();
        State = BossState.Hacked;
        wasHacked = true;
        health.MinHealth = 0f;
        yield return StandUp();
    }

    //每解开一道谜题打自己一次，最后一次打完会跪倒
    public IEnumerator HitSelf(AttackData attack, float[] hitTimes, bool kneelAfter)
    {
        animator.SetBool("kneeling", kneelAfter);
        animator.CrossFade(attack.AnimName, 0.2f, 1, 0f);

        float timer = 0f;
        foreach (float hitTime in hitTimes)
        {
            while (timer < hitTime)
            {
                timer += Time.deltaTime;
                yield return null;
            }

            //枪已经废了，硬要开枪就会炸膛
            if (attack.BulletPrefab != null)
                Instantiate(attack.BulletPrefab, firePoint.position, firePoint.rotation);

            health.TakeDamage(attack.Damage);
            if (IsDead) yield break;
        }

        yield return new WaitUntil(() => kneelAfter ? IsDown : !IsActing);
    }

    //骇入结束，时间用完的话Boss马上站起来反击
    public void Release(bool strikeBack)
    {
        IsBeingHacked = false;
        if (IsDead || (State != BossState.Hacked && !strikeBack)) return;

        StopActing();
        StartCoroutine(Recover(strikeBack));
    }

    IEnumerator Recover(bool strikeBack)
    {
        stun = 0f;
        State = BossState.Fighting;
        yield return StandUp();

        if (!strikeBack) yield return PlayAction("Roar");

        StartCoroutine(Fight());
    }

    void Die()
    {
        StopActing();
        State = BossState.Dead;

        animator.CrossFade(IsDown ? "KnockDeath" : "Death", 0.2f, 1, 0f);

        agent.enabled = false;
        body.enabled = false;
    }

    //做到一半的动作全部停下
    void StopActing()
    {
        StopAllCoroutines();
        agent.ResetPath();
        gun.StopFire();
        RaiseGun(false);
    }

    IEnumerator PlayAction(string animName)
    {
        animator.CrossFade(animName, 0.2f, 1, 0f);
        yield return null;
        yield return new WaitUntil(() => !IsActing);
    }

    void FaceTarget()
    {
        Face(DirToTarget);
    }

    void Face(Vector3 direction)
    {
        direction.y = 0;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), rotationSpeed * Time.deltaTime);
    }

    //出招和转身动画自带的位移，由BossRootMotion传过来
    public void ApplyRootMotion(Vector3 deltaPosition, Quaternion deltaRotation)
    {
        if (!agent.enabled) return;

        //已经贴着玩家了就不再往前冲
        if (DistanceToTarget > minDistance)
            agent.Move(deltaPosition);

        transform.rotation *= deltaRotation;
    }

    //玩家还活着，中间也没有墙挡着
    bool HasTarget
    {
        get
        {
            if (Lure != null) return true;

            return !RobotController.Player.Fighter.IsDead && !Physics.Linecast(ChestPosition, Mind.ChestPosition, obstacleMask);
        }
    }

    //意识进了炮台，Boss就去追那台炮台
    Hackable Mind
    {
        get
        {
            if (Machine.Current != null) return Machine.Current;
            return RobotController.Player;
        }
    }

    Vector3 TargetPosition => Lure != null ? Lure.position : Mind.transform.position;

    Vector3 DirToTarget
    {
        get
        {
            var dir = TargetPosition - transform.position;
            dir.y = 0;
            return dir;
        }
    }

    float DistanceToTarget => DirToTarget.magnitude;

    //第二层在播出招、受击这些全身动作
    bool IsActing => animator.IsInTransition(1) || !animator.GetCurrentAnimatorStateInfo(1).IsName("Empty");

    bool IsDown => animator.GetCurrentAnimatorStateInfo(1).IsName("KnockLoop");

    //骇入部分
    public override bool CanBeHacked => State == BossState.Kneeling;
    public override bool HackOnCooldown => false;

    public override Vector3 TagPosition => transform.position + Vector3.up * 2.4f;
    public override Vector3 ChestPosition => transform.position + Vector3.up * 1.3f;
}
