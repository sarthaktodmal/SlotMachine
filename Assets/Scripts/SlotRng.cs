using System;
using System.Security.Cryptography;
using UnityEngine;

public static class SlotRng
{
    public static int NextInt(int exclusiveMax)
    {
        if (exclusiveMax <= 0)
            throw new ArgumentOutOfRangeException(nameof(exclusiveMax), "exclusiveMax must be > 0.");

        try
        {
            return RandomNumberGenerator.GetInt32(exclusiveMax);
        }
        catch (PlatformNotSupportedException)
        {
            // Defensive fallback for restricted WebGL/runtime profiles.
            return UnityEngine.Random.Range(0, exclusiveMax);
        }
    }
}