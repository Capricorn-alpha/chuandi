using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public enum RobotState
{
    Idle,
    CombatMovement,
    Attack,
    RetreatAfterAttack,
    Dead,
    GetHit
}
public class RobotController : Hackable
{
    // 玩家现在控制的机器人
    public static RobotController Player { get; private set; }

    public static List<RobotController> All { get; private set; } = new List<RobotController>();

    // 玩家用过的身体，被打坏之后意识会回到上一具
    static List<RobotController> usedBodies = new List<RobotController>();

    [SerializeField] RobotData robotData;
    [SerializeField] bool startAsPlayer = false;
    [SerializeField] float restartDelay = 2f;

    [SerializeField] float groundCheckRadius = 0.2f;
    [SerializeField] Vector3 groundCheckOffset;
    [SerializeField] LayerMask groundLayer;

    public override RobotData Class => robotData;
    public float Fov => robotData.Fov;

    public List<MeleeFighter> TargetsInRange { get; private set; } = new List<MeleeFighter>();
    public MeleeFighter Target { get; set; }
    public float CombatMovementTimer { get; set; } = 0f;

    public StateMachine<RobotController> StateMachine { get; private set; }

    Dictionary<RobotState, State<RobotController>> stateDict;

    public NavMeshAgent NavAgent { get; private set; }
    public CharacterController CharacterController { get; private set; }
    public Animator Animator { get; private set; }
    public MeleeFighter Fighter { get; private set; }
    public CombatController Combat { get; private set; }
    public SkinnedMeshHighlighter MeshHighlighter { get; private set; }
    public VisionSensor VisionSensor { get; set; }

    public bool IsPlayer => Player == this;

    // 玩家离开之后机器人后就自动关机
    public bool IsShutDown { get; private set; }

    // 扫描和骇入的时候关掉鼠标左键的攻击输入，避免误操作
    public bool InputEnabled { get; set; } = true;

    // 挂在绳子上的时候，由绳子来移动身体
    public bool IsHanging { get; private set; }

    bool isGrounded;

    float ySpeed;
    Quaternion targetRotation;

    float hackCooldownTimer;

    // 第一次被骇入时的位置
    Vector3 hackedPosition;
    Quaternion hackedRotation;

    CameraController cameraController;

    private void Awake()
    {
        cameraController = Camera.main.GetComponent<CameraController>();

        NavAgent = GetComponent<NavMeshAgent>();
        CharacterController = GetComponent<CharacterController>();
        Animator = GetComponent<Animator>();
        Fighter = GetComponent<MeleeFighter>();
        Combat = GetComponent<CombatController>();
        MeshHighlighter = GetComponent<SkinnedMeshHighlighter>();

        stateDict = new Dictionary<RobotState, State<RobotController>>();
        stateDict[RobotState.Idle] = GetComponent<IdleState>();
        stateDict[RobotState.CombatMovement] = GetComponent<CombatMovementState>();
        stateDict[RobotState.Attack] = GetComponent<AttackState>();
        stateDict[RobotState.RetreatAfterAttack] = GetComponent<RetreatAfterAttackState>();
        stateDict[RobotState.Dead] = GetComponent<DeadState>();
        stateDict[RobotState.GetHit] = GetComponent<GetHitState>();

        StateMachine = new StateMachine<RobotController>(this);

        if (startAsPlayer)
        {
            Player = this;
            usedBodies.Clear();
            AddUsedBody(this);
        }
    }

    private void OnEnable()
    {
        All.Add(this);
    }

    private void OnDisable()
    {
        All.Remove(this);
    }

    private void Start()
    {
        Fighter.OnHit += () => ChangeState(RobotState.GetHit);
        Fighter.OnDeath += Die;

        if (IsPlayer)
            EnterPlayerControl();
        else
            StateMachine.ChangeState(stateDict[RobotState.Idle]);
    }

    public void ChangeState(RobotState state)
    {
        // 被玩家控制的和关机的都不走AI，死了也不能再切换状态
        if (IsPlayer || IsShutDown || IsInState(RobotState.Dead)) return;

        StateMachine.ChangeState(stateDict[state]);
    }

    public bool IsInState(RobotState state)
    {
        if(stateDict == null || StateMachine == null || StateMachine.CurrentState == null) return false;

        return StateMachine.CurrentState == stateDict[state];
    }

    private void Update()
    {
        // 骇入的时候有慢动作，所以冷却不能用deltaTime
        if (hackCooldownTimer > 0)
            hackCooldownTimer -= Time.unscaledDeltaTime;

        if (IsShutDown) return;

        if (IsPlayer)
            PlayerUpdate();
        else
            AIUpdate();
    }

    void Die()
    {
        if (IsPlayer)
        {
            StartCoroutine(ReturnToLastBody());
            return;
        }

        ChangeState(RobotState.Dead);

        // 关机的身体不走状态机，所以碰撞在这里关
        CharacterController.enabled = false;
    }

