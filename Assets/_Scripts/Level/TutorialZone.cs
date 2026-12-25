using UnityEngine;

//玩家走进来就显示提示
public class TutorialZone : MonoBehaviour
{
    [SerializeField] HackingController hacking;
    [SerializeField] HackHud hud;
    [SerializeField, TextArea] string hint;
    [SerializeField] bool unlockHacking = false;

    //机体的身高范围
    [SerializeField] float minBodyHeight = 0f;
    [SerializeField] float maxBodyHeight = 10f;

    Collider zone;
    bool showing;

    private void Awake()
    {
        zone = GetComponent<Collider>();
    }

    private void Update()
    {
        if (RobotController.Player == null) return;

        //传递意识不会触发OnTriggerEnter，所以每帧判断
        float height = RobotController.Player.CharacterController.height;
        bool inside = zone.bounds.Contains(RobotController.Player.ChestPosition)
            && height >= minBodyHeight && height <= maxBodyHeight;

        if (inside && unlockHacking)
            hacking.enabled = true;

        //扫描和骇入的提示由HackingController显示
        if (hacking.State != HackState.Normal)
        {
            showing = false;
            return;
        }

        if (inside && !showing)
            hud.SetHint(hint, Color.white);
        else if (!inside && showing)
            hud.SetHint("", Color.white);

        showing = inside;
    }
}
