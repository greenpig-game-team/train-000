
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SanityManager : MonoBehaviour
{
    public int maxSanity = 10;
    public int currentSanity = 10;

    public TextMeshProUGUI sanityLabel;
    public Image[] sanitySegments;

    private void Start()
    {
        currentSanity = maxSanity;
        UpdateSanityUI();
    }

    public void ChangeSanity(int amount)
    {
        currentSanity = Mathf.Clamp(
            currentSanity + amount,
            0,
            maxSanity
        );

        UpdateSanityUI();

        Debug.Log("현재 정신력: " + currentSanity);

        if (currentSanity == 0)
        {
            Debug.Log("게임오버! 스테이지 재시작 필요");
            // 실제 게임오버 및 재시작은 다음 단계에서 연결
        }
    }

    private void UpdateSanityUI()
    {

        Color filledColor = new Color32(210, 40, 40, 255); // 빨간색
        Color emptyColor = new Color32(100, 110, 115, 255); // 빈칸 회색


        for (int i = 0; i < sanitySegments.Length; i++)
        {
            if (sanitySegments[i] == null)
                continue;

            sanitySegments[i].enabled = true;

            sanitySegments[i].color =
                i < currentSanity ? filledColor : emptyColor;
        }
    }
}
