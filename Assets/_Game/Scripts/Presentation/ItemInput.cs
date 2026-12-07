using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace DoggoToss.Presentation
{
    /// <summary>Forwards pointer events on an item's tiles to the DragController on the stage.</summary>
    public sealed class ItemInput : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        ItemView _view;
        DragController _drag;

        DragController Drag => _drag != null ? _drag : _drag = GetComponentInParent<DragController>();

        void Awake() => _view = GetComponent<ItemView>();

        public void OnBeginDrag(PointerEventData e) => Drag?.Begin(_view.Uid, e.pointerId, e.position);
        public void OnDrag(PointerEventData e) => Drag?.Move(e.pointerId, e.position);
        public void OnEndDrag(PointerEventData e) => Drag?.End(e.pointerId, e.position, WasCancelled(e));

        public void OnPointerClick(PointerEventData e)
        {
            if (!e.dragging) Drag?.Tap(_view.Uid);
        }

        /// <summary>
        /// The UI module reports an OS-cancelled touch as a normal release; read the touch phase to tell them apart.
        /// </summary>
        static bool WasCancelled(PointerEventData e)
        {
            if (!(e is ExtendedPointerEventData ext) || ext.pointerType != UIPointerType.Touch) return false;
            var screen = Touchscreen.current;
            if (screen == null) return false;
            foreach (var touch in screen.touches)
                if (touch.touchId.ReadValue() == ext.touchId)
                    return touch.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Canceled;
            return false;
        }
    }
}
