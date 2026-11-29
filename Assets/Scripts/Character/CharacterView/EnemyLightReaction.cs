using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;

[TypeInfoBox("EnemyLightReaction:照射到的物体对Player玩家的反应")]
public class EnemyLightReaction : MonoBehaviour
{   
    [Header("手电筒引用")]
    [Tooltip("如果留空，脚本会自动在场景中寻找挂载 DynamicFlashlightBeam 的玩家")]
    [SerializeField] private DynamicFlashlightBeam flashlightBeam;

    [Header("检测点设置，避免只检测脚底被地板阻挡")]
    [Tooltip("检测偏移量（默认检测敌人中心，避免只检测脚底被地板阻挡）")]
    [SerializeField] private Vector3 detectionOffset = new Vector3(0, 1f, 0);

    [Header("状态回调事件 (可以在 Inspector 绑定方法)")]
    public UnityEvent OnLitEnter;   // 刚被光照到的一瞬间触发
    public UnityEvent OnLitStay;    // 被光线持续照射时每帧触发
    public UnityEvent OnLitExit;    // 离开光线范围的一瞬间触发

    [Header("调试信息（只读）")]
    [SerializeField] private bool isIlluminated = false;
    public bool IsIlluminated => isIlluminated;

    private void Start()
    {
        if (flashlightBeam == null)
        {
            flashlightBeam = FindFirstObjectByType<DynamicFlashlightBeam>();
            if (flashlightBeam == null)
            {
                Debug.LogWarning($"[{gameObject.name}] 场景中未找到 DynamicFlashlightBeam 组件！");
            }
        }
    }

    private void Update()
    {
        if (flashlightBeam == null) return;

        Vector3 targetPoint = transform.position + detectionOffset;

        bool currentlyLit = flashlightBeam.IsInLightArea(targetPoint, checkObstacles: true);

        // 1. 从“没照到”变为“刚照到”
        if (currentlyLit && !isIlluminated)
        {
            isIlluminated = true;
            OnEnterLight();
            OnLitEnter?.Invoke();
        }
        // 2. 从“照到”变为“离开光线”
        else if (!currentlyLit && isIlluminated)
        {
            isIlluminated = false;
            OnExitLight();
            OnLitExit?.Invoke();
        }

        // 3. 持续在光照中（每帧跑）
        if (isIlluminated)
        {
            OnStayInLight();
            OnLitStay?.Invoke();
        }
    }

    private void OnEnterLight()
    {
        Debug.Log($"---> [进入] {gameObject.name} 被手电筒照到了！");
    }

    private void OnStayInLight()
    {
        // 如果需要持续效果（如每帧扣血），取消下面这行注释：
        // Debug.Log($"===> [持续] {gameObject.name} 正在被照射中...");
    }

    private void OnExitLight()
    {
        Debug.Log($"<--- [离开] {gameObject.name} 离开了手电筒范围！");
    }

    private void OnDrawGizmosSelected()//照射判定提示
    {
        Gizmos.color = isIlluminated ? Color.yellow : Color.gray;
        Gizmos.DrawWireSphere(transform.position + detectionOffset, 0.3f);
    }
}