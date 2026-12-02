using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class TurnManager : MonoBehaviour
{
    public static TurnManager Instance;

    [Header("兩位角色物件")]
    public GameObject ggPlayer;
    public GameObject rrPlayer;

    [Header("回合時間設定")]
    public float turnDuration = 15f;       // 每回合最多幾秒
    public float postThrowWaitTime = 3.2f; // 能量用完或結束回合後，等幾秒讓炸彈爆炸才換人

    [Header("選配：畫面上方回合提示文字")]
    public Text turnStatusText;
    public TMP_Text turnStatusTMP;

    private bool isGGTurn = true;
    private float currentTurnTimer;
    private bool isSwitchingTurn = false;
    private bool isFirstTurn = true;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        StartTurn(true); // 遊戲開始先由 GG 行動
    }

    void Update()
    {
        if (isSwitchingTurn) return;

        currentTurnTimer -= Time.deltaTime;
        UpdateTurnUI();

        // 1. 回合時間到 -> 結束回合換人
        if (currentTurnTimer <= 0f)
        {
            EndCurrentTurnNow("時間到！");
            return;
        }

        // 2. 玩家主動按空白鍵 (Space) 保留剩餘能量並結束回合
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            EndCurrentTurnNow("主動結束回合！");
        }
    }

    void StartTurn(bool ggTurn)
    {
        isGGTurn = ggTurn;
        currentTurnTimer = turnDuration;
        isSwitchingTurn = false;

        GameObject activePlayer = isGGTurn ? ggPlayer : rrPlayer;

        // 非第一回合時，輪到該玩家自動回復並成長 Mana 上限
        if (!isFirstTurn && activePlayer != null)
        {
            var mana = activePlayer.GetComponent<CharacterMana>();
            if (mana != null) mana.GainTurnMana();
        }
        isFirstTurn = false;

        // 只切換丟炸彈權限（雙方移動與跳躍永遠自由不鎖）
        SetPlayerThrowActive(ggPlayer, isGGTurn);
        SetPlayerThrowActive(rrPlayer, !isGGTurn);
        UpdateTurnUI();
    }

    void SetPlayerThrowActive(GameObject player, bool canThrow)
    {
        if (player == null) return;

        var thrower = player.GetComponent<BombThrower>();
        if (thrower != null) thrower.SetTurnControl(canThrow);
    }

    // 每次丟出炸彈時由 BombThrower 呼叫
    public void OnBombThrown()
    {
        if (isSwitchingTurn) return;

        GameObject activePlayer = isGGTurn ? ggPlayer : rrPlayer;
        var thrower = activePlayer != null ? activePlayer.GetComponent<BombThrower>() : null;

        // 檢查該玩家剩餘能量是否還夠再丟一顆炸彈
        if (thrower != null && thrower.CanAffordBomb())
        {
            UpdateTurnUI();
        }
        else
        {
            EndCurrentTurnNow("能量耗盡！等待爆炸結算...");
        }
    }

    void EndCurrentTurnNow(string statusMsg)
    {
        if (isSwitchingTurn) return;
        isSwitchingTurn = true;

        SetPlayerThrowActive(ggPlayer, false);
        SetPlayerThrowActive(rrPlayer, false);

        if (turnStatusText != null) turnStatusText.text = statusMsg;
        if (turnStatusTMP != null) turnStatusTMP.text = statusMsg;

        StartCoroutine(SwitchTurnAfterDelay(postThrowWaitTime));
    }

    private IEnumerator SwitchTurnAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        StartTurn(!isGGTurn);
    }

    void UpdateTurnUI()
    {
        GameObject activePlayer = isGGTurn ? ggPlayer : rrPlayer;
        var mana = activePlayer != null ? activePlayer.GetComponent<CharacterMana>() : null;
        // 已更新為 currentMaxMana 對應動態成長的能量上限
        string manaInfo = mana != null ? $" | 能量 {mana.currentMana}/{mana.currentMaxMana}" : "";

        string playerName = isGGTurn ? "輪到 GG 丟炸彈" : "輪到 RR 丟炸彈";
        string msg = $"{playerName}{manaInfo}  ({Mathf.CeilToInt(currentTurnTimer)}秒 / 按Space結束回合)";

        if (turnStatusText != null) turnStatusText.text = msg;
        if (turnStatusTMP != null) turnStatusTMP.text = msg;
    }
}