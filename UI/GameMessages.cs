using System;
using UnityEngine;

namespace MemoryCrumbs.UI
{
    /// <summary>
    /// Show a short on-screen message from anywhere:
    /// GameMessages.Show("The door is stuck.");
    /// </summary>
    public static class GameMessages
    {
        public static event Action<string> MessageShown;

        public static void Show(string message)
        {
            if (string.IsNullOrEmpty(message)) return;

            Debug.Log($"[Message] {message}");
            MessageShown?.Invoke(message);
        }
    }
}