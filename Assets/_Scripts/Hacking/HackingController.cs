using UnityEngine;
using System.Collections.Generic;
using System.Xml.Serialization;

public enum HackState
{
    Normal,
    Scan,
    Hacking,
    Hacked,
    Transferring
}
public class HackingController : MonoBehaviour
{
    [SerializeField] HackMatrixUI matrixUI;

    public HackState State { get; private set; } = HackState.Normal;

    HackScanner scanner;
    Camera cam;
    CameraController cameraController;

    RobotController target;

    private void Awake()
    {
        scanner = GetComponent<HackScanner>();
        cam = Camera.main;
        cameraController = cam.GetComponent<CameraController>();
    }

    private void Update()
    {
        if(Input.GetKeyDown(KeyCode.Q))
        {
            if (State == HackState.Normal)
                EnterScan();
            else
                ExitHack();
            return;
        }

        if (State == HackState.Scan)
            UpdateScan();
    }

    void EnterScan()
    {
        State = HackState.Scan;

        RobotController.Player.InputEnabled = false;
        scanner.ResetScan();
    }

    void UpdateScan()
    {
        scanner.Tick(cam);

        if (scanner.Candidate != null && Input.GetMouseButtonDown(1))
            StartHack(scanner.Candidate);
    }

    void StartHack(RobotController robot)
    {
        State = HackState.Hacking;
        target = robot;

        cameraController.CursorFree = true;
        matrixUI.Show(target.Class.CreateMartix());
    }

    void ExitHack()
    {
        State = HackState.Normal;
        target = null;

        cameraController.CursorFree = false;
        matrixUI.Hide();
        RobotController.Player.InputEnabled = true;
    }
}
