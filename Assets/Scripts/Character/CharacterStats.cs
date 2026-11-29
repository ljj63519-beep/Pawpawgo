using Sirenix.OdinInspector;
using UnityEngine;

namespace PawPawGo.Character
{
    [CreateAssetMenu(menuName = "PawPawGo/角色/角色数值", fileName = "CharacterStats")]
    [InfoBox("角色手感只改这份资源。组件上只保留引用。")]
    public sealed class CharacterStats : ScriptableObject
    {
        [Title("移动")]
        [LabelText("移动速度")]
        [Tooltip("水平移动速度。")]
        [SuffixLabel("米/秒", Overlay = true)]
        [SerializeField, MinValue(0f)]
        float moveSpeed = 5f;

        [LabelText("重力")]
        [Tooltip("负值表示向下。")]
        [SuffixLabel("米/秒²", Overlay = true)]
        [SerializeField]
        float gravity = -25f;

        [LabelText("贴地速度")]
        [Tooltip("着地且正在下落时，压向地面的速度。负值向下，用来保持贴地。")]
        [SuffixLabel("米/秒", Overlay = true)]
        [SerializeField]
        float groundStickSpeed = -2f;

        [LabelText("转身速度")]
        [SuffixLabel("度/秒", Overlay = true)]
        [SerializeField, MinValue(0f)]
        float turnSpeed = 720f;

        [Title("动画")]
        [LabelText("行走阈值")]
        [Tooltip("水平速度高于这个值时，运动状态机进入 Walk。")]
        [SuffixLabel("米/秒", Overlay = true)]
        [SerializeField, MinValue(0f)]
        float walkThreshold = 0.1f;

        [Title("相机")]
        [LabelText("跟随偏移")]
        [Tooltip("相对角色的世界坐标偏移。相机朝向这个偏移的反方向。")]
        [SerializeField]
        Vector3 cameraOffset = new(0f, 12f, -8f);

        [LabelText("跟随平滑")]
        [Tooltip("0 表示立刻跟上。")]
        [SuffixLabel("秒", Overlay = true)]
        [SerializeField, MinValue(0f)]
        float cameraSmoothTime = 0.12f;

        [Title("生命")]
        [LabelText("最大生命")]
        [Tooltip("生命上限。当前阶段没有受伤来源，角色生成时当前生命等于这个值。")]
        [SerializeField, MinValue(1f)]
        float maxHealth = 100f;

        [Title("拾取")]
        [LabelText("拾取半径")]
        [Tooltip("以角色为圆心，这个距离内的地上物品可以被选中。")]
        [SuffixLabel("米", Overlay = true)]
        [SerializeField, MinValue(0f)]
        float pickupRadius = 1.5f;

        [LabelText("放下距离")]
        [Tooltip("按下放下时，物品落到角色前方这么远的地面上。")]
        [SuffixLabel("米", Overlay = true)]
        [SerializeField, MinValue(0f)]
        float dropDistance = 1.2f;

        public float MoveSpeed => moveSpeed;
        public float Gravity => gravity;
        public float GroundStickSpeed => groundStickSpeed;
        public float TurnSpeed => turnSpeed;
        public float WalkThreshold => walkThreshold;
        public Vector3 CameraOffset => cameraOffset;
        public float CameraSmoothTime => cameraSmoothTime;
        public float MaxHealth => maxHealth;
        public float PickupRadius => pickupRadius;
        public float DropDistance => dropDistance;
    }
}
