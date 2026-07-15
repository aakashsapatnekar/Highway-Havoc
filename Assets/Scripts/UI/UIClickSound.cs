using HighwayHavoc.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HighwayHavoc.UI
{
    /// <summary>
    /// Plays the shared button-click sound on any UI element it sits on.
    /// The scene builder adds one to every button it creates, so every screen
    /// clicks consistently without a single manual wire (Feature 009).
    /// </summary>
    public class UIClickSound : MonoBehaviour, IPointerClickHandler
    {
        public void OnPointerClick(PointerEventData eventData)
        {
            AudioManager.Play(Sfx.ButtonClick);
        }
    }
}
