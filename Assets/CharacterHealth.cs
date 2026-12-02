using UnityEngine;
using UnityEngine.UI;

public class CharacterHealth : MonoBehaviour
{
    [Header("生命值設定")]
    public float maxHealth = 100f;
    public float currentHealth;

    [Header("血條 UI（選配：拖入對應的 Slider 或 Image）")]
    public Slider healthSlider;      // 如果血條是用 UI Slider 拖這裡
    public Image healthFillImage;    // 如果血條是用 Filled Image 拖這裡

    private bool isDead = false;

    void Start()
    {
        currentHealth = maxHealth;
        UpdateHealthUI();
    }

    // 讓炸彈或攻擊呼叫的扣血方法
    public void TakeDamage(float damageAmount)
    {
        if (isDead) return;

        currentHealth -= damageAmount;
        currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
        UpdateHealthUI();

        Debug.Log($"<color=orange>{gameObject.name} 受到 {damageAmount:F1} 點傷害，剩餘血量：{currentHealth:F1}</color>");

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    void UpdateHealthUI()
    {
        float ratio = currentHealth / Mathf.Max(1f, maxHealth);

        if (healthSlider != null)
        {
            healthSlider.maxValue = maxHealth;
            healthSlider.value = currentHealth;
        }

        if (healthFillImage != null)
        {
            healthFillImage.fillAmount = ratio;
        }
    }

    void Die()
    {
        isDead = true;
        Debug.Log($"<color=red>{gameObject.name} 陣亡！</color>");

        // 停用移動與投擲腳本，並讓角色倒下（旋轉90度）或隱藏
        var moveScript = GetComponent<CharacterMovement2D>();
        if (moveScript != null) moveScript.enabled = false;

        var throwScript = GetComponent<BombThrower>();
        if (throwScript != null) throwScript.enabled = false;

        // 簡單倒地效果（若之後有做死亡動畫可改用 anim.SetTrigger("Die")）
        transform.rotation = Quaternion.Euler(0f, 0f, 90f);
    }
}