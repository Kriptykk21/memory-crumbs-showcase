using System.Collections;
using TMPro;
using UnityEngine;

namespace MemoryCrumbs.UI
{
    /// <summary>
    /// Displays GameMessages on screen for a few seconds, then fades them out.
    /// Put this on the Canvas.
    /// </summary>
    public class MessageUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private float displayTime = 2.5f;
        [SerializeField] private float fadeTime = 0.5f;

        private Coroutine routine;

        private void OnEnable()
        {
            GameMessages.MessageShown += Show;
            messageText.alpha = 0f;
        }

        private void OnDisable()
        {
            GameMessages.MessageShown -= Show;
        }

        private void Show(string message)
        {
            if (routine != null)
            {
                StopCoroutine(routine);
            }

            routine = StartCoroutine(ShowRoutine(message));
        }

        private IEnumerator ShowRoutine(string message)
        {
            messageText.text = message;
            messageText.alpha = 1f;

            yield return new WaitForSeconds(displayTime);

            float elapsed = 0f;
            while (elapsed < fadeTime)
            {
                elapsed += Time.deltaTime;
                messageText.alpha = 1f - elapsed / fadeTime;
                yield return null;
            }

            messageText.alpha = 0f;
            routine = null;
        }
    }
}