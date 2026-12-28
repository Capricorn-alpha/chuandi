using System.Collections;
using UnityEngine;

//墙上的十字弓，骇入之后可以瞄准发射，射中靶子才会挂上绳子
public class Crossbow : Machine
{
    [SerializeField] Transform top;
    [SerializeField] Transform shootPoint;
    [SerializeField] Bolt boltPrefab;
    [SerializeField] LayerMask aimMask;

    [SerializeField] float turnSpeed = 360f;
    [SerializeField] float reloadTime = 1f;

    public bool IsLoaded { get; private set; } = true;
    public bool HasMissed { get; private set; }
    public bool HasHitTarget { get; private set; }

    //绳子挂好之后就不用再骇入了
    public override bool CanBeHacked => base.CanBeHacked && !HasHitTarget;

    //挂得太高，镜头抬到最高准星也对不准
    public override float ExtraSelectAngle => 20f;

    public override Transform ViewTarget => top;

    public override Vector3 TagPosition => top.position + Vector3.up * 0.5f;
    public override Vector3 ChestPosition => top.position + Vector3.up * 0.3f;

    Transform cam;
    Animator animator;
    Vector3 aimPoint;

    private void Awake()
    {
        cam = Camera.main.transform;
        animator = GetComponentInChildren<Animator>();
    }

    //镜头贴着墙会被拉近，等它摆好了再瞄准，不然准星对着靶子也会射偏
    private void LateUpdate()
    {
        if (!IsControlled || HasHitTarget) return;

        aimPoint = GetAimPoint();

        var targetRotation = Quaternion.LookRotation(aimPoint - top.position);
        top.rotation = Quaternion.RotateTowards(top.rotation, targetRotation, turnSpeed * Time.deltaTime);
    }

    public void Fire()
    {
        if (IsLoaded)
            StartCoroutine(Shoot());
    }

    IEnumerator Shoot()
    {
        IsLoaded = false;

        var bolt = Instantiate(boltPrefab, shootPoint.position, Quaternion.LookRotation(aimPoint - shootPoint.position));
        animator.SetTrigger("Fire");

        while (!bolt.HasLanded)
            yield return null;

        if (bolt.HasHitTarget)
        {
            HasHitTarget = true;
            yield break;
        }

        //射偏了就重新装一支
        HasMissed = true;
        animator.SetTrigger("Reload");

        yield return new WaitForSeconds(reloadTime);

        HasMissed = false;
        IsLoaded = true;
    }

    //准星指着的位置，从十字弓前面开始检测
    Vector3 GetAimPoint()
    {
        Vector3 start = cam.position + cam.forward * 3f;

        if (Physics.Raycast(start, cam.forward, out RaycastHit hit, 100f, aimMask, QueryTriggerInteraction.Ignore))
            return hit.point;

        return start + cam.forward * 100f;
    }
}
