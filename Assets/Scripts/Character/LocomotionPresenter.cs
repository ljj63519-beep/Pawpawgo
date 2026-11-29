using HutongGames.PlayMaker;
using Sirenix.OdinInspector;
using UnityEngine;

namespace PawPawGo.Character
{
    [InfoBox("只把水平速度和行走阈值写进 PlayMaker。Idle 和 Walk 的切换由 Locomotion 状态机完成。")]
    public sealed class LocomotionPresenter : MonoBehaviour
    {
        [Sirenix.OdinInspector.Title("运动状态机")]
        [LabelText("PlayMaker")]
        [UnityEngine.Tooltip("状态机名称应为 Locomotion，并带有 Speed 与 WalkThreshold 两个浮点变量。")]
        [SerializeField, Required]
        PlayMakerFSM locomotionFsm;

        [LabelText("数值")]
        [SerializeField, Required, AssetsOnly]
        CharacterStats stats;

        FsmFloat speedVar;
        FsmFloat thresholdVar;
        bool missingVariableLogged;

        public void Present(float planarSpeed)
        {
            if (locomotionFsm == null)
                return;

            if (speedVar == null || thresholdVar == null)
                CacheVariables();

            if (speedVar != null)
                speedVar.Value = planarSpeed;
            if (thresholdVar != null && stats != null)
                thresholdVar.Value = stats.WalkThreshold;
        }

        void CacheVariables()
        {
            speedVar = locomotionFsm.FsmVariables.GetFsmFloat(LocomotionVariables.Speed);
            thresholdVar = locomotionFsm.FsmVariables.GetFsmFloat(LocomotionVariables.WalkThreshold);
            if ((speedVar == null || thresholdVar == null) && !missingVariableLogged)
            {
                missingVariableLogged = true;
                Debug.LogError(
                    $"运动状态机缺少变量 {LocomotionVariables.Speed} 或 {LocomotionVariables.WalkThreshold}。",
                    this);
            }
        }
    }
}
