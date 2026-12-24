using UnityEngine;
using TMPro;
using System.Collections.Generic;
using UnityEngine.UI;

public class HackHud : MonoBehaviour
{
    [SerializeField] GameObject crosshair;
    [SerializeField] TMP_Text hintText;
    [SerializeField] Image tagPrefab;

    List<Image> tags = new List<Image>();

    private void Awake()
    {
        Hide();
    }

    public void ShowScan()
    {
        crosshair.SetActive(true);
    }

    public void HideScan()
    {
        crosshair.SetActive(false);

        foreach (var tag in tags)
            tag.gameObject.SetActive(false);
    }
    
    public void Hide()
    {
        HideScan();
        hintText.text = "";
    }

    public void SetHint(string text, Color color)
    {
        hintText.text = text;
        hintText.color = color;
    }

    public void UpdateTags(List<RobotController> robots, RobotController candidate, Camera cam)
    {
        while (tags.Count < robots.Count)
            tags.Add(Instantiate(tagPrefab, transform));

        for (int i = 0; i < tags.Count; i++)
        {
            if(i >= robots.Count || robots[i] == null)
            {
                tags[i].gameObject.SetActive(false);
                continue;
            }

            var robot = robots[i];
            Vector3 pos = cam.WorldToScreenPoint(robot.TagPosition);

            tags[i].gameObject.SetActive(pos.z > 0);
            tags[i].transform.position = new Vector3(pos.x, pos.y, 0);

            if (robot.HackOnCooldown) tags[i].color = Color.grey;
            else tags[i].color = robot == candidate ? Color.cyan : Color.white;
        }
    }
}
