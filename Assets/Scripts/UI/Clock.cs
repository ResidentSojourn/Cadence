using UnityEngine;
using TMPro;

[RequireComponent(typeof(TMP_Text))]
public class TimeRemainingUI : MonoBehaviour
{
    private TMP_Text timerText;

    private void Awake()
    {
        timerText = GetComponent<TMP_Text>();
    }

    private void Update()
    {
        // Calculate remaining time
        double remaining = System.Math.Max(
            0.0,
            GameSystem.Instance.K_FullTime -
            GameSystem.Instance.TimeInSeconds
        );

        // Convert to minutes and seconds
        int totalSeconds = Mathf.CeilToInt((float) remaining);

        if (totalSeconds <= 0)
        {
            timerText.text = "00:00";
            return;
        }

        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;

        // Display as MM:SS
        timerText.text = $"{minutes:00}:{seconds:00}";
    }
}