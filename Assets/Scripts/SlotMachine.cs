using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Handles the slot machine spin cycle, weighted RNG outcomes, economy, payouts, and HUD updates.
/// </summary>
public class SlotMachine : MonoBehaviour
{
    private const string GameOverMessage = "GAME OVER\nPRESS R TO RESTART";

    [Header("Reels")]
    [SerializeField] private ReelController[] reels;
    [SerializeField] private float[] stopDurations = { 1.0f, 1.5f, 2.0f };

    [Header("Handle (Optional)")]
    [SerializeField] private Animator handleAnimator;
    [SerializeField] private string pullStateName = "HandlePull";

    [Header("Economy")]
    [SerializeField] private int credits = 1000;
    [SerializeField] private int bet = 10;
    [SerializeField] private int minBet = 10;
    [SerializeField] private int maxBet = 100;
    [SerializeField] private int betStep = 10;

    [Tooltip("Payout multiplier matching the exact index order of each reel's symbols array.")]
    [SerializeField] private int[] multipliers = { 2, 4, 6, 10 };

    [Header("Odds (Weighted Outcome Table)")]
    [Tooltip("Win weight for each symbol index (matches multipliers order). Default gives 31% hit rate, 90% RTP.")]
    [SerializeField] private int[] winWeights = { 22, 6, 2, 1 };
    [SerializeField] private int loseWeight = 69;

    [Header("HUD")]
    [SerializeField] private TMP_Text creditsText;
    [SerializeField] private TMP_Text betText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Button spinButton;
    [SerializeField] private Button betMinusButton;
    [SerializeField] private Button betPlusButton;

    public bool IsSpinning => remainingReels > 0;
    private bool IsGameOver => credits < minBet;

    private int startingCredits;
    private int[] results;
    private int remainingReels;

    private void Awake()
    {
        startingCredits = credits;
    }

    private void OnEnable()
    {
        if (spinButton != null)
            spinButton.onClick.AddListener(Spin);

        if (betMinusButton != null)
            betMinusButton.onClick.AddListener(DecreaseBet);

        if (betPlusButton != null)
            betPlusButton.onClick.AddListener(IncreaseBet);
    }

    private void OnDisable()
    {
        if (spinButton != null)
            spinButton.onClick.RemoveListener(Spin);

        if (betMinusButton != null)
            betMinusButton.onClick.RemoveListener(DecreaseBet);

        if (betPlusButton != null)
            betPlusButton.onClick.RemoveListener(IncreaseBet);
    }

    private void Start()
    {
        bet = Mathf.Clamp(bet, minBet, maxBet);
        RefreshUI(IsGameOver ? GameOverMessage : "PRESS SPIN OR SPACE");
    }

    private void Update()
    {
        if (IsGameOver && Keyboard.current?.rKey.wasPressedThisFrame == true)
        {
            RestartGame();
            return;
        }

        if (Keyboard.current?.spaceKey.wasPressedThisFrame == true)
            Spin();
    }

    public void Spin()
    {
        ClearSelection();

        if (IsSpinning || !AreReelsValid())
            return;

        if (IsGameOver)
        {
            RefreshUI(GameOverMessage);
            return;
        }

        if (credits < bet)
        {
            RefreshUI("INSUFFICIENT CREDITS - LOWER BET");
            Debug.LogWarning($"Insufficient credits ({credits}) for bet ({bet}).");
            return;
        }

        credits -= bet;
        remainingReels = reels.Length;
        results = GenerateOutcome();

        if (handleAnimator != null && !string.IsNullOrEmpty(pullStateName))
            handleAnimator.Play(pullStateName, 0, 0f);

        RefreshUI("SPINNING...");

        for (int i = 0; i < reels.Length; i++)
        {
            float duration = i < stopDurations.Length
                ? stopDurations[i]
                : 1.0f + i * 0.5f;

            reels[i].Spin(results[i], duration, OnReelStopped);
        }
    }

    public void IncreaseBet()
    {
        ClearSelection();

        if (IsSpinning || IsGameOver)
            return;

        bet = Mathf.Clamp(bet + betStep, minBet, maxBet);
        RefreshUI();
    }

    public void DecreaseBet()
    {
        ClearSelection();

        if (IsSpinning || IsGameOver)
            return;

        bet = Mathf.Clamp(bet - betStep, minBet, maxBet);
        RefreshUI();
    }

