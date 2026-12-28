using UnityEngine;

//十字弓和靶子之间的绳子，玩家贴着绳子走到悬崖对面
public class Rope : MonoBehaviour
{
    [SerializeField] Transform startPoint;
    [SerializeField] float sag = 1.6f;

    //只拴东西、不挂人的绳子，grabZone和landPoint空着就行
    [Header("Hanging")]
    [SerializeField] Collider grabZone;
    [SerializeField] Transform landPoint;
    [SerializeField] float hangHeight = 1.9f;
    [SerializeField] float jumpSpeed = 5f;
    [SerializeField] float moveSpeed = 2.5f;

    LineRenderer line;
    Vector3 endPosition;

    //挂在绳子上的机器人
    RobotController rider;

    //在绳子上的位置，0是十字弓，1是靶子
    float progress;
    float grabProgress;
    float landProgress;

    private void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.enabled = false;

        //没有绳子的时候也不用显示提示
        if (grabZone != null)
            grabZone.gameObject.SetActive(false);
    }

    //弩箭射中靶子之后把绳子挂起来
    public void Tie(Vector3 point)
    {
        endPosition = point;

        for (int i = 0; i < line.positionCount; i++)
            line.SetPosition(i, GetPoint((float)i / (line.positionCount - 1)));

        line.enabled = true;

        if (grabZone == null) return;

        landProgress = GetProgress(landPoint.position);
        grabZone.gameObject.SetActive(true);
    }

    private void Update()
    {
        if (!line.enabled || grabZone == null) return;

        if (rider != null)
            Move();
        else if (Input.GetKeyDown(KeyCode.E) && CanGrab(RobotController.Player))
            Grab(RobotController.Player);
    }

    //只有人形机器人有手可以抓绳子
    bool CanGrab(RobotController robot)
    {
        return robot.InputEnabled && !robot.Fighter.InAction && robot.Animator.isHuman
            && grabZone.bounds.Contains(robot.ChestPosition);
    }

    void Grab(RobotController robot)
    {
        rider = robot;
        rider.Hang(true);

        progress = GetProgress(rider.transform.position);
        grabProgress = progress;
    }

    void Move()
    {
        //身体被打坏，意识已经回到别的身体里了
        if (!rider.IsPlayer)
        {
            LetGo();
            return;
        }

        if (rider.Fighter.IsDead)
        {
            rider.CharacterController.Move(Physics.gravity * Time.deltaTime);
            return;
        }

        progress += Input.GetAxisRaw("Vertical") * moveSpeed * Time.deltaTime / Vector3.Distance(startPoint.position, endPosition);

        //到了对面，或者退回起点，就松手落地
        if (progress >= landProgress || progress < grabProgress)
        {
            LetGo();
            return;
        }

        //刚抓的时候会先跳上去，之后一直贴着绳子
        Vector3 hangPosition = GetPoint(progress) + Vector3.down * hangHeight;
        rider.transform.position = Vector3.MoveTowards(rider.transform.position, hangPosition, jumpSpeed * Time.deltaTime);

        Vector3 direction = endPosition - startPoint.position;
        direction.y = 0f;
        rider.transform.rotation = Quaternion.RotateTowards(rider.transform.rotation, Quaternion.LookRotation(direction), rider.Class.RotationSpeed * Time.deltaTime);
    }

    void LetGo()
    {
        rider.Hang(false);
        rider = null;
    }

    //中间往下坠的绳子
    Vector3 GetPoint(float t)
    {
        return Vector3.Lerp(startPoint.position, endPosition, t) + Vector3.down * sag * 4f * t * (1f - t);
    }

    //离绳子上哪个位置最近，只看水平方向
    float GetProgress(Vector3 position)
    {
        Vector3 direction = endPosition - startPoint.position;
        direction.y = 0f;

        return Vector3.Dot(position - startPoint.position, direction) / direction.sqrMagnitude;
    }
}
