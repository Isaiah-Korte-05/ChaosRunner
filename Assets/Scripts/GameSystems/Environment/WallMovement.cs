using UnityEngine;

public class WallMovement : MonoBehaviour
{
    // fixed speed, but Time.deltaTime is slowly increased during the game
    public float speed = 3f;

    // Update is called once per frame
    void Update()
    {
        transform.Translate(speed * Time.deltaTime * Vector3.back, Space.World);
    }
}
