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

            animator.SetBool("combatMode", combatMode);
        }
    }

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
        if (!robot.IsPlayer || !robot.InputEnabled) return;

        if (Input.GetButtonDown("Attack"))
        {
            var enemy = EnemyManager.i.GetAttackingEnemy();
            if (enemy != null && enemy.Fighter.IsCounterable && !meleeFighter.InAction)
            {
                StartCoroutine(meleeFighter.PerformCounterAttack(enemy));
            }
            else 
            {
                meleeFighter.TryToAttack();

                CombatMode = true;
            }
        }

        if (Input.GetButtonDown("LockOn"))
        {
            CombatMode = !CombatMode;
        }
    }

    private void OnAnimatorMove()
    {
        if(!meleeFighter.InCounter)
            transform.position += animator.deltaPosition;
        
        transform.rotation *= animator.deltaRotation;
    }

    public Vector3 GetTargetingDir()
    {
        var vecFromCam = transform.position - cam.transform.position;
        vecFromCam.y = 0f;
        return vecFromCam.normalized;
    }
}
