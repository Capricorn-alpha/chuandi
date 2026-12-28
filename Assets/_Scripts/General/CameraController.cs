using UnityEngine;
using System.Collections;
using Unity.VisualScripting;

public class CameraController : MonoBehaviour
{
    [SerializeField] Transform followTarget;

    [SerializeField] float rotationSpeed = 0.5f;
    [SerializeField] float distance = 5f;
   
    [SerializeField] float minVerticalAngle = -45;

    [SerializeField] float maxVerticalAngle = 45;

    [SerializeField] Vector2 framingOffset;

    [Header("Hacking")]
    [SerializeField] float scanDistance = 3f;
    [SerializeField] Vector2 scanOffset = new Vector2(0.8f, 0.5f);
    [SerializeField] float switchSpeed = 30f;

    [Header("Aiming")]
    [SerializeField] float aimDistance = 1.5f;
    [SerializeField] Vector2 aimOffset = new Vector2(0.6f, 1.6f);
    [SerializeField] float aimFov = 45f;
    [SerializeField] float aimSpeed = 6f;

    [Header("Boss")]
    [SerializeField] float bossDistance = 6.5f;
    [SerializeField] Vector2 bossOffset = new Vector2(1.6f, 2f);

    [Header("Machine")]
    [SerializeField] float machineDistance = 2.5f;
    [SerializeField] Vector2 machineOffset = new Vector2(0f, 0.8f);

    public bool CursorFree { get; set; }
    public bool ScanZoom { get; private set; }

    //意识在Boss身体里，镜头要拉远才拍得全
    public bool BossView { get; set; }

    //意识在炮台或者火箭里
    public bool MachineView { get; set; }

    public Transform FollowTarget => followTarget;

    float rotationX;
    float rotationY;
    float zoom = 0f;
    Vector3 switchOffset;

    Camera cam;
    float normalFov;
    float aimZoom = 0f;
    float bossZoom = 0f;
    float machineZoom = 0f;

    private void Start()
    {
        cam = GetComponent<Camera>();
        normalFov = cam.fieldOfView;

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }

    private void Update()
    {
        bool isCursorFree = CursorFree || Input.GetKey(KeyCode.LeftAlt);

        Cursor.visible = isCursorFree;
        Cursor.lockState = isCursorFree ? CursorLockMode.None : CursorLockMode.Locked;

        if (!isCursorFree)
        {
            rotationX -= Input.GetAxis("Mouse Y") * rotationSpeed;
            rotationX = Mathf.Clamp(rotationX, minVerticalAngle, maxVerticalAngle);

            rotationY += Input.GetAxis("Mouse X") * rotationSpeed;
        }

        zoom = Mathf.MoveTowards(zoom, ScanZoom ? 1f : 0f, 5f * Time.unscaledDeltaTime);
        switchOffset = Vector3.MoveTowards(switchOffset, Vector3.zero, switchSpeed * Time.unscaledDeltaTime);

        //瞄准的时候镜头拉近
        bool isAiming = RobotController.Player != null && RobotController.Player.Combat.AimMode;
        aimZoom = Mathf.MoveTowards(aimZoom, isAiming ? 1f : 0f, aimSpeed * Time.unscaledDeltaTime);

        float currentDistance = Mathf.Lerp(distance, aimDistance, aimZoom);
        Vector2 currentOffset = Vector2.Lerp(framingOffset, aimOffset, aimZoom);
        cam.fieldOfView = Mathf.Lerp(normalFov, aimFov, aimZoom);

        bossZoom = Mathf.MoveTowards(bossZoom, BossView ? 1f : 0f, aimSpeed * Time.unscaledDeltaTime);
        currentDistance = Mathf.Lerp(currentDistance, bossDistance, bossZoom);
        currentOffset = Vector2.Lerp(currentOffset, bossOffset, bossZoom);

        machineZoom = Mathf.MoveTowards(machineZoom, MachineView ? 1f : 0f, aimSpeed * Time.unscaledDeltaTime);
        currentDistance = Mathf.Lerp(currentDistance, machineDistance, machineZoom);
        currentOffset = Vector2.Lerp(currentOffset, machineOffset, machineZoom);

        var targetRotation = Quaternion.Euler(rotationX, rotationY, 0);

        //偏移要跟着镜头一起转，不然转身之后就不在右肩了
        var focusPosition = followTarget.position + switchOffset + PlanarRotation * currentOffset;

        transform.position = focusPosition - targetRotation * new Vector3(0, 0, currentDistance);
        transform.rotation = targetRotation;
    }

    public void SetFollowTarget(Transform target)
    {
        switchOffset += followTarget.position - target.position;
        followTarget = target;
    }

    //直接切到现在的目标，不用飞过去
    public void SkipSwitch()
    {
        switchOffset = Vector3.zero;
    }

    //把镜头转到指定的方向
    public void SetRotation(Quaternion rotation)
    {
        rotationX = 0f;
        rotationY = rotation.eulerAngles.y;
    }

    public Quaternion PlanarRotation => Quaternion.Euler(0, rotationY, 0);
}
