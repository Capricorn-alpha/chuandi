using System.Collections;
using UnityEngine;

public enum HackState { Normal, Scan, Hacking, Hacked, Failed, Transferring, BossHacking, BossHit, Flying, InMachine }

public class HackingController : MonoBehaviour
{
    [SerializeField] HackMatrixUI matrixUI;
    [SerializeField] HackHud hud;

    [SerializeField] float slowTimeScale = 0.3f;
    [SerializeField] float transferTime = 3f;
    [SerializeField] float failCooldown = 1f;

    public HackState State { get; private set; } = HackState.Normal;

    HackScanner scanner;
    BossHack bossHack;
    Camera cam;
    CameraController cameraController;
    Hackable target;
    HackMatrix matrix;

    //开始骇入时控制的身体
    RobotController hacker;

    //意识在哪台炮台、十字弓或者火箭里，身体还留在原地
    Machine machine => Machine.Current;

    //骇入倒计时和传递倒计时共用
    float timer;

    //只有第五关才有Boss
    bool InBoss => bossHack != null && bossHack.IsInside;

    //攻击和挨打的时候不能骇入，意识在炮台里就不受身体影响
    bool IsBodyBusy => machine == null && RobotController.Player.Fighter.InAction;

    private void Awake()
    {
        scanner = GetComponent<HackScanner>();
        bossHack = GetComponent<BossHack>();
        cam = Camera.main;
        cameraController = cam.GetComponent<CameraController>();
    }

    private void OnEnable()
    {
        matrixUI.OnCompleted += HackSuccess;
        matrixUI.OnFailed += HackFail;
    }

    private void OnDisable()
    {
        matrixUI.OnCompleted -= HackSuccess;
        matrixUI.OnFailed -= HackFail;

        //timeScale切换场景也不会还原，所以需要手动恢复
        SetSlowMotion(false);
    }

    private void Update()
    {
        if(State == HackState.Transferring || State == HackState.BossHit) return;

        //意识所在的机器被Boss打坏，只能回到自己的身体
        if (machine != null && machine.IsBroken)
        {
            ExitMachine();
            ExitHack();
            return;
        }

        //身体被打坏之后意识会自己回去，骇入也要停下
        if (State != HackState.Normal && RobotController.Player != hacker)
        {
            ExitMachine();
            ExitHack();
            return;
        }

        if (bossHack != null && bossHack.IsActive)
        {
            if (bossHack.Boss.IsDead)
            {
                ExitHack();
                return;
            }

            //骇入Boss的时间用完，意识会被弹回来
            if (State != HackState.Hacked && !bossHack.Tick())
            {
                StartCoroutine(ThrowOut());
                return;
            }
        }

        if(Input.GetKeyDown(KeyCode.Q))
        {
            if (State == HackState.Normal || State == HackState.InMachine) EnterScan();
            else if (InBoss) SwitchInBoss();
            else if (State != HackState.Flying) ExitHack();

            return;
        }

        if(State == HackState.Scan) UpdateScan();
        else if (State == HackState.Hacking) UpdateHacking();
        else if (State == HackState.Hacked) UpdateHacked();
        else if (State == HackState.Flying) UpdateFlying();
        else if (State == HackState.InMachine) UpdateInMachine();
    }

    //镜头是在Update里移动的，标签放到LateUpdate才不会抖
    private void LateUpdate()
    {
        if (State == HackState.Scan)
            hud.UpdateTags(scanner.Visible, scanner.Candidate, cam);
    }

    void EnterScan()
    {
        //挂在绳子上的时候也不能扫描
        if(IsBodyBusy || RobotController.Player.IsHanging) return;

        hacker = RobotController.Player;
        hacker.InputEnabled = false;
        SetSlowMotion(true);
        BackToScan();
    }

    void BackToScan()
    {
        State = HackState.Scan;
        SetTarget(null);

        Hackable origin = RobotController.Player;
        if (InBoss) origin = bossHack.Boss;
        else if (machine != null) origin = machine;

        cameraController.CursorFree = false;
        matrixUI.Hide();
        scanner.ResetScan(origin);
        hud.ShowScan();
    }

