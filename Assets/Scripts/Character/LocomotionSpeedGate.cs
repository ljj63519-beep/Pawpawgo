using HutongGames.PlayMaker;
using UnityEngine;

namespace PawPawGo.Character
{
    [ActionCategory("PawPawGo")]
    [HutongGames.PlayMaker.Tooltip("根据速度离开当前状态。Idle 勾选「高于阈值时离开」并指向 Walk；Walk 取消勾选并指向 Idle。")]
    public sealed class LocomotionSpeedGate : FsmStateAction
    {
        [RequiredField]
        [UIHint(UIHint.Variable)]
        [HutongGames.PlayMaker.Tooltip("水平速度，由角色运动呈现每帧写入。")]
        public FsmFloat speed;

        [HutongGames.PlayMaker.Tooltip("高于该值视为行走。")]
        public FsmFloat walkThreshold;

        [HutongGames.PlayMaker.Tooltip("勾选后，速度高于阈值就离开。取消勾选时，速度低于或等于阈值就离开。")]
        public bool leaveWhenAbove = true;

        [HutongGames.PlayMaker.Tooltip("离开当前状态时发送的事件。")]
        public FsmEvent leaveEvent;

        public override void Reset()
        {
            speed = new FsmFloat { UseVariable = true };
            walkThreshold = 0.1f;
            leaveWhenAbove = true;
            leaveEvent = null;
        }

        public override void OnEnter()
        {
            Check();
        }

        public override void OnUpdate()
        {
            Check();
        }

        void Check()
        {
            if (speed == null || speed.IsNone || FsmEvent.IsNullOrEmpty(leaveEvent))
                return;

            var above = speed.Value > walkThreshold.Value;
            if (above == leaveWhenAbove)
                Fsm.Event(leaveEvent);
        }
    }
}
