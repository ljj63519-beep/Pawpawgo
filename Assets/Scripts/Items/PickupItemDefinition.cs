using Sirenix.OdinInspector;
using UnityEngine;

namespace PawPawGo.Items
{
    [CreateAssetMenu(menuName = "PawPawGo/物品/拾取物", fileName = "PickupItemDefinition")]
    public sealed class PickupItemDefinition : ScriptableObject
    {
        [Title("物品")]
        [LabelText("价值")]
        [SerializeField, MinValue(0f)]
        float value = 1f;

        [LabelText("重量")]
        [Tooltip("当前只作为数据，不改变移动速度。")]
        [SuffixLabel("千克", Overlay = true)]
        [SerializeField, MinValue(0f)]
        float weight = 1f;

        public float Value => value;
        public float Weight => weight;
    }
}
