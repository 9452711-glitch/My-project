using UnityEngine;
using UnityEngine.InputSystem;

public class BombLauncher : MonoBehaviour
{
    private Rigidbody2D rb;
    private Camera cam;

    private bool isDragging = false;
    private Vector2 dragStartPos;

    [Header("彈射參數")]
    public float launchPower = 8f;
    public float maxDragDistance = 2.5f;
    public float clickRadius = 1.5f;

    [Header("點狀軌跡設定")]
    public GameObject dotPrefab;          // 圓點預製體
    public int dotCount = 15;             // 圓點數量
    public float timeStep = 0.08f;        // 點與點的時間間隔（拉大點距）
    private GameObject[] dotPool;         // 存放生成的點物件

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        cam = Camera.main;
        if (cam == null) cam = FindAnyObjectByType<Camera>();

        // 初始化圓點物件池
        CreateDotPool();
    }

    void CreateDotPool()
    {
        if (dotPrefab == null) return;

        dotPool = new GameObject[dotCount];
        for (int i = 0; i < dotCount; i++)
        {
            dotPool[i] = Instantiate(dotPrefab, transform.position, Quaternion.identity);
            dotPool[i].SetActive(false); // 平時全部隱藏
        }
    }

    void Update()
    {
        if (cam == null || Mouse.current == null) return;

        Vector2 mouseScreen = Mouse.current.position.ReadValue();
        Vector3 worldPoint = cam.ScreenToWorldPoint(new Vector3(mouseScreen.x, mouseScreen.y, -cam.transform.position.z));
        Vector2 mouseWorld = new Vector2(worldPoint.x, worldPoint.y);

        // 1. 滑鼠按下抓取
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            float dist = Vector2.Distance(mouseWorld, transform.position);
            if (dist <= clickRadius)
            {
                isDragging = true;
                dragStartPos = mouseWorld;
                rb.bodyType = RigidbodyType2D.Kinematic;
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;

                SetDotsActive(true);
            }
        }

        // 2. 拖曳中：排佈所有圓點
        if (isDragging && Mouse.current.leftButton.isPressed)
        {
            Vector2 dragVector = mouseWorld - dragStartPos;
            if (dragVector.magnitude > maxDragDistance)
            {
                dragVector = dragVector.normalized * maxDragDistance;
            }

            Vector2 launchForce = -dragVector * launchPower;
            Vector2 initialVelocity = launchForce / rb.mass;

            UpdateDotPositions(initialVelocity);
        }

        // 3. 放開發射：隱藏圓點
        if (isDragging && Mouse.current.leftButton.wasReleasedThisFrame)
        {
        isDragging = false;
        rb.bodyType = RigidbodyType2D.Dynamic;

        SetDotsActive(false);

         Vector2 dragVector = mouseWorld - dragStartPos;
         if (dragVector.magnitude > maxDragDistance)
        {
             dragVector = dragVector.normalized * maxDragDistance;
         }

            Vector2 launchForce = -dragVector * launchPower;
            rb.AddForce(launchForce, ForceMode2D.Impulse);

    // ▼▼ 加入這一行：通知爆炸腳本開始計算碰撞與引信 ▼▼
            GetComponent<BombExplosion>()?.OnLaunch();
        }
    }

    // 計算重力並更新每個點的位置
    void UpdateDotPositions(Vector2 startVelocity)
    {
        if (dotPool == null) return;

        Vector2 startPosition = transform.position;
        Vector2 gravity = Physics2D.gravity * rb.gravityScale;

        for (int i = 0; i < dotCount; i++)
        {
            float t = (i + 1) * timeStep; // 稍微錯開起始點
            Vector2 point = startPosition + (startVelocity * t) + (0.5f * gravity * t * t);
            
            dotPool[i].transform.position = point;
        }
    }

    void SetDotsActive(bool active)
    {
        if (dotPool == null) return;
        for (int i = 0; i < dotCount; i++)
        {
            if (dotPool[i] != null) dotPool[i].SetActive(active);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, clickRadius);
    }
}