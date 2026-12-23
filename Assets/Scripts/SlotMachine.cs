using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// handle the slot machine spin cycle, RNG target selection, economy, payouts, and HUD updates.
public class SlotMachine : MonoBehaviour
{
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
    [SerializeField] private int[] multipliers = { 2, 3, 5, 10 };

    [Header("HUD")]
    [SerializeField] private TMP_Text creditsText;
    [SerializeField] private TMP_Text betText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Button spinButton;

    public bool IsSpinning => remainingReels > 0;

    private int[] results;
    private int remainingReels;

    private void Start()
    {
        bet = Mathf.Clamp(bet, minBet, maxBet);
        RefreshUI("PRESS SPIN OR SPACE");
    }

    private void Update()
    {
        if (Keyboard.current?.spaceKey.wasPressedThisFrame == true)
            Spin();
    }

    public void Spin()
    {
        if (IsSpinning || !AreReelsValid())
            return;

        if (credits < bet)
        {
            RefreshUI("INSUFFICIENT CREDITS");
            Debug.LogWarning($"Insufficient credits ({credits}) for bet ({bet}).");
            return;
        }

        credits -= bet;
        remainingReels = reels.Length;
        results = new int[reels.Length];

        if (handleAnimator != null && !string.IsNullOrEmpty(pullStateName))
            handleAnimator.Play(pullStateName, 0, 0f);

        RefreshUI("SPINNING...");

        for (int i = 0; i < reels.Length; i++)
        {
            int index = i;
            results[index] = SlotRng.NextInt(reels[index].SymbolCount);
            float duration = index < stopDurations.Length
                ? stopDurations[index]
                : 1.0f + index * 0.5f;

            reels[index].Spin(results[index], duration, OnReelStopped);
        }
    }

    public void IncreaseBet()
    {
        if (IsSpinning)
            return;

        bet = Mathf.Clamp(bet + betStep, minBet, maxBet);
        RefreshUI();
    }

    public void DecreaseBet()
    {
        if (IsSpinning)
            return;

        bet = Mathf.Clamp(bet - betStep, minBet, maxBet);
        RefreshUI();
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
                RefreshUI("NO WIN - TRY AGAIN");
                Debug.Log($"NO WIN | Credits: {credits}");
                return;
            }
        }

        int mult = first < multipliers.Length ? multipliers[first] : 2;
        int payout = bet * mult;
        credits += payout;

        RefreshUI($"WIN +{payout}!");
        Debug.Log($"WIN +{payout} (x{mult}) | Credits: {credits}");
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
            betText.text = $"BET: {bet}";

        if (statusText != null && statusMessage != null)
            statusText.text = statusMessage;

        if (spinButton != null)
            spinButton.interactable = !IsSpinning && credits >= bet;
    }
}