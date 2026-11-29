using Sirenix.OdinInspector;
using UnityEngine;

namespace PawPawGo.Character
{
    [InfoBox("每帧顺序：采样输入，执行能力，电机位移，再把速度写入 PlayMaker。")]
    public sealed class CharacterDriver : MonoBehaviour
    {
        [Title("循环")]
        [LabelText("输入")]
        [SerializeField, Required]
        PlayerInputReader input;

        [LabelText("能力")]
        [SerializeField, Required]
        AbilityController abilities;

        [LabelText("电机")]
        [SerializeField, Required]
        CharacterMotor motor;

        [LabelText("运动呈现")]
        [SerializeField, Required]
        LocomotionPresenter locomotion;

        void Update()
        {
            var intent = input.Sample();
            abilities.Tick(intent, Time.deltaTime);
            motor.Apply(Time.deltaTime);
            locomotion.Present(motor.PlanarSpeed);
        }
    }
}
