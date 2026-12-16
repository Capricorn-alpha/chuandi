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

    float rotationX;
    float rotationY;

    private void Start()
    {
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }

    private void Update()
    {
        bool isAltHeld = Input.GetKey(KeyCode.LeftAlt);

        Cursor.visible = isAltHeld;
        Cursor.lockState = isAltHeld ? CursorLockMode.None : CursorLockMode.Locked;

        if (!isAltHeld)
        {
            rotationX += Input.GetAxis("Mouse Y") * rotationSpeed;
            rotationX = Mathf.Clamp(rotationX, minVerticalAngle, maxVerticalAngle);

            rotationY += Input.GetAxis("Mouse X") * rotationSpeed;
        }

        var targetRotation = Quaternion.Euler(rotationX, rotationY, 0);

        var focusPosition = followTarget.position + new Vector3(framingOffset.x, framingOffset.y);

        transform.position = focusPosition - targetRotation * new Vector3(0, 0, distance);
        transform.rotation = targetRotation;
    }

    public Quaternion PlanarRotation => Quaternion.Euler(0, rotationY, 0);
}
