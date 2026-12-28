using System;
using UnityEngine;
using UnityEngine.Playables;

//玩家走进第五关就播放Boss的登场过场
public class BossIntro : MonoBehaviour
{
    [SerializeField] PlayableDirector director;
    [SerializeField] Animator bossAnimator;
    [SerializeField] AutoDoor entryDoor;

    [Header("Player")]
    [SerializeField] Transform playerMark;
    [SerializeField] HackingController hacking;
    [SerializeField] CameraController cameraController;

    [Header("UI")]
    [SerializeField] Canvas hud;

    //最后一个镜头结束的时间，Timeline后面还留了一段待机
    [SerializeField] float endTime = 10.7f;

    //过场看过一次就不再从头播，重打的时候只播最后一个镜头
    [SerializeField] float retryTime = 9.2f;
    static bool hasWatched;

    //过场结束，Boss战从这里开始
    public event Action OnFinished;

    public bool IsPlaying { get; private set; }
    public bool IsFinished { get; private set; }

    Collider zone;
    RobotController player;
    bool hackingUnlocked;

    private void Awake()
    {
        zone = GetComponent<Collider>();
    }

    private void Update()
    {
        if (IsFinished) return;

        if (!IsPlaying)
        {
            if (CanPlay()) Play();
            return;
        }

        if (director.time >= endTime)
            Finish();
    }

    bool CanPlay()
    {
        player = RobotController.Player;
        if (player == null || !zone.bounds.Contains(player.ChestPosition)) return false;

        //等出招和骇入结束再播
        return !player.Fighter.InAction && hacking.State == HackState.Normal;
    }

    void Play()
    {
        IsPlaying = true;

        //玩家在哪个机器人身上，过场里就是哪个机器人
        player.InputEnabled = false;
        player.Combat.TargetEnemy = null;
        player.MoveTo(playerMark.position, playerMark.rotation);

        hackingUnlocked = hacking.enabled;
        hacking.enabled = false;

        hud.enabled = false;
        entryDoor.Close();

        director.time = hasWatched ? retryTime : 0;
        director.Play();
    }

    void Finish()
    {
        IsPlaying = false;
        IsFinished = true;
        hasWatched = true;

        bossAnimator.Play("Locomotion");
        director.Stop();

        cameraController.SetRotation(playerMark.rotation);
        hud.enabled = true;

        hacking.enabled = hackingUnlocked;
        player.InputEnabled = true;

        OnFinished?.Invoke();
    }
}
