using UnityEngine;

//动画在模型上，位移和转身要交给外面的Boss，碰撞体才会跟着走
public class BossRootMotion : MonoBehaviour
{
    Animator animator;
    BossController boss;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        boss = GetComponentInParent<BossController>();
    }

    private void OnAnimatorMove()
    {
        boss.ApplyRootMotion(animator.deltaPosition, animator.deltaRotation);
    }
}
