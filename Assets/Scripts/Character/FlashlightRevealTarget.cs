
using UnityEngine;

public class FlashlightRevealTarget : MonoBehaviour
{
    [Header("显形设置")]
    [Tooltip("可选：指定物品的检测点。不设置时使用 Collider 中心")]
    [SerializeField] private Transform aimPoint;
    [Header("显形边缘")]
    [SerializeField, Range(0f, 5f)]
    private float edgePaddingDegrees = 1f;

    private Renderer[] targetRenderers;
    private bool[] originalRendererStates;
    private Collider[] targetColliders;

    private bool isRevealed;

    private void Awake()
    {
        // 获取当前物品及其所有子物体的 Renderer
        targetRenderers = GetComponentsInChildren<Renderer>(true);

        // 保存 Renderer 原本的启用状态
        originalRendererStates = new bool[targetRenderers.Length];

        for (int i = 0; i < targetRenderers.Length; i++)
        {
            originalRendererStates[i] = targetRenderers[i].enabled;

            // 开始游戏时隐藏模型
            targetRenderers[i].enabled = false;
        }

        // 保存 Collider，但不禁用它们
        targetColliders = GetComponentsInChildren<Collider>(true);

        isRevealed = false;
    }

    /// <summary>
    /// 获取用于检测光束的目标位置
    /// </summary>
    public Vector3 GetAimPoint()
    {
        // 如果手动指定了检测点，就优先使用
        if (aimPoint != null)
        {
            return aimPoint.position;
        }

        // 默认使用第一个有效 Collider 的中心
        foreach (Collider col in targetColliders)
        {
            if (col != null && col.enabled)
            {
                return col.bounds.center;
            }
        }

        // 如果物品没有 Collider，则使用自身位置
        return transform.position;
    }

    /// <summary>
    /// 判断射线击中的 Collider 是否属于当前物品
    /// </summary>
    public bool ContainsCollider(Collider other)
    {
        if (other == null)
        {
            return false;
        }

        return other.transform == transform ||
               other.transform.IsChildOf(transform);
    }

    /// <summary>
    /// 设置物品显隐状态
    /// </summary>
    public void SetRevealed(bool revealed)
    {
        if (isRevealed == revealed)
        {
            return;
        }

        isRevealed = revealed;

        for (int i = 0; i < targetRenderers.Length; i++)
        {
            if (targetRenderers[i] != null)
            {
                // 显形时恢复 Renderer 原本的状态
                targetRenderers[i].enabled =
                    revealed && originalRendererStates[i];
            }
        }
    }
}

