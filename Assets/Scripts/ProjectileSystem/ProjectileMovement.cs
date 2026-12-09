using UnityEngine;

public class ProjectileMovement : MonoBehaviour
{
    public float speed = 15f;

    void Update()
    {
        transform.Translate(speed * Time.deltaTime * Vector3.forward, Space.World);
    }
}
