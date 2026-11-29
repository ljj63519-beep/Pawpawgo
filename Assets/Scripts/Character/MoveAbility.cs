using Sirenix.OdinInspector;
using UnityEngine;

namespace PawPawGo.Character
{
    [InfoBox("关闭本组件就会停掉移动。速度来自角色数值。")]
    public sealed class MoveAbility : MonoBehaviour, IAbility
    {
        public void Tick(CharacterContext context, in CharacterIntent intent, float deltaTime)
        {
            if (!isActiveAndEnabled || context.Stats == null || !context.Vitals.IsAlive)
            {
                context.Motor.SetDesiredVelocity(Vector3.zero);
                return;
            }

            context.Motor.SetDesiredVelocity(intent.MoveWorld * context.Stats.MoveSpeed);
        }
    }
}
