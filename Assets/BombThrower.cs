using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class BombThrower : MonoBehaviour
{
    public enum AimMode { Mouse, Keyboard }

    [Header("操作模式與朝向設定")]
    public AimMode aimMode = AimMode.Mouse;
    public Key keyboardThrowKey = Key.F;
    public bool defaultFacingLeft = true;

    [Header("能量 (Mana) 消耗設定")]
    [InspectorName("單顆炸彈能量消耗")]
    public int bombManaCost = 3;

    [Header("炸彈與生成位置")]
    public GameObject bombPrefab;
    public Transform throwPoint;

    [Header("力道與角度設定")]
    public float minThrowForce = 4f;
    public float maxThrowForce = 18f;
    public float maxDragDistance = 6f;
    public float keyboardChargeTime = 1.0f;
    [Range(15f, 75f)]
    public float keyboardThrowAngle = 45f;
    public bool autoFaceMouse = true;
    [Range(90f, 180f)]
    public float maxAngleFromUp = 135f;

    [Header("拋物線點點設定")]
    public GameObject dotPrefab;
    public int numberOfDots = 15;
    public float spaceBetweenDots = 0.08f;

    [Header("冷卻時間 (CD) 設定")]
    public float cooldownTime = 0.8f;
    public Image cooldownFillImage;

    [Header("選配：力道條 UI")]
    public Slider chargeSlider;

    private float nextThrowAllowedTime = 0f;
    private float currentChargeTimer = 0f;
    private bool isAiming = false;
    private GameObject heldBomb;
    private GameObject[] dots;
    private Camera mainCam;
    private bool canActThisTurn = true;
    private CharacterMana characterMana;

    void Start()
    {
        mainCam = Camera.main;
        characterMana = GetComponent<CharacterMana>();

        if (dotPrefab != null)
        {
            dots = new GameObject[numberOfDots];
            for (int i = 0; i < numberOfDots; i++)
            {
                dots[i] = Instantiate(dotPrefab, transform.position, Quaternion.identity);
                dots[i].SetActive(false);
            }
        }

        if (chargeSlider != null) chargeSlider.gameObject.SetActive(false);
        if (cooldownFillImage != null) cooldownFillImage.fillAmount = 0f;
    }

    void Update()
    {
        if (!canActThisTurn)
        {
            CancelAiming();
            return;
        }

        float remainingCooldown = nextThrowAllowedTime - Time.time;
        bool isOnCooldown = remainingCooldown > 0f;

        if (cooldownFillImage != null)
        {
            cooldownFillImage.fillAmount = isOnCooldown ? Mathf.Clamp01(remainingCooldown / cooldownTime) : 0f;
        }

        if (isOnCooldown && !isAiming) return;

        bool pressDown = false;
        bool holdInput = false;
        bool releaseInput = false;

        if (aimMode == AimMode.Mouse && Mouse.current != null)
        {
            pressDown = Mouse.current.leftButton.wasPressedThisFrame;
            holdInput = Mouse.current.leftButton.isPressed;
            releaseInput = Mouse.current.leftButton.wasReleasedThisFrame;
        }
        else if (aimMode == AimMode.Keyboard && Keyboard.current != null)
        {
            var keyControl = Keyboard.current[keyboardThrowKey];
            pressDown = keyControl.wasPressedThisFrame;
            holdInput = keyControl.isPressed;
            releaseInput = keyControl.wasReleasedThisFrame;
        }

        if (pressDown && !isAiming && !isOnCooldown)
        {
            if (characterMana != null && !characterMana.HasEnoughMana(bombManaCost))
            {
                Debug.Log($"<color=yellow>{gameObject.name} 能量不足（需要 {bombManaCost} 點）！</color>");
                return;
            }
            StartHoldingBomb();
        }

        if (holdInput && isAiming)
        {
            if (aimMode == AimMode.Mouse && autoFaceMouse) FaceTowardsMouse();
            else if (aimMode == AimMode.Keyboard) currentChargeTimer += Time.deltaTime;

            if (heldBomb != null && throwPoint != null)
            {
                heldBomb.transform.position = throwPoint.position;
            }

            UpdateDotsPosition();

            if (chargeSlider != null)
            {
                chargeSlider.gameObject.SetActive(true);
                chargeSlider.value = GetCurrentPowerRatio();
            }
        }

        if (releaseInput && isAiming)
        {
            if (characterMana != null && !characterMana.SpendMana(bombManaCost))
            {
                CancelAiming();
                return;
            }

            ReleaseAndThrowBomb();
            isAiming = false;
            currentChargeTimer = 0f;
            nextThrowAllowedTime = Time.time + cooldownTime;
            HideDots();

            if (chargeSlider != null) chargeSlider.gameObject.SetActive(false);
        }
    }

    public bool CanAffordBomb()
    {
        if (characterMana == null) characterMana = GetComponent<CharacterMana>();
        if (characterMana == null) return true;
        return characterMana.HasEnoughMana(bombManaCost);
    }

    void CancelAiming()
    {
        if (!isAiming) return;
        isAiming = false;
        HideDots();
        if (heldBomb != null) Destroy(heldBomb);
        if (chargeSlider != null) chargeSlider.gameObject.SetActive(false);
    }

    bool IsFacingRight()
    {
        return defaultFacingLeft ? (transform.localScale.x < 0f) : (transform.localScale.x > 0f);
    }

    float GetCurrentPowerRatio()
    {
        if (aimMode == AimMode.Mouse)
        {
            Vector2 startPos = (throwPoint != null) ? (Vector2)throwPoint.position : (Vector2)transform.position;
            float distance = Vector2.Distance(startPos, GetMouseWorldPosition());
            return Mathf.Clamp01(distance / Mathf.Max(0.1f, maxDragDistance));
        }
        return Mathf.Clamp01(currentChargeTimer / Mathf.Max(0.1f, keyboardChargeTime));
    }

    Vector2 CalculateThrowVelocity()
    {
        float finalForce = Mathf.Lerp(minThrowForce, maxThrowForce, GetCurrentPowerRatio());

        if (aimMode == AimMode.Mouse)
        {
            Vector2 startPos = (throwPoint != null) ? (Vector2)throwPoint.position : (Vector2)transform.position;
            Vector2 rawDirection = (GetMouseWorldPosition() - startPos).normalized;

            if (rawDirection.sqrMagnitude < 0.001f)
            {
                float facing = IsFacingRight() ? 1f : -1f;
                rawDirection = new Vector2(facing, 0.5f).normalized;
            }

            float signedAngle = Vector2.SignedAngle(Vector2.up, rawDirection);
            float clampedAngle = Mathf.Clamp(signedAngle, -maxAngleFromUp, maxAngleFromUp);
            Vector2 clampedDirection = Quaternion.Euler(0f, 0f, clampedAngle) * Vector2.up;
            return clampedDirection.normalized * finalForce;
        }
        else
        {
            float facing = IsFacingRight() ? 1f : -1f;
            float rad = keyboardThrowAngle * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(rad) * facing, Mathf.Sin(rad)).normalized * finalForce;
        }
    }

    Vector2 GetMouseWorldPosition()
    {
        if (mainCam == null) mainCam = Camera.main;
        if (Mouse.current == null || mainCam == null) return (Vector2)throwPoint.position + Vector2.right;

        Vector2 mouseScreenPos = Mouse.current.position.ReadValue();
        float zDistance = Mathf.Abs(mainCam.transform.position.z - transform.position.z);
        Vector3 worldPos = mainCam.ScreenToWorldPoint(new Vector3(mouseScreenPos.x, mouseScreenPos.y, zDistance));
        return new Vector2(worldPos.x, worldPos.y);
    }

    void FaceTowardsMouse()
    {
        float deltaX = GetMouseWorldPosition().x - transform.position.x;
        if (Mathf.Abs(deltaX) <= 0.05f) return;

        float sign = (deltaX > 0f) ? (defaultFacingLeft ? -1f : 1f) : (defaultFacingLeft ? 1f : -1f);
        transform.localScale = new Vector3(sign * Mathf.Abs(transform.localScale.x), transform.localScale.y, transform.localScale.z);
    }

    void UpdateDotsPosition()
    {
        if (dots == null || throwPoint == null || heldBomb == null) return;

        Vector2 startPos = throwPoint.position;
        Vector2 startVelocity = CalculateThrowVelocity();
        Rigidbody2D bombRb = heldBomb.GetComponent<Rigidbody2D>();
        float gravityScale = (bombRb != null) ? bombRb.gravityScale : 1f;
        Vector2 gravity = Physics2D.gravity * gravityScale;

        for (int i = 0; i < dots.Length; i++)
        {
            dots[i].SetActive(true);
            float t = (i + 1) * spaceBetweenDots;
            Vector2 dotPos = startPos + startVelocity * t + 0.5f * gravity * (t * t);
            dots[i].transform.position = new Vector3(dotPos.x, dotPos.y, 0f);
        }
    }

    void HideDots()
    {
        if (dots == null) return;
        for (int i = 0; i < dots.Length; i++)
        {
            if (dots[i] != null) dots[i].SetActive(false);
        }
    }

    void StartHoldingBomb()
    {
        if (bombPrefab == null || throwPoint == null) return;

        isAiming = true;
        currentChargeTimer = 0f;
        if (aimMode == AimMode.Mouse && autoFaceMouse) FaceTowardsMouse();

        heldBomb = Instantiate(bombPrefab, throwPoint.position, Quaternion.identity, throwPoint);

        Rigidbody2D bombRb = heldBomb.GetComponent<Rigidbody2D>();
        if (bombRb != null)
        {
            bombRb.bodyType = RigidbodyType2D.Kinematic;
            bombRb.linearVelocity = Vector2.zero;
        }

        Collider2D bombCol = heldBomb.GetComponent<Collider2D>();
        if (bombCol != null) bombCol.enabled = false;
    }

    void ReleaseAndThrowBomb()
    {
        if (heldBomb == null) return;

        heldBomb.transform.SetParent(null);
        Collider2D bombCol = heldBomb.GetComponent<Collider2D>();
        if (bombCol != null) bombCol.enabled = true;

        Vector2 finalVelocity = CalculateThrowVelocity();
        float spinDirection = (finalVelocity.x >= 0f) ? -1f : 1f;

        Rigidbody2D bombRb = heldBomb.GetComponent<Rigidbody2D>();
        if (bombRb != null)
        {
            bombRb.bodyType = RigidbodyType2D.Dynamic;
            bombRb.linearVelocity = finalVelocity;
            bombRb.angularVelocity = spinDirection * 200f;
        }

        BombExplosion bombScript = heldBomb.GetComponent<BombExplosion>();
        if (bombScript != null) bombScript.OnLaunch();

        heldBomb = null;

        if (TurnManager.Instance != null)
        {
            TurnManager.Instance.OnBombThrown();
        }
    }

    public void SetTurnControl(bool active)
    {
        canActThisTurn = active;
        if (!active) CancelAiming();
    }
}