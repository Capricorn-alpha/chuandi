using UnityEngine;

public class Bullet : MonoBehaviour
{
    [SerializeField] float speed = 20f;
    [SerializeField] float lifeTime = 3f;
    [SerializeField] LayerMask obstacleMask;

    //由开枪的机器人设置
    public float Damage { get; set; }

    private void Start()
    {
        Destroy(gameObject, lifeTime);

        //贴着墙开枪的时候枪口会伸进墙里
        if (Physics.CheckSphere(transform.position, 0.05f, obstacleMask))
            Destroy(gameObject);
    }

    private void Update()
    {
        float moveDistance = speed * Time.deltaTime;

        if (Physics.Raycast(transform.position, transform.forward, moveDistance, obstacleMask))
        {
            Destroy(gameObject);
            return;
        }

        transform.position += transform.forward * moveDistance;
    }

    private void OnTriggerEnter(Collider other)
    {
        Destroy(gameObject);
    }
}
