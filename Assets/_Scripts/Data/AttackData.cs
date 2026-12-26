using UnityEngine;

[CreateAssetMenu(menuName = "Combat System/Create a new attack")]
public class AttackData : ScriptableObject
{
    [field: SerializeField] public string AnimName { get; private set; }
    [field: SerializeField] public AttackHitBox HitboxToUse { get; private set; }

    [field: SerializeField] public float Damage { get; private set; } = 10f;

    [field: SerializeField] public float ImpactStartTime { get; private set; }

    [field: SerializeField] public float ImpactEndTime { get; private set; }

    [field: SerializeField] public GameObject BulletPrefab { get; private set; }
}

public enum AttackHitBox { LeftHand, RightHand, LeftFoot, RightFoot, Sword, Bullet}