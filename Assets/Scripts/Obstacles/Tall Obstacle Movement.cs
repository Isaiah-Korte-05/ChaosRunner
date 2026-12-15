using UnityEngine;

public class TallObstacleMovement : MonoBehaviour
{
    // fixed speed, but Time.deltaTime is slowly increased during the game
    public float speed = 3f;

    // Update is called once per frame
    private void Start()
    {
        transform.Rotate(180f, 0f, 0f);
    }
    void Update()
    {
        transform.Translate(speed * Time.deltaTime * Vector3.back, Space.World);
    }
}
