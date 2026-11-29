using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PawPawGo.Character
{
    public sealed class PlayerInputReader : MonoBehaviour
    {
        [Title("输入")]
        [LabelText("输入资源")]
        [Tooltip("使用其中的移动动作。键鼠和手柄绑定都在这份资源里。")]
        [SerializeField, Required, AssetsOnly]
        InputActionAsset actions;

        [LabelText("动作表")]
        [SerializeField]
        string actionMap = "Player";

        [LabelText("移动动作")]
        [SerializeField]
        string moveAction = "Move";

        [LabelText("拾取动作")]
        [SerializeField]
        string pickupAction = "Pickup";

        [LabelText("放下动作")]
        [SerializeField]
        string dropAction = "Drop";

        [Title("朝向")]
        [LabelText("朝向来源")]
        [Tooltip("通常是跟随相机。用它的水平朝向把摇杆换成世界方向。留空时相对于世界坐标。")]
        [InfoBox("未指定朝向来源。移动会相对于世界坐标，而不是相机。", InfoMessageType.Warning, nameof(MissingYawSource))]
        [SerializeField]
        Transform yawSource;

        InputAction move;
        InputAction pickup;
        InputAction drop;
        bool missingActionLogged;

        bool MissingYawSource => yawSource == null;

        void Awake()
        {
            if (actions == null)
                return;

            move = actions.FindAction($"{actionMap}/{moveAction}", false);
            pickup = actions.FindAction($"{actionMap}/{pickupAction}", false);
            drop = actions.FindAction($"{actionMap}/{dropAction}", false);
            if ((move == null || pickup == null || drop == null) && !missingActionLogged)
            {
                missingActionLogged = true;
                Debug.LogError($"输入资源里缺少 {actionMap}/{moveAction}、{pickupAction} 或 {dropAction}。", this);
            }
        }

        void OnEnable()
        {
            move?.Enable();
            pickup?.Enable();
            drop?.Enable();
        }

        void OnDisable()
        {
            move?.Disable();
            pickup?.Disable();
            drop?.Disable();
        }

        public CharacterIntent Sample()
        {
            var raw = move != null ? move.ReadValue<Vector2>() : Vector2.zero;
            if (raw.sqrMagnitude > 1f)
                raw.Normalize();

            var yaw = yawSource != null ? yawSource.eulerAngles.y : 0f;
            var world = Quaternion.Euler(0f, yaw, 0f) * new Vector3(raw.x, 0f, raw.y);
            if (world.sqrMagnitude > 1f)
                world.Normalize();

            return new CharacterIntent
            {
                MoveWorld = world,
                PickupPressed = pickup != null && pickup.WasPressedThisFrame(),
                DropPressed = drop != null && drop.WasPressedThisFrame()
            };
        }
    }
}
