using UnityEngine;

[DefaultExecutionOrder(1000)]
[RequireComponent(typeof(DynamicFlashlightBeam))]
public class FlashlightShaderController : MonoBehaviour
{
    [Header("光束引用")]
    [SerializeField] private DynamicFlashlightBeam beam;

    [Tooltip("实际决定光束起点和朝向的 Transform")]
    [SerializeField] private Transform lightOrigin;

    // Shader 全局参数 ID
    private static readonly int FlashlightPositionID = Shader.PropertyToID("_FlashlightPosition");
    private static readonly int FlashlightDirectionID = Shader.PropertyToID("_FlashlightDirection");
    private static readonly int FlashlightMaxDistanceID = Shader.PropertyToID("_FlashlightMaxDistance");
    private static readonly int FlashlightCosHalfAngleID = Shader.PropertyToID("_FlashlightCosHalfAngle");
    private static readonly int FlashlightInnerRadiusID = Shader.PropertyToID("_FlashlightInnerRadius");

    private void Awake()
    {
        if (beam == null)
        {
            beam = GetComponent<DynamicFlashlightBeam>();
        }

        if (lightOrigin == null && beam != null)
        {
            lightOrigin = beam.transform;
        }
    }

    private void LateUpdate()
    {
        if (beam == null || lightOrigin == null) return;

        Vector3 position = lightOrigin.position;
        Vector3 direction = lightOrigin.forward.normalized;

        // 1. 手电筒/玩家中心世界坐标
        Shader.SetGlobalVector(FlashlightPositionID, new Vector4(position.x, position.y, position.z, 1f));

        // 2. 手电筒朝向（单位向量）
        Shader.SetGlobalVector(FlashlightDirectionID, new Vector4(direction.x, direction.y, direction.z, 0f));

        // 3. 前方扇形手电筒最大射程
        Shader.SetGlobalFloat(FlashlightMaxDistanceID, beam.MaxDistance);

        // 4. 前方扇形张角半角的余弦值 cos(angle / 2)
        float cosHalfAngle = Mathf.Cos(beam.SpotAngle * 0.5f * Mathf.Deg2Rad);
        Shader.SetGlobalFloat(FlashlightCosHalfAngleID, cosHalfAngle);

        // 5. 脚下 360 度近身感知圆圈半径
        Shader.SetGlobalFloat(FlashlightInnerRadiusID, beam.InnerRadius);
    }

    /// <summary>
    /// 【新增封装】：提供给外部脚本调用的代码检测方法
    /// </summary>
    public bool IsTargetInLight(Vector3 targetPosition)
    {
        if (beam == null) return false;
        return beam.IsInLightArea(targetPosition);
    }

    private void OnDisable()
    {
        Shader.SetGlobalFloat(FlashlightMaxDistanceID, 0f);
        Shader.SetGlobalFloat(FlashlightInnerRadiusID, 0f);
    }
}