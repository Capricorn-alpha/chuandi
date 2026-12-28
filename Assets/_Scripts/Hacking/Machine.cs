using System.Collections.Generic;
using UnityEngine;

//炮台和火箭，意识进去的时候身体留在原地
public abstract class Machine : Hackable
{
    public static List<Machine> All { get; private set; } = new List<Machine>();

    [SerializeField] RobotData data;

    public override RobotData Class => data;

    //意识现在在哪台机器里
    public static Machine Current { get; private set; }

    public bool IsControlled => Current == this;

    //玩家正在解它的谜题
    public bool IsBeingHacked { get; set; }

    //被Boss打坏了，以后都不能再用
    public bool IsBroken { get; private set; }

    //意识进来之后镜头跟着谁
    public virtual Transform ViewTarget => transform;

    public override bool CanBeHacked => !IsControlled && !IsBroken;
    public override bool HackOnCooldown => Time.unscaledTime < cooldownEnd;

    float cooldownEnd;

    private void OnEnable()
    {
        All.Add(this);
    }

    private void OnDisable()
    {
        All.Remove(this);
    }

    public virtual void Enter()
    {
        Current = this;
    }

    public virtual void Exit()
    {
        Current = null;
    }

    public void Break(GameObject effect)
    {
        IsBroken = true;

        Instantiate(effect, ChestPosition, Quaternion.identity);
        gameObject.SetActive(false);
    }

    public override void StartHackCooldown(float seconds)
    {
        cooldownEnd = Time.unscaledTime + seconds;
    }
}
