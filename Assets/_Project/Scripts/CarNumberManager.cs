
using UnityEngine;
using UnityEngine.UI;

public class CarNumberManager : MonoBehaviour
{
    [Header("칸 번호 이미지")]
    public Image carNumberImage;

    [Header("칸별 이미지")]
    public Sprite car1Sprite;
    public Sprite car2Sprite;
    public Sprite car3Sprite;

    [Header("현재 객차 번호")]
    [Range(1, 3)]
    public int currentCarNumber = 1;

    private void Start()
    {
        UpdateCarNumberUI();
    }

    public void SetCarNumber(int carNumber)
    {
        if (carNumber < 1 || carNumber > 3)
        {
            Debug.LogWarning("객차 번호는 1~3만 가능합니다.");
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
            case 1:
                selectedSprite = car1Sprite;
                break;

            case 2:
                selectedSprite = car2Sprite;
                break;

            case 3:
                selectedSprite = car3Sprite;
                break;
        }

        // 이미지가 아직 없는 칸은 기존 이미지를 유지
        if (selectedSprite != null)
        {
            carNumberImage.sprite = selectedSprite;
        }
        else
        {
            Debug.LogWarning(
                currentCarNumber + "번 칸 이미지가 아직 등록되지 않았습니다."
            );
        }
    }
}
