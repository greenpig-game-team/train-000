
using UnityEngine;
using UnityEngine.UI;
using GreenPig.Shared;

public class SanityManager : MonoBehaviour
{
    [Header("정신력 바 10칸")]
    public Image[] sanitySegments;

    private int currentSanity = 10;
    private int maxSanity = 10;

    private void OnEnable()
    {
        GameEvents.SanityChanged += OnSanityChanged;
        UpdateSanityUI();
    }

    private void OnDisable()
    {
        GameEvents.SanityChanged -= OnSanityChanged;
    }

    private void OnSanityChanged(int current, int max)
    {
        currentSanity = current;
        maxSanity = max;

        UpdateSanityUI();
    }

    private void UpdateSanityUI()
    {
        Color filledColor = new Color32(210, 40, 40, 255);
        Color emptyColor = new Color32(100, 110, 115, 255);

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
