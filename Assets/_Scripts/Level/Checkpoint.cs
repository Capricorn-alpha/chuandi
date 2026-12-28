using UnityEngine;

//存档点，玩家走过来就存档，场景重新加载之后从这里开始
//等机器人的Start都跑完才能换身体，所以排在后面
[DefaultExecutionOrder(10)]
public class Checkpoint : MonoBehaviour
{
    [SerializeField] CameraController cameraController;

    //重新加载场景会清掉所有物体，只有静态变量还在
    static bool isSaved;
    static string savedBody;

    Collider zone;

    private void Awake()
    {
        zone = GetComponent<Collider>();
    }

    private void Start()
    {
        if (isSaved) Load();
    }

    private void Update()
    {
        var player = RobotController.Player;
        if (player == null || !zone.bounds.Contains(player.ChestPosition)) return;

        isSaved = true;
        savedBody = player.name;
    }

    //找到存档时用的那具身体，把意识传过去，再放到存档点上
    void Load()
    {
        var body = RobotController.All.Find(robot => robot.name == savedBody);

        //找不到就用开局的身体
        if (body == null) body = RobotController.Player;

        RobotController.TransferPlayer(body);
        body.MoveTo(transform.position, transform.rotation);

        cameraController.SkipSwitch();
        cameraController.SetRotation(transform.rotation);
    }
}
