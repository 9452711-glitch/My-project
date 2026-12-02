using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class CharacterMovement2D : MonoBehaviour
{
    public enum ControlType
    {
        ArrowKeys, // 方向鍵 (上下左右) - 給 GG 用
        WASD       // WASD 鍵 - 給 RR 用
    }

    [Header("玩家按鍵與朝向設定")]
    public ControlType controlType = ControlType.ArrowKeys;
    [Tooltip("如果角色的原始圖檔是「朝左畫的」請打勾（例如 GG）；如果原始圖檔是「朝右畫的」請取消打勾（例如 RR）")]
    public bool defaultFacingLeft = true;

    [Header("移動模式選擇")]
    public bool allowVerticalFly = false;

    [Header("移動與跳躍數值")]
    public float moveSpeed = 5f;
    public float jumpForce = 10f;

    [Header("地面偵測設定（跳躍必備）")]
    public Transform groundCheck;
    public float checkRadius = 0.25f;
    public LayerMask groundLayer;

    private Rigidbody2D rb;
    private Animator anim;
    private Vector2 moveInput;
    private bool isGrounded;
    private float knockbackTimer = 0f;
    private bool canActThisTurn = true;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponentInChildren<Animator>();
        rb.freezeRotation = true;

        if (allowVerticalFly)
        {
            rb.gravityScale = 0f;
        }
    }

    void Update()
    {
        if (knockbackTimer > 0f)
        {
            knockbackTimer -= Time.deltaTime;
            moveInput = Vector2.zero;
            return;
        }

        if (!canActThisTurn)
        {
            moveInput = Vector2.zero;
            if (anim != null) anim.SetFloat("Speed", 0f);
            return;
        }

        if (!allowVerticalFly && groundCheck != null)
        {
            isGrounded = Physics2D.OverlapCircle(groundCheck.position, checkRadius, groundLayer);
        }

        moveInput = Vector2.zero;

        if (Keyboard.current != null)
        {
            if (controlType == ControlType.ArrowKeys)
            {
                if (Keyboard.current.rightArrowKey.isPressed) moveInput.x += 1f;
                if (Keyboard.current.leftArrowKey.isPressed)  moveInput.x -= 1f;
                if (Keyboard.current.upArrowKey.isPressed)    moveInput.y += 1f;
                if (Keyboard.current.downArrowKey.isPressed)  moveInput.y -= 1f;

                if (!allowVerticalFly && Keyboard.current.upArrowKey.wasPressedThisFrame && isGrounded)
                {
                    rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
                }
            }
            else if (controlType == ControlType.WASD)
            {
                if (Keyboard.current.dKey.isPressed) moveInput.x += 1f;
                if (Keyboard.current.aKey.isPressed) moveInput.x -= 1f;
                if (Keyboard.current.wKey.isPressed) moveInput.y += 1f;
                if (Keyboard.current.sKey.isPressed) moveInput.y -= 1f;

                if (!allowVerticalFly && Keyboard.current.wKey.wasPressedThisFrame && isGrounded)
                {
                    rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
                }
            }
        }

        if (moveInput.x > 0.01f)
        {
            float sign = defaultFacingLeft ? -1f : 1f;
            transform.localScale = new Vector3(sign * Mathf.Abs(transform.localScale.x), transform.localScale.y, transform.localScale.z);
        }
        else if (moveInput.x < -0.01f)
        {
            float sign = defaultFacingLeft ? 1f : -1f;
            transform.localScale = new Vector3(sign * Mathf.Abs(transform.localScale.x), transform.localScale.y, transform.localScale.z);
        }

        if (anim != null)
        {
            float currentSpeed = allowVerticalFly ? moveInput.magnitude : Mathf.Abs(moveInput.x);
            anim.SetFloat("Speed", currentSpeed);
        }
    }

    void FixedUpdate()
    {
        if (knockbackTimer > 0f || !canActThisTurn) return;

        if (allowVerticalFly)
        {
            if (moveInput.sqrMagnitude > 0.01f)
            {
                rb.linearVelocity = moveInput.normalized * moveSpeed;
            }
            else
            {
                rb.linearVelocity = Vector2.zero;
            }
        }
        else
        {
            if (Mathf.Abs(moveInput.x) > 0.01f)
            {
                rb.linearVelocity = new Vector2(moveInput.x * moveSpeed, rb.linearVelocity.y);
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(groundCheck.position, checkRadius);
        }
    }

    public void ApplyExplosionKnockback(Vector2 explosionForce, float stunTime = 0.35f)
    {
        knockbackTimer = stunTime;

        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.AddForce(explosionForce, ForceMode2D.Impulse);
        }

        StopAllCoroutines();
        StartCoroutine(FlashRedCoroutine());
    }

    private IEnumerator FlashRedCoroutine()
    {
        SpriteRenderer[] sprites = GetComponentsInChildren<SpriteRenderer>();
        foreach (var s in sprites) s.color = new Color(1f, 0.35f, 0.35f, 1f);

        yield return new WaitForSeconds(0.15f);

        foreach (var s in sprites) s.color = Color.white;
    }

    public void SetTurnControl(bool active)
    {
        canActThisTurn = active;
        if (!active) moveInput = Vector2.zero;
    }
}