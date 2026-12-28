using UnityEngine;

//炮台打出来的火箭，骇入之后可以操纵很短的一段时间
public class Rocket : Machine
{
    [SerializeField] GameObject model;
    [SerializeField] GameObject explosionPrefab;
    [SerializeField] LayerMask hitMask;

    [SerializeField] float speed = 5f;
    [SerializeField] float lifeTime = 5f;
    [SerializeField] float radius = 0.2f;

    [Header("Control")]
    [SerializeField] float controlSpeed = 10f;
    [SerializeField] float controlTime = 1.5f;
    [SerializeField] float turnSpeed = 180f;

    public bool HasExploded { get; private set; }

    public override bool CanBeHacked => base.CanBeHacked && !HasExploded;

    public override Vector3 TagPosition => transform.position + Vector3.up * 0.6f;
    public override Vector3 ChestPosition => transform.position;

    Transform cam;
    float timer;

    private void Awake()
    {
        cam = Camera.main.transform;
        timer = lifeTime;
    }

    public override void Enter()
    {
        base.Enter();

        timer = controlTime;

        //马上掉头，飞向镜头看着的地方
        transform.rotation = GetAimRotation();
    }

    private void Update()
    {
        //解谜的时候火箭停在半空，不然来不及
        if (HasExploded || IsBeingHacked) return;

        if (IsControlled)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, GetAimRotation(), turnSpeed * Time.deltaTime);

        float moveDistance = (IsControlled ? controlSpeed : speed) * Time.deltaTime;

        if (Physics.SphereCast(transform.position, radius, transform.forward, out RaycastHit hit, moveDistance, hitMask))
        {
            transform.position += transform.forward * hit.distance;
            Explode();
            return;
        }

        transform.position += transform.forward * moveDistance;

        timer -= Time.deltaTime;
        if (timer <= 0)
            Explode();
    }

    Quaternion GetAimRotation()
    {
        Vector3 aimPoint = cam.position + cam.forward * 20f;
        return Quaternion.LookRotation(aimPoint - transform.position);
    }

    void Explode()
    {
        HasExploded = true;
        model.SetActive(false);

        Instantiate(explosionPrefab, transform.position, Quaternion.identity);

        //镜头可能还跟着火箭，晚一点再删
        Destroy(gameObject, 2f);
    }
}
