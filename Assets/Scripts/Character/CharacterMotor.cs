using Sirenix.OdinInspector;
using UnityEngine;

namespace PawPawGo.Character
{
    [InfoBox("重力、贴地和转身速度来自角色数值。控制器放在会移动的根物体上。")]
    public sealed class CharacterMotor : MonoBehaviour
    {
        [Title("位移")]
        [LabelText("角色控制器")]
        [Tooltip("要移动和转向的根物体上的控制器。")]
        [SerializeField, Required]
        CharacterController controller;

        [LabelText("数值")]
        [SerializeField, Required, AssetsOnly]
        CharacterStats stats;

        Vector3 desiredVelocity;
        float verticalVelocity;
        bool missingStatsLogged;

        public float PlanarSpeed { get; private set; }

        public void SetDesiredVelocity(Vector3 velocity)
        {
            velocity.y = 0f;
            desiredVelocity = velocity;
        }

        public void Apply(float deltaTime)
        {
            if (controller == null || stats == null)
            {
                if (stats == null && !missingStatsLogged)
                {
                    missingStatsLogged = true;
                    Debug.LogError("电机没有角色数值。", this);
                }

                desiredVelocity = Vector3.zero;
                return;
            }

            var planar = Vector3.ProjectOnPlane(desiredVelocity, Vector3.up);
            var body = controller.transform;

            if (controller.isGrounded && verticalVelocity < 0f)
                verticalVelocity = stats.GroundStickSpeed;
            else
                verticalVelocity += stats.Gravity * deltaTime;

            var motion = planar;
            motion.y = verticalVelocity;
            controller.Move(motion * deltaTime);

            var actual = controller.velocity;
            PlanarSpeed = new Vector3(actual.x, 0f, actual.z).magnitude;

            if (planar.sqrMagnitude > 0.0001f)
            {
                var facing = Quaternion.LookRotation(planar, Vector3.up);
                body.rotation = Quaternion.RotateTowards(body.rotation, facing, stats.TurnSpeed * deltaTime);
            }

            desiredVelocity = Vector3.zero;
        }
    }
}
