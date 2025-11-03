using UnityEngine;

public static class X402Logger
{
    public static void Log(string message)
    {
        Debug.Log($"[X402] {message}");
    }

    public static void LogWarning(string message)
    {
        Debug.LogWarning($"[X402] {message}");
    }

    public static void LogError(string message)
    {
        Debug.LogError($"[X402] {message}");
    }
}