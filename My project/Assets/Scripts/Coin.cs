using UnityEngine;

public class Coin : MonoBehaviour
{
    [Header("Animation")]
    public float rotateSpeed = 120f;
    public float bobSpeed = 2.5f;
    public float bobHeight = 0.2f;

    private float startY;
    private float phaseOffset;

    void Start()
    {
        startY = transform.position.y;
        phaseOffset = transform.position.z * 0.5f;
    }

    void Update()
    {
        transform.Rotate(0f, rotateSpeed * Time.deltaTime, 0f, Space.World);
        float yOffset = Mathf.Sin(Time.time * bobSpeed + phaseOffset) * bobHeight;
        Vector3 pos = transform.position;
        pos.y = startY + yOffset;
        transform.position = pos;
    }
}