    // 玩家的身体被打坏之后等一会，意识回到上一具身体
    IEnumerator ReturnToLastBody()
    {
        yield return new WaitForSecondsRealtime(restartDelay);

        // 死之前已经骇入成功的话，还可以传递到新的身体里
        if (!IsPlayer) yield break;

        // Boss战里死了，从门前的存档点重新打
        if (BossController.i != null && BossController.i.InFight)
        {
            Restart();
            yield break;
        }

        usedBodies.Remove(this);
        var lastBody = usedBodies.FindLast(body => body != null && !body.Fighter.IsDead);

        // 没有别的身体了，只能重新开始
        if (lastBody == null)
        {
            Restart();
            yield break;
        }

        TransferPlayer(lastBody);
        Repair();
    }

    // 碰过存档点的话，加载完会回到存档点
    void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // 坏掉的身体修好，放回被骇入时的位置，玩家可以再来一次
    void Repair()
    {
        MoveTo(hackedPosition, hackedRotation);
        Fighter.Repair();
    }

    // CharacterController开着的时候不能直接改位置
    public void MoveTo(Vector3 position, Quaternion rotation)
    {
        CharacterController.enabled = false;
        transform.SetPositionAndRotation(position, rotation);
        CharacterController.enabled = true;

        targetRotation = rotation;
    }

    public void Hang(bool hanging)
    {
        IsHanging = hanging;
        InputEnabled = !hanging;

        // 松手之后从静止开始往下落
        ySpeed = 0f;
        targetRotation = transform.rotation;
    }

    static void AddUsedBody(RobotController body)
    {
        // 回到用过的身体，只去掉它后面的记录
        int index = usedBodies.IndexOf(body);
        if (index >= 0)
        {
            usedBodies.RemoveRange(index + 1, usedBodies.Count - index - 1);
            return;
        }

        body.hackedPosition = body.transform.position;
        body.hackedRotation = body.transform.rotation;
        usedBodies.Add(body);
    }

    // 这部分的作用是原来PlayerController里的
    void PlayerUpdate()
    {
        if (IsHanging)
        {
            Animator.SetFloat("forwardSpeed", 0f, 0.2f, Time.deltaTime);
            return;
        }

        if (Fighter.InAction && !Fighter.IsShooting)
        {
            Animator.SetFloat("forwardSpeed", 0f);

            //出招会转向敌人，打完不能再转回去
            targetRotation = transform.rotation;
            return;
        }

        float h = InputEnabled ? Input.GetAxisRaw("Horizontal") : 0f;
        float v = InputEnabled ? Input.GetAxisRaw("Vertical") : 0f;

        float moveAmount = Mathf.Clamp01(Math.Abs(h) + Math.Abs(v));

        var moveInput = new Vector3(h, 0, v).normalized;

        var moveDir = cameraController.PlanarRotation * moveInput;

        GroundCheck();
        if (isGrounded)
        {
            ySpeed = -0.5f;
        }
        else
        {
            ySpeed += Physics.gravity.y * Time.deltaTime;
        }

        var velocity = moveDir * robotData.MoveSpeed;

        if (Combat.CombatMode || Combat.AimMode)
        {
            velocity /= 4f;

            //瞄准的时候面向镜头，锁定的时候面向敌人
            var targetVec = Combat.AimMode ? Combat.GetTargetingDir() : Combat.TargetEnemy.transform.position - transform.position;
            targetVec.y = 0f;

            if (moveAmount > 0 || Combat.AimMode)
            {
                targetRotation = Quaternion.LookRotation(targetVec);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, robotData.RotationSpeed * Time.deltaTime);
            }

            //将速度拆分为前进和侧向分量，并将其分别设置到前进速度和横移速度的动画器参数中。
            float forwardSpeed = Vector3.Dot(velocity, transform.forward);
            Animator.SetFloat("forwardSpeed", forwardSpeed / robotData.MoveSpeed, 0.2f, Time.deltaTime);

            float angle = Vector3.SignedAngle(transform.forward, velocity, Vector3.up);
            float strafeSpeed = Mathf.Sin(angle * Mathf.Deg2Rad);
            Animator.SetFloat("strafeSpeed", strafeSpeed, 0.2f, Time.deltaTime);
        }
        else
        {
            if (moveAmount > 0)
            {
                targetRotation = Quaternion.LookRotation(moveDir);
            }

            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, robotData.RotationSpeed * Time.deltaTime);

