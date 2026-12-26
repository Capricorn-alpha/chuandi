using UnityEngine;

public class DeadState : State<RobotController>
{
    public override void Enter(RobotController owner)
    {
        //运输机器人没有视野
        if (owner.VisionSensor != null)
            owner.VisionSensor.gameObject.SetActive(false);

        EnemyManager.i.RemoveEnemyInRange(owner);

        owner.NavAgent.enabled = false;
        owner.CharacterController.enabled = false;
    }
}
