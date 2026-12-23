using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.InputSystem;

public class SlotMachine : MonoBehaviour
{
    [Header("Reels")]
    [SerializeField] private ReelController[] reels;
    [SerializeField] private float[] stopDurations = { 0.8f, 1.2f, 1.6f };

    [Header("Handle")]
    [SerializeField] private Animator handleAnimator;
    [SerializeField] private string pullStateName = "HandlePull";

    [Header("Economy")]
    [SerializeField] private int credits = 1000;
    [SerializeField] private int bet = 10;
    [SerializeField] private int[] multipliers = { 2, 3, 5, 10 };

    private int[] results;
    private int remainingReels;

    private void Update()
    {
        if (Keyboard.current?.spaceKey.wasPressedThisFrame == true)
            Spin();
    }

    public void Spin()
    {
        if (remainingReels > 0 || credits < bet || reels.Length == 0)
            return;

        credits -= bet;
        remainingReels = reels.Length;
        results = new int[reels.Length];

        if (handleAnimator != null && !string.IsNullOrEmpty(pullStateName))
            handleAnimator.Play(pullStateName, 0, 0f);

        for (int i = 0; i < reels.Length; i++)
        {
            int index = i;
            results[index] = RandomNumberGenerator.GetInt32(reels[index].SymbolCount);
            float duration = index < stopDurations.Length ? stopDurations[index] : 0.8f + index * 0.4f;

            reels[index].Spin(results[index], duration, () => OnReelStopped(index));
        }
    }

    private void OnReelStopped(int reelIndex)
    {
        remainingReels--;
        if (remainingReels > 0)
            return;

        int first = results[0];
        for (int i = 1; i < results.Length; i++)
        {
            if (results[i] != first)
            {
                Debug.Log($"NO WIN | Credits: {credits}");
                return;
            }
        }

        int mult = first < multipliers.Length ? multipliers[first] : 2;
        int payout = bet * mult;
        credits += payout;
        Debug.Log($"WIN +{payout} | Credits: {credits}");
    }
}