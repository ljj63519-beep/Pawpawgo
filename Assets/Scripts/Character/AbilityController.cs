using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace PawPawGo.Character
{
    [InfoBox("按列表顺序执行能力。当前有移动和拾取。新能力做成组件后拖进列表即可。")]
    public sealed class AbilityController : MonoBehaviour
    {
        [Title("引用")]
        [LabelText("数值")]
        [SerializeField, Required, AssetsOnly]
        CharacterStats stats;

        [LabelText("电机")]
        [SerializeField, Required]
        CharacterMotor motor;

        [LabelText("生命")]
        [SerializeField, Required]
        CharacterVitals vitals;

        [Title("能力")]
        [LabelText("能力组件")]
        [Tooltip("从上到下执行。每个组件都要实现能力接口。")]
        [SerializeField, Required]
        List<MonoBehaviour> abilityComponents = new();

        readonly List<IAbility> abilities = new();
        CharacterContext context;

        void Awake()
        {
            context = new CharacterContext(motor, stats, vitals);
            abilities.Clear();
            for (var i = 0; i < abilityComponents.Count; i++)
            {
                var component = abilityComponents[i];
                if (component is IAbility ability)
                {
                    abilities.Add(ability);
                    continue;
                }

                Debug.LogError($"能力列表第 {i + 1} 项没有实现 IAbility。", component != null ? component : this);
            }
        }

        public void Tick(in CharacterIntent intent, float deltaTime)
        {
            if (context == null || context.Motor == null)
                return;

            for (var i = 0; i < abilities.Count; i++)
            {
                if (abilities[i] is Behaviour behaviour && !behaviour.isActiveAndEnabled)
                    continue;

                abilities[i].Tick(context, intent, deltaTime);
            }
        }
    }
}