    private void RestartGame()
    {
        credits = startingCredits;
        bet = Mathf.Clamp(minBet, minBet, maxBet);
        RefreshUI("PRESS SPIN OR SPACE");
    }

    /// <summary>
    /// Rolls a weighted cryptographic outcome: either a 3-of-a-kind win bucket
    /// or a random non-matching losing combination.
    /// </summary>
    private int[] GenerateOutcome()
    {
        int[] outcome = new int[reels.Length];

        int minSymbols = reels[0].SymbolCount;
        for (int i = 1; i < reels.Length; i++)
            minSymbols = Mathf.Min(minSymbols, reels[i].SymbolCount);

        int totalWinWeight = 0;
        for (int i = 0; i < minSymbols; i++)
            totalWinWeight += GetWinWeight(i);

        int totalWeight = Mathf.Max(0, loseWeight) + totalWinWeight;

        // Fallback to uniform random if all weights are zero.
        if (totalWeight <= 0)
        {
            for (int i = 0; i < outcome.Length; i++)
                outcome[i] = SlotRng.NextInt(reels[i].SymbolCount);
            return outcome;
        }

        int roll = SlotRng.NextInt(totalWeight);
        int cumulative = 0;

        for (int i = 0; i < minSymbols; i++)
        {
            cumulative += GetWinWeight(i);
            if (roll < cumulative)
            {
                for (int r = 0; r < outcome.Length; r++)
                    outcome[r] = i;
                return outcome;
            }
        }

        // Losing spin: roll randomly, shifting the last reel only if all accidentally match.
        for (int i = 0; i < outcome.Length; i++)
            outcome[i] = SlotRng.NextInt(reels[i].SymbolCount);

        bool allMatch = true;
        for (int i = 1; i < outcome.Length; i++)
        {
            if (outcome[i] != outcome[0])
            {
                allMatch = false;
                break;
            }
        }

        if (allMatch)
        {
            int last = outcome.Length - 1;
            int count = reels[last].SymbolCount;
            int offset = 1 + SlotRng.NextInt(count - 1);
            outcome[last] = (outcome[0] + offset) % count;
        }

        return outcome;
    }

    private int GetWinWeight(int symbolIndex)
    {
        return winWeights != null && symbolIndex < winWeights.Length
            ? Mathf.Max(0, winWeights[symbolIndex])
            : 0;
    }

    private void OnReelStopped()
    {
        remainingReels--;
        if (remainingReels > 0)
            return;

        EvaluateResult();
    }

    private void EvaluateResult()
    {
        int first = results[0];
        for (int i = 1; i < results.Length; i++)
        {
            if (results[i] != first)
            {
                string message = IsGameOver ? GameOverMessage : "BETTER LUCK NEXT TIME";
                RefreshUI(message);
                Debug.Log($"{message.Replace('\n', ' ')} | Credits: {credits}");
                return;
            }
        }

        int mult = first < multipliers.Length ? multipliers[first] : 2;
        int payout = bet * mult;
        credits += payout;

        RefreshUI($"WON +{payout}");
        Debug.Log($"WON +{payout} (x{mult}) | Credits: {credits}");
    }

    private bool AreReelsValid()
    {
        if (reels == null || reels.Length == 0)
        {
            Debug.LogError("SlotMachine: No reels assigned.", this);
            return false;
        }

        for (int i = 0; i < reels.Length; i++)
        {
            if (reels[i] == null || reels[i].SymbolCount < 3)
            {
                Debug.LogError($"SlotMachine: Reel {i} is missing or has fewer than 3 symbols.", this);
                return false;
            }
        }

        return true;
    }

    private void RefreshUI(string statusMessage = null)
    {
        if (creditsText != null)
            creditsText.text = $"CREDITS: {credits}";

        if (betText != null)
            betText.text = bet.ToString();

        if (statusText != null && statusMessage != null)
            statusText.text = statusMessage;

        if (spinButton != null)
            spinButton.interactable = !IsSpinning && !IsGameOver && credits >= bet;

        if (betMinusButton != null)
            betMinusButton.interactable = !IsSpinning && !IsGameOver && bet > minBet;

        if (betPlusButton != null)
            betPlusButton.interactable = !IsSpinning && !IsGameOver && bet < maxBet;
    }

    private static void ClearSelection()
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }
}