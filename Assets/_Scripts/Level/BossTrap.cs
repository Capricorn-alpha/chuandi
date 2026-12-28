using UnityEngine;

//Boss房间一侧的机关：十字弓的绳子拴住Boss的手之后，踩住踏板，机枪塔就会升起来
public class BossTrap : MonoBehaviour
{
    [SerializeField] Crossbow crossbow;
    [SerializeField] Rope rope;
    [SerializeField] PressurePlate plate;
    [SerializeField] GunTower tower;

    //摆在这一侧给玩家骇入的机器人
    [SerializeField] RobotController robot;

    public Crossbow Crossbow => crossbow;
    public GunTower Tower => tower;

    //十字弓和机枪塔都被打坏，这一侧就不能再用了
    public bool IsBroken => crossbow.IsBroken && tower.IsBroken;
    public bool HasRope => crossbow.HasHitTarget && !IsBroken;

    private void Update()
    {
        //拴住Boss之后踏板才通电
        plate.enabled = HasRope && !tower.IsBroken;
        tower.IsRaised = plate.IsPressed;
    }

    public void PullRope(Vector3 point)
    {
        rope.Tie(point);
    }

    public void BreakRope()
    {
        rope.gameObject.SetActive(false);
    }

    //进入第二阶段的时候，踏板和旁边的机器人也被毁掉
    public void Clear(GameObject effect)
    {
        Instantiate(effect, plate.transform.position, Quaternion.identity);
        plate.gameObject.SetActive(false);

        //玩家是用这具身体走进来的话，要留给他
        if (robot.IsPlayer) return;

        Instantiate(effect, robot.ChestPosition, Quaternion.identity);
        robot.gameObject.SetActive(false);
    }
}
