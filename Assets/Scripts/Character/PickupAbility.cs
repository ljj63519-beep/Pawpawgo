using PawPawGo.Items;
using Sirenix.OdinInspector;
using UnityEngine;

namespace PawPawGo.Character
{
    [InfoBox("走近地上的物品会选中最近的一件。F 拾取，E 放下。手里有东西时不再描边。")]
    public sealed class PickupAbility : MonoBehaviour, IAbility
    {
        const int HitCapacity = 16;

        [Title("拾取")]
        [LabelText("数值")]
        [SerializeField, Required, AssetsOnly]
        CharacterStats stats;

        [LabelText("头顶挂点")]
        [SerializeField, Required]
        Transform carrySocket;

        [LabelText("地面层")]
        [Tooltip("放下时用这些层寻找地面。")]
        [SerializeField]
        LayerMask groundMask = ~0;

        readonly Collider[] hits = new Collider[HitCapacity];
        IPickup current;
        IPickup held;

        public void Tick(CharacterContext context, in CharacterIntent intent, float deltaTime)
        {
            if (!isActiveAndEnabled || stats == null)
                return;

            if (held == null)
                UpdateSelection();
            else
                ClearSelection();

            if (intent.DropPressed)
                TryDrop();

            if (intent.PickupPressed)
                TryPickup();
        }

        void UpdateSelection()
        {
            var origin = transform.position;
            var count = Physics.OverlapSphereNonAlloc(origin, stats.PickupRadius, hits, ~0, QueryTriggerInteraction.Ignore);
            IPickup nearest = null;
            var nearestDistance = float.MaxValue;

            for (var i = 0; i < count; i++)
            {
                if (!TryGetPickup(hits[i], out var pickup) || !pickup.CanPick)
                    continue;

                var distance = (hits[i].transform.position - origin).sqrMagnitude;
                if (distance >= nearestDistance)
                    continue;

                nearestDistance = distance;
                nearest = pickup;
            }

            if (nearest == current)
                return;

            if (current != null)
                current.SetSelected(false);

            current = nearest;
            if (current != null)
                current.SetSelected(true);
        }

        void TryPickup()
        {
            if (held != null || current == null || !current.CanPick)
                return;

            var picked = current;
            current = null;
            picked.PickUp(carrySocket);
            held = picked;
        }

        void TryDrop()
        {
            if (held == null || held.State != PickupItemState.Held)
            {
                held = null;
                return;
            }

            var root = transform.root;
            var ahead = root.position + root.forward * stats.DropDistance;
            var position = ahead;
            var probe = ahead + Vector3.up * 2f;
            if (Physics.Raycast(probe, Vector3.down, out var hit, 5f, groundMask, QueryTriggerInteraction.Ignore))
                position = hit.point;

            held.Drop(position, Quaternion.Euler(0f, root.eulerAngles.y, 0f));
            held = null;
        }

        void ClearSelection()
        {
            if (current == null)
                return;

            current.SetSelected(false);
            current = null;
        }

        static bool TryGetPickup(Collider collider, out IPickup pickup)
        {
            pickup = null;
            if (collider == null)
                return false;

            var behaviours = collider.GetComponents<MonoBehaviour>();
            for (var i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] is IPickup found)
                {
                    pickup = found;
                    return true;
                }
            }

            return false;
        }
    }
}
