using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Graphic))]
public class BeatClockUI : MonoBehaviour
{
    [SerializeField, Tooltip("The color when the hit window is closed")]
    private Color inactiveColor = new(0.3f, 0.3f, 0.3f, 0.5f);

    [SerializeField, Tooltip("The color when the hit window is open")]
    private Color activeColor = Color.yellow;

    private Graphic clockGraphic;

    private void Awake()
    {
        clockGraphic = GetComponent<Graphic>();
        clockGraphic.color = inactiveColor;
    }

    private void LateUpdate()
    {
        clockGraphic.color = GameSystem.Instance.IsHitWindowOpen()
            ? activeColor
            : inactiveColor;
    }
}