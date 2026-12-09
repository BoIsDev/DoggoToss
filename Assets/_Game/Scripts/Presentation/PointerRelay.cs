using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DoggoToss.Presentation
{
    /// <summary>Forwards pointer enter/exit/down/up to callbacks (shop cards: hover and long-press info, M7c).</summary>
    public sealed class PointerRelay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public Action Enter, Exit, Down, Up;
        public void OnPointerEnter(PointerEventData e) => Enter?.Invoke();
        public void OnPointerExit(PointerEventData e) => Exit?.Invoke();
        public void OnPointerDown(PointerEventData e) => Down?.Invoke();
        public void OnPointerUp(PointerEventData e) => Up?.Invoke();
    }
}
