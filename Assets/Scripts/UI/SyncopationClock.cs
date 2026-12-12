using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Graphic))]
public class BeatClockUI : MonoBehaviour
{
    [SerializeField] private Color inactiveColor =
        new Color(0.3f, 0.3f, 0.3f, 0.5f);

    [SerializeField] private Color activeColor =
        Color.yellow;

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