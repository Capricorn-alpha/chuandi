using UnityEngine;

//墙上的火箭炮台，看到玩家就开火，骇入之后可以从这里继续往外扫描
public class RocketTurret : Machine
{
    [SerializeField] Transform body;
    [SerializeField] Transform head;
    [SerializeField] Transform[] firePoints;
    [SerializeField] Rocket rocketPrefab;
    [SerializeField] LayerMask obstacleMask;

    [SerializeField] float range = 13f;
    [SerializeField] float turnSpeed = 90f;
    [SerializeField] float fireInterval = 3f;

    public override Transform ViewTarget => head;

    public override Vector3 TagPosition => transform.position + Vector3.up * 1.5f;
    public override Vector3 ChestPosition => head.position + Vector3.up * 0.3f;

    Transform cam;
    Rocket rocket;
    int fireIndex;
    float fireTimer;

    private void Awake()
    {
        cam = Camera.main.transform;
        fireTimer = fireInterval;
    }

    public override void Exit()
    {
        base.Exit();

        //意识刚离开的时候不会马上开火
        fireTimer = fireInterval;
    }

    private void Update()
    {
        if (IsControlled)
        {
            //扫描的时候时间会变慢，炮台要跟得上镜头
            TurnTo(cam.forward, Time.unscaledDeltaTime);
            return;
        }

        if (IsBeingHacked || !CanSeePlayer()) return;

        Vector3 target = RobotController.Player.ChestPosition;
        TurnTo(target - head.position, Time.deltaTime);

        //上一枚炸掉之后才装下一枚
        if (rocket != null) return;

        fireTimer -= Time.deltaTime;
        if (fireTimer <= 0)
            Fire(target);
    }

    bool CanSeePlayer()
    {
        //意识在十字弓里，留下的身体和关机一样，不用打
        if (Current != null) return false;

        var player = RobotController.Player;
        if (player == null || player.Fighter.IsDead) return false;

        if (Vector3.Distance(player.ChestPosition, ChestPosition) > range) return false;

        return !Physics.Linecast(ChestPosition, player.ChestPosition, obstacleMask);
    }

    void TurnTo(Vector3 direction, float deltaTime)
    {
        Vector3 angles = Quaternion.LookRotation(direction).eulerAngles;
        float step = turnSpeed * deltaTime;

        //炮身只左右转，炮管只上下抬
        body.rotation = Quaternion.Euler(0, Mathf.MoveTowardsAngle(body.eulerAngles.y, angles.y, step), 0);
        head.localRotation = Quaternion.Euler(Mathf.MoveTowardsAngle(head.localEulerAngles.x, angles.x, step), 0, 0);
    }

    void Fire(Vector3 target)
    {
        fireTimer = fireInterval;

        //左右两个炮管轮流发射
        var firePoint = firePoints[fireIndex];
        fireIndex = (fireIndex + 1) % firePoints.Length;

        rocket = Instantiate(rocketPrefab, firePoint.position, Quaternion.LookRotation(target - firePoint.position));
    }
}
