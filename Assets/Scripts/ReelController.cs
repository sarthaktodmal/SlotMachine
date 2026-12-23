using System;
using System.Collections;
using System.Security.Cryptography;
using UnityEngine;

public class ReelController : MonoBehaviour
{
    [Header("Reel Positions")]
    [SerializeField] private SpriteRenderer top;
    [SerializeField] private SpriteRenderer middle;
    [SerializeField] private SpriteRenderer bottom;

    [Header("Available Symbols")]
    [SerializeField] private Sprite[] symbols;

    [Header("Spin Settings")]
    [SerializeField] private float frameDelay = 0.06f;

    public int SymbolCount => symbols != null ? symbols.Length : 0;

    private int currentMiddleIndex;

    private void Awake()
    {
        if (symbols == null || symbols.Length < 3)
        {
            Debug.LogError($"{name}: Reel needs at least 3 symbols.", this);
            enabled = false;
            return;
        }

        ApplyAroundMiddle(0);
    }

    public void Spin(int targetIndex, float duration, Action onDone)
    {
        if (!enabled || symbols == null || symbols.Length < 3)
        {
            onDone?.Invoke();
            return;
        }

        StopAllCoroutines();
        StartCoroutine(SpinRoutine(targetIndex, duration, onDone));
    }

    private IEnumerator SpinRoutine(int targetIndex, float duration, Action onDone)
    {
        float elapsed = 0f;
        int len = symbols.Length;

        while (elapsed < duration)
        {
            int randomIndex = RandomNumberGenerator.GetInt32(len);
            ApplyAroundMiddle(randomIndex);

            elapsed += frameDelay;
            yield return new WaitForSeconds(frameDelay);
        }

        int wrappedTarget = ((targetIndex % len) + len) % len;
        ApplyAroundMiddle(wrappedTarget);

        onDone?.Invoke();
    }

    private void ApplyAroundMiddle(int midIndex)
    {
        if (top == null || middle == null || bottom == null)
            return;

        int len = symbols.Length;
        currentMiddleIndex = ((midIndex % len) + len) % len;

        top.sprite = symbols[(currentMiddleIndex + 1) % len];
        middle.sprite = symbols[currentMiddleIndex];
        bottom.sprite = symbols[(currentMiddleIndex - 1 + len) % len];
    }
}