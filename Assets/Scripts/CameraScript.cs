using UnityEngine;

public class CameraScript : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float moveSpeed = 5f;

    private const float k_cameraZ = -10f;

    private void LateUpdate()
    {
        Vector3 targetPosition = new(
            target.position.x, target.position.y, k_cameraZ
        );

        transform.position = Vector3.Lerp(
            transform.position, targetPosition, moveSpeed * Time.deltaTime
        );
    }
}
