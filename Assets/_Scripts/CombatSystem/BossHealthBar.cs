using UnityEngine;
using UnityEngine.UI;

//屏幕上方的Boss血条，过场播完才出现
public class BossHealthBar : MonoBehaviour
{
    [SerializeField] BossIntro intro;
    [SerializeField] BossHealth boss;
    [SerializeField] Slider slider;

    //血条下面的瘫痪条，枪废掉之后才出现
    [SerializeField] BossController controller;
    [SerializeField] Slider stunSlider;

    //每秒走多少，刚出现的时候也会从零填满
    [SerializeField] float fillSpeed = 1f;

    private void Start()
    {
        slider.value = 0f;
        stunSlider.value = 0f;
    }

    private void Update()
    {
        //打死之后等血条走完再消失
        slider.gameObject.SetActive(intro.IsFinished && (!boss.IsDead || slider.value > 0));

        stunSlider.gameObject.SetActive(controller.State == BossState.Fighting || controller.State == BossState.Kneeling);

        if (!intro.IsFinished) return;

        //骇入的时候有慢动作，所以不能用deltaTime
        slider.value = Mathf.MoveTowards(slider.value, boss.Health / boss.MaxHealth, fillSpeed * Time.unscaledDeltaTime);
        stunSlider.value = Mathf.MoveTowards(stunSlider.value, controller.StunPercent, fillSpeed * Time.unscaledDeltaTime);
    }
}
