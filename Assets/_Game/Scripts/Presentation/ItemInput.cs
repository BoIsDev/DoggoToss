using UnityEngine;
using UnityEngine.EventSystems;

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
        public void OnEndDrag(PointerEventData e) => Drag?.End(e.pointerId, e.position);

        public void OnPointerClick(PointerEventData e)
        {
            if (!e.dragging) Drag?.Tap(_view.Uid);
        }
    }
}
