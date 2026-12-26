using UnityEngine;
using System.Collections.Generic;

//守门的敌人都解决了才开门
public class EnemyDoor : MonoBehaviour
{
    [SerializeField] Transform door;
    [SerializeField] List<RobotController> enemies;
    [SerializeField] float openHeight = 3.2f;
    [SerializeField] float openSpeed = 3f;

    Vector3 openPosition;

    private void Awake()
    {
        openPosition = door.position + Vector3.up * openHeight;
    }

    private void Update()
    {
        if (AllCleared())
            door.position = Vector3.MoveTowards(door.position, openPosition, openSpeed * Time.deltaTime);
    }

    bool AllCleared()
    {
        foreach (var enemy in enemies)
        {
            //被玩家骇入过的也算解决了
            if (!enemy.Fighter.IsDead && !enemy.IsPlayer && !enemy.IsShutDown)
                return false;
        }

        return true;
    }
}