    void UpdateScan()
    {
        scanner.Tick(cam);

        if(scanner.Candidate == null)
        {
            if (InBoss) hud.SetHint($"还剩 {Mathf.CeilToInt(bossHack.TimeLeft)} 秒，瞄准机器人离开 Boss", Color.white);
            else hud.SetHint("瞄准带标记的机器人，Q 退出", Color.white);
            return;
        }

        hud.SetHint("右键开始骇入", Color.cyan);

        if(Input.GetMouseButtonDown(1) && !IsBodyBusy)
        {
            if (scanner.Candidate is BossController) StartBossHack();
            else StartHack(scanner.Candidate);
        }
    }

    //炮台和火箭要知道自己正在被骇入
    void SetTarget(Hackable newTarget)
    {
        if (target is Machine oldMachine) oldMachine.IsBeingHacked = false;

        target = newTarget;

        if (target is Machine newMachine) newMachine.IsBeingHacked = true;
    }

    void StartHack(Hackable newTarget)
    {
        State = HackState.Hacking;
        SetTarget(newTarget);
        timer = target.Class.TimeLimit;

        cameraController.CursorFree = true;
        hud.HideScan();
        hud.SetHint(InBoss ? "Q 换一个目标" : "Q 退出", Color.white);

        matrix = target.Class.CreateMartix();
        matrixUI.Show(matrix);
    }

    void UpdateHacking()
    {
        //被打中或者目标没了就中断
        if (target == null || !target.CanBeHacked || IsBodyBusy)
        {
            HackFail();
            return;
        }

        //从Boss身上离开的时候，用的是Boss剩下的时间
        if (InBoss) return;

        timer -= Time.unscaledDeltaTime;
        matrixUI.SetTimer(timer / target.Class.TimeLimit);

        if (timer <= 0) HackFail();
    }

    void HackSuccess()
    {
        if (State == HackState.BossHacking)
        {
            StartCoroutine(HitBoss());
            return;
        }

        if(State != HackState.Hacking) return;

        State = HackState.Hacked;
        timer = transferTime;
        hud.SetHint("骇入成功，左键传递意识", Color.green);
    }

    void HackFail()
    {
        if(State != HackState.Hacking) return;

        if(target != null)
            target.StartHackCooldown(failCooldown);

        StartCoroutine(ShowFail());
    }

    //失败之后停一下再回到扫描，不然看不到红色的路径
    IEnumerator ShowFail()
    {
        State = HackState.Failed;
        hud.SetHint("骇入失败", Color.red);

        yield return new WaitForSecondsRealtime(0.5f);

        //停顿的时候可能已经按Q退出了
        if (State == HackState.Failed)
        {
            BackToScan();
        }
    }

    void UpdateHacked()
    {
        timer -= Time.unscaledDeltaTime;
        matrixUI.SetTimer(timer / transferTime);

        if(target == null || !target.CanBeHacked || timer <= 0)
        {
            BackToScan();
            return;
        }

        if(Input.GetMouseButtonDown(0))
            StartCoroutine(Transfer());
    }

    IEnumerator Transfer()
    {
        State = HackState.Transferring;

        if (target is Machine newMachine)
        {
            EnterMachine(newMachine);
            yield break;
        }

        RobotController.TransferPlayer((RobotController)target);
        ExitMachine();

        //路径经过了模块格，离开这具身体之后就会自爆
        if (matrix.HasPassedModule && target.TryGetComponent(out SelfDestruct selfDestruct))
            selfDestruct.Arm();

        //等一帧再打开输入，不然这一下左键会让新身体直接出刀
        RobotController.Player.InputEnabled = false;
        yield return null;

        ExitHack();
    }

    void EnterMachine(Machine newMachine)
    {
        if (machine != null) machine.Exit();

        newMachine.Enter();

        cameraController.MachineView = true;
        cameraController.SetFollowTarget(newMachine.ViewTarget);

        //骇入的时候镜头朝着墙，进来之后要转到十字弓和机枪塔的正面
        if (newMachine is Crossbow || newMachine is GunTower)
            cameraController.SetRotation(newMachine.transform.rotation);

        ExitHack();

        //火箭马上就要操纵
        if (newMachine is Rocket) StartFlying();
    }

