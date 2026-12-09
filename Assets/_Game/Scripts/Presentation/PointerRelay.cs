using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace DoggoToss.Presentation
{
    /// <summary>
    /// Forwards pointer enter/exit/down/up to callbacks (shop cards: hover and long-press info, M7c). Enter/exit say
    /// whether the pointer is a finger: a touch "enters" on touch-down, which is not a hover.
    /// </summary>
    public sealed class PointerRelay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public Action<bool> Enter, Exit;
        public Action Down, Up;

        static bool IsTouch(PointerEventData e) =>
            e is ExtendedPointerEventData x && (x.pointerType == UIPointerType.Touch || x.pointerType == UIPointerType.Tracked);

        public void OnPointerEnter(PointerEventData e) => Enter?.Invoke(IsTouch(e));
        public void OnPointerExit(PointerEventData e) => Exit?.Invoke(IsTouch(e));
        public void OnPointerDown(PointerEventData e) => Down?.Invoke();
        public void OnPointerUp(PointerEventData e) => Up?.Invoke();
    }
}
