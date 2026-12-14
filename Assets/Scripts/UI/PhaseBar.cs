using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class PhaseBarUI : MonoBehaviour
{
    [SerializeField, Tooltip("The marker for the current timing of the phase")]
    private RectTransform marker;

    private RectTransform bar;

    private void Awake()
    {
        bar = GetComponent<RectTransform>();
    }

    private void LateUpdate()
    {
        float progress = (float)GameSystem.Instance.GetPhaseProgress();

        // 0 at the beginning/end, 1 halfway through
        float bounceProgress =
            1f - Mathf.Abs(2f * progress - 1f);

        // Keep the marker inside the bar
        float maxDistance =
            (bar.rect.width - marker.rect.width) / 2f;

        // Phase A goes left; Phase B goes right
        float direction =
            GameSystem.Instance.IsPhaseB() ? 1f : -1f;

        float x = direction * bounceProgress * maxDistance;

        marker.anchoredPosition = new Vector2(x, 0f);
    }
}