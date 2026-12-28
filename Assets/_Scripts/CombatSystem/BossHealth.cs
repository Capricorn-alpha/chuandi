using System;
using UnityEngine;

public class BossHealth : MonoBehaviour
{
    [SerializeField] float maxHealth = 800f;
    [SerializeField] BossIntro intro;

    //刀和子弹打在Boss身上只有很少的伤害
    [SerializeField] float weaponRate = 0.2f;

    public event Action<float> OnDamaged;
    public event Action OnDeath;

    public float MaxHealth => maxHealth;
    public float Health { get; private set; }
    public bool IsDead => Health <= 0;

    //血量最低只能打到这里，由BossController按阶段来改
    public float MinHealth { get; set; }

    private void Awake()
    {
        Health = maxHealth;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.tag != "Hitbox") return;

        var bullet = other.GetComponent<Bullet>();
        float damage = bullet != null ? bullet.Damage : other.GetComponentInParent<MeleeFighter>().AttackDamage;
        TakeDamage(damage * weaponRate);
    }

    //剑、子弹、爆炸和Boss打自己都从这里扣血
    public void TakeDamage(float damage)
    {
        //从走廊的窗户能打到Boss，所以过场播完才开始扣血
        if (IsDead || !intro.IsFinished) return;

        Health = Mathf.Max(Health - damage, Mathf.Min(Health, MinHealth));

        if (IsDead)
            OnDeath?.Invoke();
        else
            OnDamaged?.Invoke(damage);
    }
}
