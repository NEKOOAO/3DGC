using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class followPlayer : MonoBehaviour
{
    public Transform player;
    public float mouseSensitivity = 120f;
    public float distance = 3f;
    public float height = 1.5f;
    public float shoulderOffset = 0.5f;

    private float yaw = 0f;
    private float pitch = 10f;

    void LateUpdate()
    {
        // 滑鼠控制
        yaw += Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
        pitch -= Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;
        pitch = Mathf.Clamp(pitch, -30f, 60f);

        // 計算旋轉
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
        transform.position = player.position + Vector3.up * height;
        transform.rotation = rotation;

        // 設定攝影機實際位置（在右後方）
        Vector3 offset = rotation * new Vector3(shoulderOffset, 0, -distance);
        Camera.main.transform.position = transform.position + offset;
        Camera.main.transform.LookAt(player.position + Vector3.up * height);
    }
}
