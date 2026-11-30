
using UnityEngine;
using UnityEngine.UI;
using GreenPig.Shared;

public class CarNumberManager : MonoBehaviour
{
    [Header("칸 번호 이미지")]
    public Image carNumberImage;

    [Header("칸별 이미지")]
    public Sprite car0Sprite;
    public Sprite car5Sprite;
    public Sprite car6Sprite;
    public Sprite car7Sprite;
    public Sprite car8Sprite;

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

    private void OnCarEntered(int carIndex, int lastIndex)
    {
        SetCarNumber(carIndex);
    }

    public void SetCarNumber(int carNumber)
    {
        if (carNumber != 0 && (carNumber < 5 || carNumber > 8))
        {
            Debug.LogWarning($"지원하지 않는 객차 번호: {carNumber}");
            return;
        }

        currentCarNumber = carNumber;
        UpdateCarNumberUI();
    }

    private void UpdateCarNumberUI()
    {
        if (carNumberImage == null)
        {
            Debug.LogWarning("CarNumberImage가 연결되지 않았습니다!");
            return;
        }

        Sprite selectedSprite = null;

        switch (currentCarNumber)
        {
            case 0: selectedSprite = car0Sprite; break;
            case 5: selectedSprite = car5Sprite; break;
            case 6: selectedSprite = car6Sprite; break;
            case 7: selectedSprite = car7Sprite; break;
            case 8: selectedSprite = car8Sprite; break;
        }

        if (selectedSprite != null)
        {
            carNumberImage.sprite = selectedSprite;
        }
        else
        {
            Debug.LogWarning(
                $"{currentCarNumber}번 칸 이미지가 아직 등록되지 않았습니다."
            );
        }
    }
}
