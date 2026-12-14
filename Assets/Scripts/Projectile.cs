using UnityEngine;

public class Projectile : MonoBehaviour
{
    [Min(0.01f), Tooltip("The movement speed of the projectile")]
    public float speed = 1f; // This changes the velocity of the projectile when it is instantiated in Player.cs

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Wall"))
        {
            Destroy(gameObject);
        }
    }
}
