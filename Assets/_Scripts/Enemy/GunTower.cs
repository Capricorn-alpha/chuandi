using UnityEngine;

//踩住踏板才会从地下升起来的机枪塔，骇入之后按住左键开火，用来打Boss被拴住的手臂
public class GunTower : Machine
{
    [SerializeField] Transform body;
    [SerializeField] Transform head;
    [SerializeField] Transform muzzle;

    //镜头要从炮管上面看过去，不然会被挡住
    [SerializeField] Transform viewPoint;
    [SerializeField] ParticleSystem tracer;
    [SerializeField] LayerMask hitMask;

    [Header("Rise")]
    [SerializeField] float hideDepth = 2f;
    [SerializeField] float riseSpeed = 2f;

    [Header("Firing")]
    [SerializeField] float turnSpeed = 180f;
    [SerializeField] float damage = 2f;
    [SerializeField] float fireInterval = 0.1f;
    [SerializeField] float range = 40f;

    public bool IsRaised { get; set; }

    //完全升起来之后才能骇入
    public override bool CanBeHacked => base.CanBeHacked && IsRaised && transform.position == raisedPosition;

    public override Transform ViewTarget => viewPoint;

    public override Vector3 TagPosition => head.position + Vector3.up * 1.4f;
    public override Vector3 ChestPosition => head.position + Vector3.up * 0.6f;

    Transform cam;
    Vector3 raisedPosition;
    bool isFiring;
    float fireTimer;

    private void Awake()
    {
        cam = Camera.main.transform;

        //场景里摆的是升起来的位置，开始的时候藏到地下
        raisedPosition = transform.position;
        transform.position += Vector3.down * hideDepth;
    }

    private void Update()
    {
        Vector3 position = IsRaised ? raisedPosition : raisedPosition + Vector3.down * hideDepth;
        transform.position = Vector3.MoveTowards(transform.position, position, riseSpeed * Time.deltaTime);
    }

    //按住左键的时候每帧都要调用
    public void Fire()
    {
        isFiring = true;
    }

    //和十字弓一样，等镜头摆好了再瞄准
    private void LateUpdate()
    {
        if (IsControlled)
            TurnTo(GetAimPoint() - muzzle.position);

        SetTracer(isFiring);

        if (isFiring)
            Shoot();

        isFiring = false;
    }

    void TurnTo(Vector3 direction)
    {
        Vector3 angles = Quaternion.LookRotation(direction).eulerAngles;
        float step = turnSpeed * Time.deltaTime;

        //炮身只左右转，枪管只上下抬
        body.rotation = Quaternion.Euler(0, Mathf.MoveTowardsAngle(body.eulerAngles.y, angles.y, step), 0);
        head.localRotation = Quaternion.Euler(Mathf.MoveTowardsAngle(head.localEulerAngles.x, angles.x, step), 0, 0);
    }

    void Shoot()
    {
        fireTimer -= Time.deltaTime;
        if (fireTimer > 0) return;

        fireTimer = fireInterval;

        if (!Physics.Raycast(muzzle.position, head.forward, out RaycastHit hit, range, hitMask, QueryTriggerInteraction.Ignore)) return;

        //只有枪上的靶子会算伤害
        if (hit.collider.TryGetComponent(out RopeTarget target))
            target.GetComponentInParent<BossGun>().HitArm(damage);
    }

    //准星指着的位置，从机枪塔前面开始检测
    Vector3 GetAimPoint()
    {
        Vector3 start = cam.position + cam.forward * 3f;

        if (Physics.Raycast(start, cam.forward, out RaycastHit hit, range, hitMask, QueryTriggerInteraction.Ignore))
            return hit.point;

        return start + cam.forward * range;
    }

    void SetTracer(bool firing)
    {
        if (firing && !tracer.isEmitting) tracer.Play();
        else if (!firing && tracer.isEmitting) tracer.Stop();
    }
}
