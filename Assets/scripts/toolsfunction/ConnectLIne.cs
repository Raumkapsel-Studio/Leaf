
using UnityEngine;

public class ConnectLIne : MonoBehaviour
{
    [Header("Rotation Settings")]
    public float maxAngle = 57f;
    public float speed = 1f;

    private float randomOffset;
    private float elapsed;

    [SerializeField] private bool isflip;

    [NonReorderable] public float currentangle;


    void OnEnable()
    {
        float startAngle;

        if (isflip)
        {
            bool flip = Random.value > 0.5f;
            startAngle = flip ? -maxAngle : maxAngle;
        }
        else
        {
            startAngle = maxAngle;
        }

        randomOffset = Mathf.Asin(startAngle / maxAngle);
        elapsed = 0f;
        currentangle = startAngle;
        transform.localRotation = Quaternion.Euler(0f, 0f, startAngle);
    }

    void Update()
    {
        // 用正弦函数产生平滑往返 [-1, 1]
        elapsed += Time.deltaTime;
        float angle = Mathf.Sin(elapsed * speed + randomOffset) * maxAngle;
        currentangle = angle;

        // 应用到本地旋转（只在 Z 轴上旋转）
        transform.localRotation = Quaternion.Euler(0, 0, angle);
    }
}
