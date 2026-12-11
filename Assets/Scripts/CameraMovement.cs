using UnityEngine;

public class CameraMovement : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float move_speed = 5f;

    private readonly float cameraZ = -10f;

    private void LateUpdate()
    {
        Vector3 targetPosition = new(
            target.position.x, target.position.y, cameraZ
            );

        transform.position = Vector3.Lerp(
            transform.position, targetPosition, move_speed * Time.deltaTime
        );
    }
}
