using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//一道谜题，还有解开之后Boss打自己的招式
[System.Serializable]
public class BossHackStep
{
    public HackPuzzleData[] puzzles;
    public AttackData attack;
    public float[] hitTimes;
}

//骇入Boss：几道谜题共用一个倒计时，每解开一道Boss就打自己一次
public class BossHack : MonoBehaviour
{
    [SerializeField] BossController boss;
    [SerializeField] HackMatrixUI matrixUI;
    [SerializeField] GameObject kneelHint;

    [SerializeField] BossHackStep[] steps;
    [SerializeField] float timeLimit = 30f;

    public BossController Boss => boss;

    //从第一道谜题开始，到意识离开Boss为止
    public bool IsActive { get; private set; }

    //意识在Boss身体里
    public bool IsInside { get; private set; }

    public bool HasPuzzle => stepIndex < steps.Length;

    public float TimeLeft { get; private set; }

    HackingController hacking;
    CameraController cameraController;
    int stepIndex;

    //现在的谜题，还有以前解开过的，下一轮不会再出一样的
    HackPuzzleData puzzle;
    List<HackPuzzleData> solvedPuzzles = new List<HackPuzzleData>();

    //骇入Boss之前的身体
    RobotController body;

    private void Awake()
    {
        hacking = GetComponent<HackingController>();
        cameraController = Camera.main.GetComponent<CameraController>();
    }

    private void Update()
    {
        kneelHint.SetActive(boss.CanBeHacked && hacking.State == HackState.Normal);
    }

    public void Begin()
    {
        IsActive = true;
        body = RobotController.Player;
        stepIndex = 0;
        TimeLeft = timeLimit;
        boss.IsBeingHacked = true;
    }

    public void ShowPuzzle()
    {
        puzzle = PickPuzzle(steps[stepIndex].puzzles);
        matrixUI.Show(new HackMatrix(puzzle));
        matrixUI.SetTimer(TimeLeft / timeLimit);
    }

    HackPuzzleData PickPuzzle(HackPuzzleData[] puzzles)
    {
        var newPuzzles = System.Array.FindAll(puzzles, p => !solvedPuzzles.Contains(p));

        //全都解过一遍了，只能重复
        if (newPuzzles.Length == 0) newPuzzles = puzzles;

        return newPuzzles[Random.Range(0, newPuzzles.Length)];
    }

    //返回false就是时间用完了
    public bool Tick()
    {
        TimeLeft -= Time.unscaledDeltaTime;
        matrixUI.SetTimer(TimeLeft / timeLimit);
        return TimeLeft > 0;
    }

    public IEnumerator HitSelf()
    {
        var step = steps[stepIndex];
        stepIndex++;
        solvedPuzzles.Add(puzzle);

        //解开第一道，意识就进到Boss身体里
        if (!IsInside)
        {
            IsInside = true;
            cameraController.BossView = true;
            cameraController.SetFollowTarget(boss.transform);
            yield return boss.Possess();
        }

        yield return boss.HitSelf(step.attack, step.hitTimes, !HasPuzzle);
    }

    public void Exit()
    {
        if (!IsActive) return;

        //从Boss里出来的时候，原来的身体也修好了
        if (IsInside && body != null && !body.Fighter.IsDead)
            body.Fighter.Repair();

        IsActive = false;
        IsInside = false;

        cameraController.BossView = false;
        cameraController.SetFollowTarget(RobotController.Player.transform);

        boss.Release(TimeLeft <= 0);
    }
}
