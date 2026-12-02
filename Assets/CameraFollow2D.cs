using UnityEngine;

public class CameraFollow2D : MonoBehaviour
{
    public static CameraFollow2D Instance; // 單例，方便爆炸腳本直接呼叫

    [Header("跟隨目標")]
    public Transform currentTarget;

    [Header("平滑移動參數")]
    public float smoothSpeed = 5f;
    public Vector3 offset = new Vector3(0f, 0f, -10f);

    [Header("鏡頭拉遠 (Zoom) 參數")]
    public float defaultZoom = 5f;       // 平時相機大小
    public float explosionZoom = 7.5f;   // 爆炸時鏡頭拉遠的大小
    public float zoomSpeed = 3f;         // 鏡頭縮放過渡速度

    private Camera cam;
    private float targetZoom;

    void Awake()
    {
        Instance = this;
        cam = GetComponent<Camera>();
        targetZoom = defaultZoom;
        if (cam != null) cam.orthographicSize = defaultZoom;
    }

    void LateUpdate()
    {
        // 1. 平滑跟隨目標位置
        if (currentTarget != null)
        {
            Vector3 desiredPosition = currentTarget.position + offset;
            desiredPosition.z = -10f; // 確保 2D 鏡頭 Z 軸維持在 -10
            transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
        }

        // 2. 平滑縮放視野 (Orthographic Size)
        if (cam != null && cam.orthographic)
        {
            cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, targetZoom, zoomSpeed * Time.deltaTime);
        }
    }

    // 切換跟隨目標與視野大小
    public void TrackObject(Transform newTarget, bool zoomOut)
    {
        currentTarget = newTarget;
        targetZoom = zoomOut ? explosionZoom : defaultZoom;
    }

    // 重設回預設大小（之後換回合或切回發射點時使用）
    public void ResetZoom()
    {
        targetZoom = defaultZoom;
    }
}