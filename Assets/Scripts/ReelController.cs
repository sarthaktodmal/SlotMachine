using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// Controls a single UI reel using 5 recycled Image slots inside a RectMask2D viewport:
/// slot 0 (+2) hidden top, slots 1..3 visible (+1, 0, -1), slot 4 (-2) hidden bottom.
public class ReelController : MonoBehaviour
{
    private const int SlotCount = 5;
    private const int CenterSlot = 2;

    [Header("Reel Slots")]
    [SerializeField] private Image[] slots = new Image[SlotCount];

    [Header("Available Symbols")]
    [SerializeField] private Sprite[] symbols;

    [Header("Layout")]
    [Tooltip("Vertical distance between adjacent symbols. (Height / 3)")]
    [SerializeField] private float symbolSpacing = 120f;

    [Header("Spin Feel")]
    [SerializeField] private float spinsPerSecond = 2f;
    [SerializeField] private int minFullSpins = 2;
    [SerializeField, Range(0f, 0.35f)] private float overshootSymbols = 0.18f;
    [SerializeField] private float settleDuration = 0.12f;
    [SerializeField] private bool randomizeStart = true;

    public int SymbolCount => symbols != null ? symbols.Length : 0;
    public bool IsSpinning => spinCoroutine != null;

    private RectTransform[] slotRects;
    private Coroutine spinCoroutine;
    private int currentMiddleIndex;
    private int lastBaseIndex = int.MinValue;

    private void Awake()
    {
        if (!ValidateSetup())
        {
            enabled = false;
            return;
        }

        // Force centered anchors/pivots
        slotRects = new RectTransform[SlotCount];
        for (int i = 0; i < SlotCount; i++)
        {
            RectTransform rt = slots[i].rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            slotRects[i] = rt;
        }

        currentMiddleIndex = randomizeStart ? SlotRng.NextInt(symbols.Length) : 0;
        RenderAtPosition(currentMiddleIndex);
    }

    public void Spin(int targetIndex, float duration, Action onDone)
    {
        if (!enabled || !isActiveAndEnabled)
        {
            onDone?.Invoke();
            return;
        }

        if (spinCoroutine != null)
            StopCoroutine(spinCoroutine);

        spinCoroutine = StartCoroutine(SpinRoutine(targetIndex, duration, onDone));
    }

    private IEnumerator SpinRoutine(int targetIndex, float duration, Action onDone)
    {
        int len = symbols.Length;
        int wrappedTarget = WrapIndex(targetIndex, len);
        int currentIdx = WrapIndex(currentMiddleIndex, len);

        // Compute forward step count so we always spin cleanly downward to the exact target.
        int delta = (wrappedTarget - currentIdx + len) % len;
        if (delta == 0)
            delta = len;

        int fullSpins = Mathf.Max(minFullSpins, Mathf.RoundToInt(duration * spinsPerSecond));
        float startPos = currentIdx;
        float endPos = startPos + (fullSpins * len) + delta;
        float overshootPos = endPos + overshootSymbols;

        // Phase 1: fast start, smooth deceleration to a small overshoot past the target.
        float spinTime = Mathf.Max(0.1f, duration);
        float elapsed = 0f;
        while (elapsed < spinTime)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / spinTime);
            float inv = 1f - t;
            float eased = 1f - inv * inv * inv; // EaseOutCubic
            RenderAtPosition(Mathf.LerpUnclamped(startPos, overshootPos, eased));
            yield return null;
        }

        // Phase 2: mechanical settle back onto the exact target symbol.
        if (overshootSymbols > 0f && settleDuration > 0f)
        {
            float settleElapsed = 0f;
            while (settleElapsed < settleDuration)
            {
                settleElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(settleElapsed / settleDuration);
                float inv = 1f - t;
                float eased = 1f - inv * inv; // EaseOutQuad
                RenderAtPosition(Mathf.LerpUnclamped(overshootPos, endPos, eased));
                yield return null;
            }
        }

        // Reset to wrapped index so float values never drift over long play sessions.
        currentMiddleIndex = wrappedTarget;
        RenderAtPosition(currentMiddleIndex);
        spinCoroutine = null;
        onDone?.Invoke();
    }

    private void RenderAtPosition(float position)
    {
        int baseIndex = Mathf.FloorToInt(position);
        float frac = position - baseIndex;

        // Only reassign sprites when crossing a whole-symbol boundary (avoids per-frame overhead).
        if (baseIndex != lastBaseIndex)
        {
            lastBaseIndex = baseIndex;
            int len = symbols.Length;
            for (int i = 0; i < SlotCount; i++)
            {
                int offsetFromCenter = CenterSlot - i; // +2, +1, 0, -1, -2
                int symbolIdx = WrapIndex(baseIndex + offsetFromCenter, len);
                slots[i].sprite = symbols[symbolIdx];
            }
        }

        // Move every slot smoothly downward as frac grows from 0 to 1.
        for (int i = 0; i < SlotCount; i++)
        {
            int offsetFromCenter = CenterSlot - i;
            float y = (offsetFromCenter - frac) * symbolSpacing;
            slotRects[i].anchoredPosition = new Vector2(0f, y);
        }
    }

    private bool ValidateSetup()
    {
        if (symbols == null || symbols.Length < 3)
        {
            Debug.LogError($"{name}: Reel needs at least 3 symbols.", this);
            return false;
        }

        if (slots == null || slots.Length != SlotCount)
        {
            Debug.LogError($"{name}: Assign exactly {SlotCount} UI Image slots (Slot_0 to Slot_4).", this);
            return false;
        }

        for (int i = 0; i < SlotCount; i++)
        {
            if (slots[i] == null)
            {
                Debug.LogError($"{name}: Slot index {i} is not assigned.", this);
                return false;
            }
        }

        return true;
    }

    private static int WrapIndex(int index, int length)
    {
        return ((index % length) + length) % length;
    }
}