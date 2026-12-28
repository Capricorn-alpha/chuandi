using UnityEngine;

//Boss战的场地：机枪扫射的时候升起掩体、可以用两侧的机关，枪废了就毁掉机关、收回掩体，换火箭炮台开火、送来无人机
public class BossArena : MonoBehaviour
{
    [SerializeField] BossController boss;
    [SerializeField] BossGun gun;
    [SerializeField] CameraController cameraController;

    [Header("Gun")]
    [SerializeField] Transform covers;
    [SerializeField] float coverHeight = 2.5f;
    [SerializeField] float coverSpeed = 2f;
    [SerializeField] BossTrap[] traps;
    [SerializeField] GameObject clearEffect;

    [Header("Blast")]
    [SerializeField] RocketTurret rocketTurret;
    [SerializeField] DroneSpawner[] droneSpawners;

    [Header("Hints")]
    [SerializeField] HackHud hud;
    [SerializeField] GameObject gunHint;
    [SerializeField] GameObject towerHint;
    [SerializeField] GameObject blastHint;

    //玩家走进来的时候用的身体，第二阶段还要用它
    RobotController entryBody;

    private void Awake()
    {
        //过场的时候掩体藏在地下
        covers.position = Vector3.down * coverHeight;
    }

    private void Start()
    {
        boss.OnGunLost += ClearTraps;
    }

    private void Update()
    {
        if (boss.State == BossState.Waiting)
            entryBody = RobotController.Player;

        bool isShooting = boss.State == BossState.Shooting;
        bool isFighting = boss.State == BossState.Fighting;

        float height = isShooting ? 0f : -coverHeight;
        covers.position = Vector3.MoveTowards(covers.position, Vector3.up * height, coverSpeed * Time.deltaTime);

        //关掉的机关扫描不到，也不会开火
        bool canTie = isShooting && gun.CanBeTied;
        foreach (var trap in traps)
            trap.Crossbow.enabled = canTie;

        rocketTurret.enabled = isFighting;

        //无人机到第二阶段才有，之后就一直送
        if (isFighting)
        {
            foreach (var spawner in droneSpawners)
                spawner.enabled = true;
        }

        //Boss跪下之后有单独的提示，原来的提示要擦掉
        if (blastHint.activeSelf && !isFighting)
            hud.SetHint("", Color.white);

        gunHint.SetActive(canTie);
        towerHint.SetActive(gun.IsTied);
        blastHint.SetActive(isFighting);
    }

    //意识回到带进来的身体里，两侧剩下的东西都被毁掉
    void ClearTraps()
    {
        RobotController.TransferPlayer(entryBody);
        entryBody.Fighter.Repair();

        //突然换了地方，镜头要转过去看着Boss
        cameraController.SetRotation(Quaternion.LookRotation(boss.transform.position - entryBody.transform.position));

        foreach (var trap in traps)
            trap.Clear(clearEffect);
    }
}
