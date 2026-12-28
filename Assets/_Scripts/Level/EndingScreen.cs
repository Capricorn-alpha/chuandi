using System.Collections;
using UnityEngine;

//Boss倒下之后画面慢慢变黑，再显示通关的文字
public class EndingScreen : MonoBehaviour
{
    [SerializeField] BossHealth boss;
    [SerializeField] HackingController hacking;

    [SerializeField] CanvasGroup black;
    [SerializeField] CanvasGroup text;

    //先看Boss倒下，再开始变黑
    [SerializeField] float startDelay = 2f;
    [SerializeField] float blackTime = 3f;
    [SerializeField] float textTime = 1.5f;

    private void Start()
    {
        black.alpha = 0f;
        text.alpha = 0f;

        boss.OnDeath += () => StartCoroutine(PlayEnding());
    }

    IEnumerator PlayEnding()
    {
        yield return new WaitForSeconds(startDelay);

        //变黑之后就不能再走动和骇入了
        hacking.enabled = false;
        RobotController.Player.InputEnabled = false;

        yield return FadeIn(black, blackTime);
        yield return FadeIn(text, textTime);
    }

    IEnumerator FadeIn(CanvasGroup group, float time)
    {
        while (group.alpha < 1f)
        {
            group.alpha += Time.deltaTime / time;
            yield return null;
        }
    }
}
