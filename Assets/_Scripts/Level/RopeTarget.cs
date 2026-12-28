using System.Collections.Generic;
using UnityEngine;

//红色的靶子，被弩箭射中之后挂上绳子
public class RopeTarget : MonoBehaviour
{
    //Boss枪上的绳子要跟着枪动，由BossGun来拉，这里空着
    [SerializeField] Rope rope;

    //射中才能打开的门，没有就空着
    [SerializeField] AutoDoor door;

    //靶子装在炮台上的话，射中之后炮台会被拴住
    [SerializeField] GatlingTurret turret;

    //绳子挂好之后不用再显示的提示
    [SerializeField] List<GameObject> oldHints;

    private void Start()
    {
        if (door != null)
            door.enabled = false;
    }

    public void Hit(Vector3 point)
    {
        if (rope != null)
            rope.Tie(point);

        if (turret != null)
            turret.Stop();

        foreach (var hint in oldHints)
            hint.SetActive(false);

        if (door == null) return;

        door.enabled = true;
        door.Open();
    }
}
