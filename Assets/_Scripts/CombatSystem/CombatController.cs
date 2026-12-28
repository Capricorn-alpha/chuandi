using UnityEngine;

public class CombatController : MonoBehaviour
{
    RobotController targetEnemy;
    public RobotController TargetEnemy
    {
        get => targetEnemy;
        set
        {
            targetEnemy = value;

            if (targetEnemy == null)
            {
                CombatMode = false;
            }
        }
    }


    bool combatMode;
    public bool CombatMode
    {
        get => combatMode;
        set
        {
            combatMode = value;

            if(TargetEnemy == null)
            {
                combatMode = false;
            }

            animator.SetBool("combatMode", combatMode || aimMode);
        }
    }

    bool aimMode;
    public bool AimMode
    {
        get => aimMode;
        set
        {
            if (aimMode == value) return;

            aimMode = value;
            animator.SetBool("combatMode", combatMode || aimMode);
        }
    }

    //准星指着的位置
    public Vector3 AimPoint { get; private set; }

    MeleeFighter meleeFighter;
    Animator animator;
    CameraController cam;
    RobotController robot;

    private void Awake()
    {
        meleeFighter = GetComponent<MeleeFighter>();
        animator = GetComponent<Animator>();
        cam = Camera.main.GetComponent<CameraController>();
        robot = GetComponent<RobotController>();
    }

    private void Update()
    {
        if (!robot.IsPlayer || !robot.InputEnabled || meleeFighter.IsDead)
        {
            AimMode = false;
            return;
        }

        //远程机器人按住右键瞄准，瞄准的时候才能开枪
        if (meleeFighter.IsRanged)
        {
            AimMode = Input.GetMouseButton(1);

            if (AimMode && Input.GetButtonDown("Attack"))
                meleeFighter.TryToAttack();

            return;
        }

        if (Input.GetButtonDown("Attack"))
        {
            var enemy = EnemyManager.i.GetAttackingEnemy();
            if (meleeFighter.CanCounter(enemy))
            {
                StartCoroutine(meleeFighter.PerformCounterAttack(enemy));
            }
            else 
            {
                meleeFighter.TryToAttack(TargetEnemy);

                CombatMode = true;
            }
        }

        if (Input.GetButtonDown("LockOn"))
        {
            CombatMode = !CombatMode;
        }
    }

    //等镜头移动完再算准星的位置
    private void LateUpdate()
    {
        if (!robot.IsPlayer) return;

        //从玩家前面开始检测
        var camTransform = cam.transform;
        var start = camTransform.position + camTransform.forward * Vector3.Distance(camTransform.position, robot.ChestPosition);

        if (Physics.Raycast(start, camTransform.forward, out RaycastHit hit, 100f, LayerMask.GetMask("Obstacles", "Enemy"), QueryTriggerInteraction.Ignore))
            AimPoint = hit.point;
        else
            AimPoint = start + camTransform.forward * 100f;
    }

    private void OnAnimatorMove()
    {
        //关机的身体和挂在绳子上的身体不用跟着动画移动
        if (robot.IsShutDown || robot.IsHanging) return;

        if(!meleeFighter.InCounter && !meleeFighter.IsNearTarget)
        {
            if (robot.CharacterController.enabled)
                robot.CharacterController.Move(animator.deltaPosition);
            else
                transform.position += animator.deltaPosition;
        }

        transform.rotation *= animator.deltaRotation;
    }

    public Vector3 GetTargetingDir()
    {
        return cam.PlanarRotation * Vector3.forward;
    }
}
