using UnityEngine;

namespace MemoryCrumbs.Puzzles
{
    /// <summary>
    /// Something the camera zooms in on (code lock, music box, photo wall...).
    /// PuzzleFocus moves the camera to FocusPoint, then calls OnFocusEnter.
    /// </summary>
    public interface IFocusable
    {
        /// <summary>Where the camera should be (position + rotation) while focused.</summary>
        Transform FocusPoint { get; }

        /// <summary>Controls shown at the bottom of the screen while focused.</summary>
        string FocusHint { get; }

        void OnFocusEnter(PuzzleFocus focus);

        void OnFocusExit();
    }
}