using System.Collections;
using UnityEngine;

public enum HackState { Normal, Scan, Hacking, Hacked, Failed, Transferring }

public class HackingController : MonoBehaviour
{
    [SerializeField] HackMatrixUI matrixUI;
    [SerializeField] HackHud hud;

    [SerializeField] float slowTimeScale = 0.3f;
    [SerializeField] float transferTime = 3f;
    [SerializeField] float failCooldown = 1f;

    public HackState State { get; private set; } = HackState.Normal;

    HackScanner scanner;
    Camera cam;
    CameraController cameraController;
    RobotController target;

    //骇入倒计时和传递倒计时共用
    float timer;

    private void Awake()
    {
        scanner = GetComponent<HackScanner>();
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
        if(State == HackState.Transferring) return;

        if(Input.GetKeyDown(KeyCode.Q))
        {
            if (State == HackState.Normal) EnterScan();
            else ExitHack();

            return;
        }

        if(State == HackState.Scan) UpdateScan();
        else if (State == HackState.Hacking) UpdateHacking();
        else if (State == HackState.Hacked) UpdateHacked();
    }

    //镜头是在Update里移动的，标签放到LateUpdate才不会抖
    private void LateUpdate()
    {
        if (State == HackState.Scan)
            hud.UpdateTags(scanner.Visible, scanner.Candidate, cam);
    }

    void EnterScan()
    {
        //攻击和挨打的时候不能扫描
        if(RobotController.Player.Fighter.InAction) return;

        RobotController.Player.InputEnabled = false;
        SetSlowMotion(true);
        BackToScan();
    }

    void BackToScan()
    {
        State = HackState.Scan;
        target = null;

        cameraController.CursorFree = false;
        matrixUI.Hide();
        scanner.ResetScan();
        hud.ShowScan();
    }

    void UpdateScan()
    {
        scanner.Tick(cam);

        if(scanner.Candidate == null)
        {
            hud.SetHint("瞄准带标记的机器人，Q 退出", Color.white);
            return;
        }

        hud.SetHint("右键开始骇入", Color.cyan);

        if(Input.GetMouseButtonDown(1) && !RobotController.Player.Fighter.InAction)
            StartHack(scanner.Candidate);
    }

    void StartHack(RobotController robot)
    {
        State = HackState.Hacking;
        target = robot;
        timer = target.Class.TimeLimit;

        cameraController.CursorFree = true;
        hud.HideScan();
        hud.SetHint("Q 退出", Color.white);
        matrixUI.Show(target.Class.CreateMartix());
    }

    void UpdateHacking()
    {
        //被打中或者目标没了就中断
        if (target == null || !target.CanBeHacked || RobotController.Player.Fighter.InAction)
        {
            HackFail();
            return;
        }

        timer -= Time.unscaledDeltaTime;
        matrixUI.SetTimer(timer / target.Class.TimeLimit);

        if (timer <= 0) HackFail();
    }

    void HackSuccess()
    {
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
        RobotController.TransferPlayer(target);

        //等一帧再打开输入，不然这一下左键会让新身体直接出刀
        RobotController.Player.InputEnabled = false;
        yield return null;

        ExitHack();
    }

    void ExitHack()
    {
        State = HackState.Normal;
        target = null;

        cameraController.CursorFree = false;
        matrixUI.Hide();
        hud.Hide();
        SetSlowMotion(false);

        RobotController.Player.InputEnabled = true;
    }

    void SetSlowMotion(bool slow)
    {
        Time.timeScale = slow ? slowTimeScale : 1f;
        Time.fixedDeltaTime = 0.02f * Time.timeScale;
    }
}