using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CharacterMana : MonoBehaviour
{
    [Header("能量 (Mana) 成長與數值設定")]
    [InspectorName("開場初始能量上限")]
    public int startingMaxMana = 3;      // 開場第一回合的能量上限（3 點）

    [InspectorName("最終能量上限天花板")]
    public int absoluteMaxMana = 15;     // 能量上限的最終天花板（最多成長到 15 點）

    [InspectorName("每回合上限增加量")]
    public int maxManaGrowthPerTurn = 3; // 每次輪到自己回合時，能量上限增加 3 點

    [InspectorName("每回合是否直接補滿能量")]
    public bool refillFullOnTurn = true; // 打勾：每回合直接補滿到新的上限

    [InspectorName("每回合固定回復點數（未勾補滿時）")]
    public int manaPerTurn = 3;

    [Header("即時狀態檢視（執行時自動更新）")]
    [InspectorName("目前能量上限")]
    public int currentMaxMana;

    [InspectorName("目前剩餘能量")]
    public int currentMana;

    [Header("能量條 UI 連結")]
    [InspectorName("能量條 Slider")]
    public Slider manaSlider;

    [InspectorName("舊版數字文字 (Text)")]
    public Text manaText;

    [InspectorName("新版數字文字 (TMP)")]
    public TMP_Text manaTMP;

    void Start()
    {
        currentMaxMana = Mathf.Clamp(startingMaxMana, 1, absoluteMaxMana);
        currentMana = currentMaxMana;
        UpdateManaUI();
    }

    // 每次輪到自己回合開始時，由 TurnManager 自動呼叫
    public void GainTurnMana()
    {
        // 1. 先讓最大能量上限隨回合數成長（每次 +3，不超過天花板 15 點）
        currentMaxMana = Mathf.Clamp(currentMaxMana + maxManaGrowthPerTurn, 1, absoluteMaxMana);

        // 2. 回復當前回合能量
        if (refillFullOnTurn)
        {
            currentMana = currentMaxMana;
        }
        else
        {
            currentMana = Mathf.Clamp(currentMana + manaPerTurn, 0, currentMaxMana);
        }

        UpdateManaUI();
        Debug.Log($"<color=cyan>{gameObject.name} 回合開始！能量上限成長為 {currentMaxMana}，目前能量 {currentMana}/{currentMaxMana}</color>");
    }

    public bool HasEnoughMana(int cost)
    {
        return currentMana >= cost;
    }

    public bool SpendMana(int cost)
    {
        if (currentMana < cost) return false;

        currentMana -= cost;
        UpdateManaUI();
        return true;
    }

    public void UpdateManaUI()
    {
        if (manaSlider != null)
        {
            manaSlider.maxValue = currentMaxMana;
            manaSlider.value = currentMana;
        }

        string textStr = $"{currentMana} / {currentMaxMana}";
        if (manaText != null) manaText.text = textStr;
        if (manaTMP != null) manaTMP.text = textStr;
    }
}