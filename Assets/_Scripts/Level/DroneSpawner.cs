using UnityEngine;

//补给点，无人机没了之后过一会再送来一台
public class DroneSpawner : MonoBehaviour
{
    [SerializeField] RobotController dronePrefab;
    [SerializeField] RobotController drone; //一开始就摆在场景里的那台，可以不填
    [SerializeField] float respawnTime = 5f;

    float timer;

    private void Awake()
    {
        //场景里没摆无人机的话，第一台马上送来
        timer = respawnTime;
    }

    private void Update()
    {
        //炸掉了，或者玩家用完扔在那里
        bool isUsed = drone == null || drone.IsShutDown;

        if (!isUsed)
        {
            timer = 0f;
            return;
        }

        timer += Time.deltaTime;
        if (timer < respawnTime) return;

        if (drone != null)
            Destroy(drone.gameObject);

        drone = Instantiate(dronePrefab, transform.position, transform.rotation);
    }
}
