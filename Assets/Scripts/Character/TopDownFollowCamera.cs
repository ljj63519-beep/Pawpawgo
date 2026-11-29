using Sirenix.OdinInspector;
using UnityEngine;

namespace PawPawGo.Character
{
    [InfoBox("偏移和平滑在角色数值里。这里只指定跟谁。")]
    public sealed class TopDownFollowCamera : MonoBehaviour
    {
        [Title("跟随")]
        [LabelText("目标")]
        [SerializeField, Required]
        Transform target;

        [LabelText("数值")]
        [SerializeField, Required, AssetsOnly]
        CharacterStats stats;

        Vector3 velocity;
        bool snapped;

        void Start()
        {
            Snap();
        }

        void LateUpdate()
        {
            if (target == null || stats == null)
                return;

            var offset = stats.CameraOffset;
            var desired = target.position + offset;
            var smoothTime = stats.CameraSmoothTime;
            if (!snapped || smoothTime <= 0f)
                transform.position = desired;
            else
                transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);

            snapped = true;
            ApplyRotation(offset);
        }

        void Snap()
        {
            if (target == null || stats == null)
                return;

            transform.position = target.position + stats.CameraOffset;
            ApplyRotation(stats.CameraOffset);
            snapped = true;
        }

        void ApplyRotation(Vector3 offset)
        {
            var look = -offset;
            if (look.sqrMagnitude < 0.0001f)
                look = Vector3.forward;
            transform.rotation = Quaternion.LookRotation(look, Vector3.up);
        }
    }
}
