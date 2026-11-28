using UnityEngine;

public class AutoRotate : MonoBehaviour
{
    [Header("旋转速度 度/秒")]
    public Vector3 rotateSpeed = new Vector3(0, 90, 0);
    [Header("是否启动旋转")]
    public bool isRotate = true;

    void Update()
    {
        if (isRotate)
        {
            // 按每秒rotateSpeed角度旋转，不受帧率影响
            transform.Rotate(rotateSpeed * Time.deltaTime);
        }
    }
}
