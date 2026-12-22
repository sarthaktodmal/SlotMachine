using UnityEngine;
using UnityEngine.InputSystem;

public class ReelController : MonoBehaviour
{
    [Header("Reel Positions")]
    [SerializeField] private SpriteRenderer top;
    [SerializeField] private SpriteRenderer middle;
    [SerializeField] private SpriteRenderer bottom;

    [Header("Available Symbols")]
    [SerializeField] private Sprite[] symbols;

    [Header("Spin Settings")]
    [SerializeField] private float spinInterval = 0.1f;

    private int firstSymbolIndex;
    private float timer;
    private bool isSpinning;

    private void Start()
    {
        if (symbols == null || symbols.Length < 3)
        {
            Debug.LogError("Reel needs at least 3 symbols.");
            enabled = false;
            return;
        }

        SetSymbols();
    }

    private void Update()
    {
        // Check input before returning so Space can toggle both ways
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            if (isSpinning)
                StopSpin();
            else
                StartSpin();
        }

        if (!isSpinning)
            return;

        timer += Time.deltaTime;

        if (timer >= spinInterval)
        {
            timer = 0f;
            firstSymbolIndex = (firstSymbolIndex + 1) % symbols.Length;
            SetSymbols();
        }
    }

    private void SetSymbols()
    {
        top.sprite = symbols[(firstSymbolIndex + 2) % symbols.Length];
        middle.sprite = symbols[(firstSymbolIndex + 1) % symbols.Length];
        bottom.sprite = symbols[firstSymbolIndex];
    }

    public void StartSpin()
    {
        Debug.Log("Started");
        isSpinning = true;
        timer = 0f;
    }

    public void StopSpin()
    {
        Debug.Log("Stopped");
        isSpinning = false;
    }
}