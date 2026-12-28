using UnityEngine;

//十字弓射出来的弩箭，碰到东西就插在上面
public class Bolt : MonoBehaviour
{
    [SerializeField] float speed = 30f;
    [SerializeField] float lifeTime = 3f;
    [SerializeField] LayerMask hitMask;

    public bool HasLanded { get; private set; }
    public bool HasHitTarget { get; private set; }

    private void Update()
    {
        if (HasLanded) return;

        float moveDistance = speed * Time.deltaTime;

        if (Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, moveDistance, hitMask, QueryTriggerInteraction.Ignore))
        {
            transform.position = hit.point;
            Land(hit.collider);
            return;
        }

        transform.position += transform.forward * moveDistance;

        lifeTime -= Time.deltaTime;
        if (lifeTime <= 0)
            Land(null);
    }

    void Land(Collider other)
    {
        HasLanded = true;

        //射中靶子的箭要留着，绳子就系在上面
        if (other != null && other.TryGetComponent(out RopeTarget target))
        {
            HasHitTarget = true;

            //Boss枪上的靶子会动，箭要跟着一起动
            transform.SetParent(target.transform.parent);
            target.Hit(transform.position);
            return;
        }

        Destroy(gameObject, 2f);
    }
}
