using Sirenix.OdinInspector;
using UnityEngine;

namespace PawPawGo.Items
{
    public sealed class PickupItem : MonoBehaviour, IPickup
    {
        [Title("物品")]
        [LabelText("配置")]
        [SerializeField, Required, AssetsOnly]
        PickupItemDefinition definition;

        [LabelText("碰撞")]
        [SerializeField, Required]
        Collider bodyCollider;

        [LabelText("描边")]
        [SerializeField]
        PickupHighlight highlight;

        public bool CanPick => State == PickupItemState.OnGround;
        public PickupItemState State { get; private set; } = PickupItemState.OnGround;
        public PickupItemDefinition Definition => definition;

        public void SetSelected(bool selected)
        {
            if (State != PickupItemState.OnGround)
                selected = false;

            if (highlight != null)
                highlight.SetHighlighted(selected);
        }

        public void PickUp(Transform socket)
        {
            if (!CanPick || socket == null)
                return;

            SetSelected(false);
            State = PickupItemState.Held;
            if (bodyCollider != null)
                bodyCollider.enabled = false;

            transform.SetParent(socket, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        public void Drop(Vector3 position, Quaternion rotation)
        {
            if (State != PickupItemState.Held)
                return;

            State = PickupItemState.OnGround;
            transform.SetParent(null, true);
            transform.SetPositionAndRotation(position, rotation);
            if (bodyCollider != null)
                bodyCollider.enabled = true;
        }

        public void PlaceInCart(Transform anchor)
        {
            if (anchor == null || State == PickupItemState.InCart)
                return;

            SetSelected(false);
            State = PickupItemState.InCart;
            if (bodyCollider != null)
                bodyCollider.enabled = false;

            transform.SetParent(anchor, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }
    }
}
