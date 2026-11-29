namespace PawPawGo.Items
{
    public enum PickupItemState
    {
        OnGround,
        Held,
        InCart
    }

    public interface IPickup
    {
        bool CanPick { get; }
        PickupItemState State { get; }
        void SetSelected(bool selected);
        void PickUp(UnityEngine.Transform socket);
        void Drop(UnityEngine.Vector3 position, UnityEngine.Quaternion rotation);
        void PlaceInCart(UnityEngine.Transform anchor);
    }
}
