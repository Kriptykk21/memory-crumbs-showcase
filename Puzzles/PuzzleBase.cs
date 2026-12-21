using System;
using MemoryCrumbs.Progress;
using MemoryCrumbs.UI;
using UnityEngine;
using UnityEngine.Events;

namespace MemoryCrumbs.Puzzles
{
    /// <summary>
    /// Base class for every puzzle (code lock, music box, photo wall...).
    /// A puzzle only has to call Solve() — messages, events and the diary are handled here.
    /// </summary>
    public abstract class PuzzleBase : MonoBehaviour
    {
        [Header("Puzzle")]
        [Tooltip("Also used as the milestone id, e.g. \"code_lock_solved\". Empty = object name.")]
        [SerializeField] private string puzzleId;
        [SerializeField, TextArea] private string solvedMessage;
        [SerializeField] private UnityEvent onSolved;

        public string PuzzleId => string.IsNullOrEmpty(puzzleId) ? name : puzzleId;
        public bool IsSolved { get; private set; }

        /// <summary>For code that wants to react to this puzzle being solved.</summary>
        public event Action<PuzzleBase> Solved;

        protected void Solve()
        {
            if (IsSolved) return;

            IsSolved = true;
            GameMessages.Show(solvedMessage);
            OnSolved();
            onSolved?.Invoke();
            Solved?.Invoke(this);

            if (ProgressManager.Instance != null)
            {
                ProgressManager.Instance.Reach(PuzzleId);
            }
        }

        /// <summary>Override for puzzle-specific effects (e.g. play a melody, open a drawer).</summary>
        protected virtual void OnSolved() { }
    }
}