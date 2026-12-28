using UnityEngine;

//用方块拼成的墙，被炸到就散开
public class BreakableWall : MonoBehaviour
{
    [SerializeField] float force = 10f;
    [SerializeField] float disappearTime = 3f;

    bool isBroken;

    public void Break(Vector3 center)
    {
        if (isBroken) return;

        isBroken = true;

        foreach (Transform piece in transform)
        {
            //碎块不再挡镜头和扫描
            piece.gameObject.layer = LayerMask.NameToLayer("Default");

            //方块贴得太紧会互相卡住，炸不开
            piece.localScale *= 0.8f;

            var body = piece.gameObject.AddComponent<Rigidbody>();
            body.AddExplosionForce(force, center, 10f, 0.5f, ForceMode.VelocityChange);
        }

        Destroy(gameObject, disappearTime);
    }
}
