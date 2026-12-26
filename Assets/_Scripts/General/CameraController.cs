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

    public bool CursorFree { get; set; }
    public bool ScanZoom { get; private set; }

    float rotationX;
    float rotationY;
    float zoom = 0f;
    Vector3 switchOffset;

    Camera cam;
    float normalFov;
    float aimZoom = 0f;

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

    public Quaternion PlanarRotation => Quaternion.Euler(0, rotationY, 0);
}
