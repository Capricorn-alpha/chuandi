using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;

public enum AttackStates { Idle,WindUp, Impact, Cooldown}

public class MeleeFighter : MonoBehaviour
{
    [SerializeField] List<AttackData> attacks;
    [SerializeField] GameObject sword;
    [SerializeField] Transform firePoint;

    [Header("Target")]
    [SerializeField] float attackDistance = 1.2f;
    [SerializeField] float maxTargetDistance = 4f;
    [SerializeField] float dashSpeed = 6f;

    [Header("Counter")]
    [SerializeField] float counterDistance = 2.5f;
    [SerializeField] float counterDamage = 25f;
    [SerializeField] float counterImpactTime = 0.3f;

    public event Action OnHit;
    public event Action OnHitEnd;
    public event Action OnDeath;

    public float Health { get; private set; }
    public bool IsDead => Health <= 0;

    BoxCollider swordCollider;
    SphereCollider leftHandCollider, rightHandCollider, leftFootCollider, rightFootCollider;

    Animator animator;
    RobotController robot;

    //这一下要打的敌人，没有的话就原地出招
    RobotController target;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        robot = GetComponent<RobotController>();
        Health = robot.Class.MaxHealth;
    }

    private void Start()
    {
        if(sword != null)
        {
            swordCollider = sword.GetComponent<BoxCollider>();
            leftHandCollider = animator.GetBoneTransform(HumanBodyBones.LeftHand).GetComponent<SphereCollider>();
            rightHandCollider = animator.GetBoneTransform(HumanBodyBones.RightHand).GetComponent<SphereCollider>();
            leftFootCollider = animator.GetBoneTransform(HumanBodyBones.LeftFoot).GetComponent<SphereCollider>();
            rightFootCollider = animator.GetBoneTransform(HumanBodyBones.RightFoot).GetComponent<SphereCollider>();

            DisableAllHitbox();
        }

    }

    public AttackStates AttackState { get; private set; }
    bool doCombo;
    int comboCount = 0;
    public bool InAction { get; private set; } = false;
    public bool InCounter { get; set; } = false;
    public void TryToAttack(RobotController enemy = null)
    {
        //无人机没有招式
        if (attacks.Count == 0) return;

        target = enemy;

        if (!InAction)
        {
            StartCoroutine(Attack());
        }
        else if (AttackState == AttackStates.Impact || AttackState == AttackStates.Cooldown)
        {
            doCombo = true;
        }
    }

    IEnumerator Attack()
    {   
        InAction = true;
        AttackState = AttackStates.WindUp;

        //开枪只用上半身的layer，这样可以边走边射
        int layer = IsRanged ? 2 : 1;

        animator.CrossFade(attacks[comboCount].AnimName, 0.2f, layer, 0f);
        yield return null;

        var animState = animator.GetNextAnimatorStateInfo(layer);

        float timer = 0f;
        while(timer <= animState.length) 
        {
            timer += Time.deltaTime;
            float normalizedTime = timer / animState.length;

            if (AttackState == AttackStates.WindUp)
            {
                if (InCounter) break;

                MoveToTarget();

                if(normalizedTime >= attacks[comboCount].ImpactStartTime)
                {
                    AttackState = AttackStates.Impact;
                    EnableHitbox(attacks[comboCount]);
                }
            }
            else if (AttackState == AttackStates.Impact)
            {
                if (normalizedTime >= attacks[comboCount].ImpactEndTime)
                {
                    AttackState = AttackStates.Cooldown;
                    DisableAllHitbox();
                }
            }
            else if (AttackState == AttackStates.Cooldown)
            {
                if (doCombo)
                {
                    doCombo = false;
                    comboCount = (comboCount + 1) % attacks.Count;

                    StartCoroutine(Attack());
                    yield break;
                }
            }

            yield return null;
        }

        AttackState = AttackStates.Idle;
        comboCount = 0;
        InAction = false;
    }

    //起手的时候转向敌人，再调整到合适的攻击距离
    void MoveToTarget()
    {
        if (target == null || target.Fighter.IsDead) return;

        var dir = target.transform.position - transform.position;
        dir.y = 0;

        //太远了就不追
        if (dir.magnitude > maxTargetDistance) return;

        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), robot.Class.RotationSpeed * Time.deltaTime);

        //离得远就冲过去，贴得太近就慢慢退开一点
        float distance = dir.magnitude - attackDistance;
        float speed = distance > 0 ? dashSpeed : dashSpeed / 3f;
        robot.CharacterController.Move(dir.normalized * Mathf.MoveTowards(0, distance, speed * Time.deltaTime));
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.tag != "Hitbox") return;

        var bullet = other.GetComponent<Bullet>();
        Hit(bullet != null ? bullet.Damage : other.GetComponentInParent<MeleeFighter>().AttackDamage);
    }

    //剑、子弹和爆炸都从这里扣血，机枪的子弹太密，不播放受击动作，不然会一直动不了
    public void Hit(float damage, bool playReaction = true)
    {
        if (IsDead || InCounter) return;

        TakeDamage(damage);

        if (IsDead)
            Die();
        else if (playReaction && !InAction)
            StartCoroutine(PlayHitReaction());
    }

    void TakeDamage(float damage)
    {
        Health = Mathf.Max(Health - damage, 0f);
    }

    void Die()
    {
        //攻击到一半也要停下来
        StopAllCoroutines();
        DisableAllHitbox();
        AttackState = AttackStates.Idle;

        //死了之后就一直不能行动
        InAction = true;

        animator.CrossFade("Death", 0.2f);
        if (IsRanged) animator.CrossFade("Empty", 0.2f, 2);

        OnDeath?.Invoke();
    }

    //修好之后可以重新使用
    public void Repair()
    {
        Health = robot.Class.MaxHealth;
        InAction = false;
        InCounter = false;

        animator.Rebind();
    }

    IEnumerator PlayHitReaction()
    {
        InAction = true;
        animator.CrossFade("SwordImpact", 0.2f);
        yield return null;

        OnHit?.Invoke();

        var animState = animator.GetNextAnimatorStateInfo(1);

        yield return new WaitForSeconds(animState.length * 0.8f);

        OnHitEnd?.Invoke();

        InAction = false;
    }

    public IEnumerator PerformCounterAttack(RobotController opponent)
    {
        InAction = true;

        InCounter = true;
        opponent.Fighter.InCounter = true;

        //剩下的血不够扣才会直接处决
        bool isFatal = opponent.Fighter.Health <= counterDamage;
        if (isFatal)
            opponent.Fighter.Health = 0f;

        opponent.ChangeState(isFatal ? RobotState.Dead : RobotState.GetHit);

        var dispVec = opponent.transform.position - transform.position;
        dispVec.y = 0;
        transform.rotation = Quaternion.LookRotation(dispVec);
        opponent.transform.rotation = Quaternion.LookRotation(-dispVec);

        var targetPos = opponent.transform.position - dispVec.normalized * 1f;

        animator.CrossFade("CounterAttack", 0.2f);
        if (isFatal)
            opponent.Animator.CrossFade("CounterAttackVictim", 0.2f);
        yield return null;

        var animState = animator.GetNextAnimatorStateInfo(1);

        bool hasHit = isFatal;
        float timer = 0f;
        while (timer <= animState.length)
        {
            transform.position = Vector3.MoveTowards(transform.position, targetPos, 5 * Time.deltaTime);

            if (!hasHit && timer >= animState.length * counterImpactTime)
            {
                hasHit = true;
                opponent.Fighter.TakeCounterHit(counterDamage);
            }

            yield return null;

            timer += Time.deltaTime;
        }


        InCounter = false;
        opponent.Fighter.InCounter = false;
        InAction = false;
    }

    void TakeCounterHit(float damage)
    {
        InCounter = false;

        TakeDamage(damage);
        StartCoroutine(PlayHitReaction());
    }

    void EnableHitbox(AttackData attack)
    {
        switch (attack.HitboxToUse)
        {
            case AttackHitBox.Sword:
                swordCollider.enabled = true;
                break;
            case AttackHitBox.LeftHand: 
                leftHandCollider.enabled = true;
                break;
            case AttackHitBox.RightHand:
                rightHandCollider.enabled = true;
                break;
            case AttackHitBox.LeftFoot:
                leftFootCollider.enabled = true;
                break;
            case AttackHitBox.RightFoot:
                rightFootCollider.enabled = true;
                break;
            case AttackHitBox.Bullet:
                Shoot(attack);
                break;
        }
    }

    void Shoot(AttackData attack)
    {
        bool isPlayer = gameObject.layer == LayerMask.NameToLayer("Player");

        //玩家朝准星开枪，敌人朝正前方开枪
        var dir = isPlayer ? GetComponent<CombatController>().AimPoint - firePoint.position : transform.forward;

        var bullet = Instantiate(attack.BulletPrefab, firePoint.position, Quaternion.LookRotation(dir));
        bullet.layer = LayerMask.NameToLayer(isPlayer ? "PlayerHitbox" : "EnemyHitbox");
        bullet.GetComponent<Bullet>().Damage = attack.Damage;
    }

    void DisableAllHitbox()
    {
        if(swordCollider != null)
            swordCollider.enabled = false;

        if(leftHandCollider != null)
            leftHandCollider.enabled = false;
        
        if(rightHandCollider != null)
            rightHandCollider.enabled = false;

        if(leftFootCollider != null)
            leftFootCollider.enabled = false;

        if(rightFootCollider != null)
            rightFootCollider.enabled = false;
    }

    public List<AttackData> Attacks => attacks;

    public float AttackDamage => attacks[comboCount].Damage;

    public bool IsRanged => firePoint != null;

    public bool IsShooting => IsRanged && AttackState != AttackStates.Idle;

    public bool IsNearTarget => AttackState != AttackStates.Idle && target != null && !target.Fighter.IsDead
        && Vector3.Distance(target.transform.position, transform.position) <= attackDistance;

    public bool IsCounterable => AttackState == AttackStates.WindUp && comboCount == 0;

    public bool CanCounter(RobotController enemy)
    {
        if (enemy == null || InAction || attacks.Count == 0 || !enemy.Fighter.IsCounterable) return false;

        return Vector3.Distance(enemy.transform.position, transform.position) <= counterDistance;
    }
}
