using UnityEngine;
using System.Collections.Generic;

//所有压板同时被压住，门才会打开
public class PlateLock : MonoBehaviour
{
    [SerializeField] AutoDoor door;
    [SerializeField] List<PressurePlate> plates;

    [SerializeField] GameObject lockedHint;
    [SerializeField] GameObject openedHint;

    private void Start()
    {
        door.enabled = false;
        openedHint.SetActive(false);
    }

    private void Update()
    {
        if (AllPressed())
            Unlock();
    }

    bool AllPressed()
    {
        foreach (var plate in plates)
        {
            if (!plate.IsPressed)
                return false;
        }

        return true;
    }

    void Unlock()
    {
        //开了就不再锁上，压板停下来，灯也一直亮着
        foreach (var plate in plates)
            plate.enabled = false;

        door.enabled = true;
        door.Open();

        lockedHint.SetActive(false);
        openedHint.SetActive(true);

        enabled = false;
    }
}
