using UnityEngine;

//能被骇入的对象，机器人、炮台、火箭和Boss都继承它
public abstract class Hackable : MonoBehaviour
{
    //谜题和时间限制，Boss的谜题在BossHack里
    public virtual RobotData Class => null;

    public abstract bool CanBeHacked { get; }
    public abstract bool HackOnCooldown { get; }

    //准星可以多偏多少度，挂得高的目标要放宽
    public virtual float ExtraSelectAngle => 0f;

    public abstract Vector3 TagPosition { get; }
    public abstract Vector3 ChestPosition { get; }

    public virtual void StartHackCooldown(float seconds) { }
}
