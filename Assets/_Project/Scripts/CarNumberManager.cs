
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using GreenPig.Shared;

public class CarNumberManager : MonoBehaviour
{
    [Header("칸 번호 이미지")]
    public Image carNumberImage;

    [Header("칸 번호 글자 (이미지가 없는 칸에서 대신 표시)")]
    [Tooltip("carSprites에 그 칸 이미지가 없으면 이미지를 숨기고 \"N번 칸\" 글자로 표시")]
    public TMP_Text carNumberText;

    [Header("칸별 이미지 (배열 번호 = 칸 번호, 0번 칸부터)")]
    [Tooltip("스테이지마다 칸 수가 달라서(0번 칸 + 이상현상 수 5~8개) 0~8번까지 넣을 수 있게 배열로 받음")]
    public Sprite[] carSprites = new Sprite[9];

    [Header("현재 객차 번호")]
    public int currentCarNumber = 0;

    private void OnEnable()
    {
        GameEvents.CarEntered += OnCarEntered;
        UpdateCarNumberUI();
    }

    private void OnDisable()
    {
        GameEvents.CarEntered -= OnCarEntered;
    }

    // carIndex = 실제 칸 번호 (0번 칸 = 0, 1번 칸 = 1, ...), lastIndex = 이번 스테이지 마지막 칸 번호
    private void OnCarEntered(int carIndex, int lastIndex)
    {
        SetCarNumber(carIndex);
    }

    public void SetCarNumber(int carNumber)
    {
        if (carNumber < 0 || carSprites == null || carNumber >= carSprites.Length)
        {
            Debug.LogWarning($"지원하지 않는 객차 번호: {carNumber}");
            return;
        }

        currentCarNumber = carNumber;
        UpdateCarNumberUI();
    }

    private void UpdateCarNumberUI()
    {
        Sprite selectedSprite = null;

        if (carSprites != null && currentCarNumber >= 0 && currentCarNumber < carSprites.Length)
        {
            selectedSprite = carSprites[currentCarNumber];
        }

        bool useImage = selectedSprite != null && carNumberImage != null;

        // 칸 이미지가 있으면 이미지, 없으면 "N번 칸" 글자 (아트팀 칸 번호 이미지가 다 나오기 전까지)
        if (carNumberImage != null)
        {
            carNumberImage.gameObject.SetActive(useImage);
            if (useImage) carNumberImage.sprite = selectedSprite;
        }

        if (carNumberText != null)
        {
            carNumberText.gameObject.SetActive(!useImage);
            carNumberText.text = $"{currentCarNumber}번 칸";
        }

        if (!useImage && carNumberText == null)
        {
            Debug.LogWarning(
                $"{currentCarNumber}번 칸 이미지가 아직 등록되지 않았고 CarNumberText도 연결되지 않았습니다."
            );
        }
    }
}