            Animator.SetFloat("forwardSpeed", moveAmount, 0.2f, Time.deltaTime);
        }

        velocity.y = ySpeed;
        CharacterController.Move(velocity * Time.deltaTime);
    }

    void GroundCheck()
    {
        isGrounded = Physics.CheckSphere(transform.TransformPoint(groundCheckOffset), groundCheckRadius, groundLayer);
    }

    // 这部分的作用是原来EnemyController里的
    Vector3 prevPos;
    void AIUpdate()
    {
        StateMachine.Execute();

        var deltaPos = Animator.applyRootMotion? Vector3.zero: transform.position - prevPos;
        var velocity = deltaPos / Time.deltaTime;

        float forwardSpeed = Vector3.Dot(velocity, transform.forward);
        Animator.SetFloat("forwardSpeed", forwardSpeed / NavAgent.speed, 0.2f, Time.deltaTime);

        float angle = Vector3.SignedAngle(transform.forward, velocity, Vector3.up);
        float strafeSpeed = Mathf.Sin(angle * Mathf.Deg2Rad);
        Animator.SetFloat("strafeSpeed", strafeSpeed, 0.2f, Time.deltaTime);

        prevPos = transform.position;
    }

    public MeleeFighter FindTarget()
    {
        foreach (var target in TargetsInRange)
        {
            var vecToTarget = target.transform.position - transform.position;
            float angle = Vector3.Angle(transform.forward, vecToTarget);

            if (angle <= Fov/2)
            {
                return target;
            }
        }

        return null;
    }

    // 意识传递，从现在的身体换到target身上
    public static void TransferPlayer(RobotController target)
    {
        var prev = Player;
        if (target == null || target == prev) return;

        if (prev != null)
            prev.Shutdown();

        Player = target;
        AddUsedBody(target);
        target.EnterPlayerControl();

        foreach (var robot in All)
            robot.OnPlayerChanged(prev, target);
    }

    void EnterPlayerControl()
    {
        IsShutDown = false;
        InputEnabled = true;

        // 敌人身上本来没有CombatController，第一次被附身的时候再加
        if (Combat == null)
            Combat = gameObject.AddComponent<CombatController>();

        // 把AI停掉，攻击到一半的协程也要停
        foreach (var state in stateDict.Values)
        {
            if (state != null)
                state.StopAllCoroutines();
        }

        // NavMeshAgent不关的话会和CharacterController抢位置
        if (NavAgent != null)
            NavAgent.enabled = false;

        if (VisionSensor != null)
            VisionSensor.gameObject.SetActive(false);

        TargetsInRange.Clear();
        Target = null;
        EnemyManager.i.RemoveEnemyInRange(this);

        Animator.applyRootMotion = false;
        Animator.SetBool("combatMode", false);
        CharacterController.enabled = true;

        targetRotation = transform.rotation;

        SetFaction(true);
        cameraController.SetFollowTarget(transform);
    }

    void Shutdown()
    {
        IsShutDown = true;
        InputEnabled = false;

        if (Combat.TargetEnemy != null && Combat.TargetEnemy.MeshHighlighter != null)
            Combat.TargetEnemy.MeshHighlighter.HighlightMesh(false);

        Combat.TargetEnemy = null;

        Animator.SetFloat("forwardSpeed", 0f);
        Animator.SetFloat("strafeSpeed", 0f);

        SetFaction(false);
    }

    //敌我是靠layer分的，所以换身体的时候layer也要跟着换
    void SetFaction(bool isPlayer)
    {
        int playerHitbox = LayerMask.NameToLayer("PlayerHitbox");
        int enemyHitbox = LayerMask.NameToLayer("EnemyHitbox");

        gameObject.layer = LayerMask.NameToLayer(isPlayer ? "Player" : "Enemy");

        foreach (var col in GetComponentsInChildren<Collider>(true))
        {
            if (col.gameObject.layer == playerHitbox || col.gameObject.layer == enemyHitbox)
                col.gameObject.layer = isPlayer ? playerHitbox : enemyHitbox;
        }
    }

    //玩家换了身体之后，其他机器人要改成追新的身体
    void OnPlayerChanged(RobotController prev, RobotController current)
    {
        if (IsPlayer || IsShutDown || IsInState(RobotState.Dead)) return;

        if (prev != null)
            TargetsInRange.Remove(prev.Fighter);

        if (VisionSensor != null && VisionSensor.Contains(current.ChestPosition) && !TargetsInRange.Contains(current.Fighter))
        {
            TargetsInRange.Add(current.Fighter);
            EnemyManager.i.AddEnemyInRange(this);
        }

        if (prev != null && Target == prev.Fighter)
            Target = current.Fighter;
    }

    //骇入部分
    //意识在炮台或者Boss里的时候，留在原地的身体也能骇入，不然回不去
    bool IsMindAway => Machine.Current != null || (BossController.i != null && BossController.i.State == BossState.Hacked);

    public override bool CanBeHacked => robotData.Hackable && (!IsPlayer || IsMindAway) && !Fighter.IsDead;
    public override bool HackOnCooldown => hackCooldownTimer > 0;

    //从炮台里往下看，自己的身体可能就在墙脚
    public override float ExtraSelectAngle => IsPlayer ? 20f : 0f;

    public override Vector3 TagPosition => transform.position + Vector3.up * 2.2f;
    public override Vector3 ChestPosition => transform.position + Vector3.up * 1.2f;

    public override void StartHackCooldown(float seconds)
    {
        hackCooldownTimer = seconds;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(transform.TransformPoint(groundCheckOffset), groundCheckRadius);
    }
}
