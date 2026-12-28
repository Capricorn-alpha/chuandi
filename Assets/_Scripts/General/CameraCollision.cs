using UnityEngine;

//镜头和玩家之间有墙就拉近镜头
[DefaultExecutionOrder(-10)]
public class CameraCollision : MonoBehaviour
{
    [SerializeField] LayerMask obstacleMask;
    [SerializeField] float headHeight = 1.5f;
    [SerializeField] float radius = 0.15f;

    CameraController cameraController;

    private void Awake()
    {
        cameraController = GetComponent<CameraController>();
    }

    //等CameraController移动完再修正
    private void LateUpdate()
    {
        if (RobotController.Player == null) return;

        //小机器人按自己的高度算
        float height = Mathf.Min(headHeight, RobotController.Player.CharacterController.height * 0.8f);
        Vector3 head = cameraController.FollowTarget.position + Vector3.up * height;

        //头顶有天花板就压低镜头
        if (Physics.SphereCast(head, radius, Vector3.up, out RaycastHit roof, 3f, obstacleMask))
        {
            float maxY = head.y + roof.distance;
            transform.position = new Vector3(transform.position.x, Mathf.Min(transform.position.y, maxY), transform.position.z);
        }

        Vector3 toCamera = transform.position - head;

        if (Physics.SphereCast(head, radius, toCamera.normalized, out RaycastHit hit, toCamera.magnitude, obstacleMask))
            transform.position = head + toCamera.normalized * hit.distance;
    }
}