    void StartFlying()
    {
        State = HackState.Flying;
        hud.SetHint("移动鼠标操纵火箭", Color.cyan);
    }

    void UpdateFlying()
    {
        if (machine is Rocket rocket && rocket.HasExploded)
            StartCoroutine(ReturnToBody());
    }

    //看一眼爆炸，再回到身体里
    IEnumerator ReturnToBody()
    {
        State = HackState.Transferring;
        hud.Hide();

        yield return new WaitForSeconds(0.6f);

        ExitMachine();
        ExitHack();
    }

    //十字弓和机枪塔可以瞄准发射，炮台只能用来找下一个目标
    void UpdateInMachine()
    {
        if (machine is Crossbow crossbow) UpdateCrossbow(crossbow);
        else if (machine is GunTower tower) UpdateTower(tower);
        else hud.SetHint("按 Q 扫描机器人", Color.white);
    }

    void UpdateCrossbow(Crossbow crossbow)
    {
        if (crossbow.HasHitTarget)
        {
            hud.SetHint("绳子挂好了，按 Q 扫描，骇入自己的身体", Color.white);
            return;
        }

        if (crossbow.HasMissed) hud.SetHint("没射中靶子，正在重新装箭", Color.red);
        else hud.SetHint("瞄准红色的靶子，左键发射，Q 扫描", Color.white);

        if (Input.GetMouseButtonDown(0))
            crossbow.Fire();
    }

    void UpdateTower(GunTower tower)
    {
        hud.SetHint("瞄准机枪上的红色靶子，按住左键开火，Q 扫描", Color.white);

        if (Input.GetMouseButton(0))
            tower.Fire();
    }

    void ExitMachine()
    {
        if (machine == null) return;

        machine.Exit();

        cameraController.MachineView = false;
        cameraController.SetFollowTarget(RobotController.Player.transform);
    }

    void StartBossHack()
    {
        bossHack.Begin();
        ShowBossPuzzle();
    }

    void ShowBossPuzzle()
    {
        State = HackState.BossHacking;

        cameraController.CursorFree = true;
        hud.HideScan();
        hud.SetHint(InBoss ? "Q 去找下一具身体" : "Q 退出", Color.white);

        bossHack.ShowPuzzle();
    }

    //每解开一道谜题，Boss就用正常速度打自己一次
    IEnumerator HitBoss()
    {
        State = HackState.BossHit;
        hud.SetHint("", Color.white);
        SetSlowMotion(false);

        yield return bossHack.HitSelf();

        //Boss把自己打倒了，镜头留在这里看它倒下，后面由EndingScreen接着播
        if (bossHack.Boss.IsDead)
        {
            matrixUI.Hide();
            yield break;
        }

        SetSlowMotion(true);

        if (bossHack.HasPuzzle) ShowBossPuzzle();
        else BackToScan();
    }

    //在Boss身体里，Q在解谜和找下一具身体之间切换
    void SwitchInBoss()
    {
        if (State != HackState.Scan) BackToScan();
        else if (bossHack.HasPuzzle) ShowBossPuzzle();
    }

    //时间用完，意识被弹回原来的身体
    IEnumerator ThrowOut()
    {
        string hint = InBoss ? "时间到，意识被弹了回来" : "骇入失败";

        ExitHack();
        hud.SetHint(hint, Color.red);

        yield return new WaitForSecondsRealtime(2f);

        if (State == HackState.Normal)
            hud.SetHint("", Color.white);
    }

    void ExitHack()
    {
        State = HackState.Normal;
        SetTarget(null);

        if (bossHack != null) bossHack.Exit();

        cameraController.CursorFree = false;
        matrixUI.Hide();
        hud.Hide();
        SetSlowMotion(false);

        //意识还在炮台里，身体不能动
        if (machine != null)
        {
            State = HackState.InMachine;
            hud.ShowScan();
            return;
        }

        RobotController.Player.InputEnabled = true;
    }

    void SetSlowMotion(bool slow)
    {
        Time.timeScale = slow ? slowTimeScale : 1f;
        Time.fixedDeltaTime = 0.02f * Time.timeScale;
    }
}