using UnityEngine;

/// <summary>
/// 将 FOV_RenderCamera 的 RenderTexture 和投影矩阵
/// 传递给 FlashlightRevealURP Shader。
/// 挂载到专门用于绘制 FOV 遮罩的 Camera 上。
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(Camera))]
public class FOVMaskBinder : MonoBehaviour
{
    [Header("FOV 遮罩摄像机")]
    [SerializeField] private Camera fovRenderCamera;

    [Header("遮罩 RenderTexture")]
    [SerializeField] private RenderTexture fovMaskTexture;

    [Header("自动设置摄像机 Target Texture")]
    [SerializeField] private bool assignTargetTexture = true;

    private static readonly int FOVMapID =
        Shader.PropertyToID("_FOV_Map");

    private static readonly int FOVWorldToUVID =
        Shader.PropertyToID("_FOV_WorldToUV");

    private void OnEnable()
    {
        Initialize();
        UpdateShaderParameters();
    }

    private void Initialize()
    {
        if (fovRenderCamera == null)
        {
            fovRenderCamera = GetComponent<Camera>();
        }

        if (fovRenderCamera == null)
        {
            Debug.LogError(
                "FOVMaskBinder: 没有找到 FOV Render Camera。",
                this
            );
            return;
        }

        if (fovMaskTexture == null)
        {
            fovMaskTexture = fovRenderCamera.targetTexture;
        }

        if (fovMaskTexture == null)
        {
            Debug.LogError(
                "FOVMaskBinder: 请分配一个 RenderTexture，" +
                "并将它用于 FOV 摄像机的 Target Texture。",
                this
            );
            return;
        }

        if (assignTargetTexture)
        {
            fovRenderCamera.targetTexture = fovMaskTexture;
        }
    }

    private void LateUpdate()
    {
        UpdateShaderParameters();
    }

    private void UpdateShaderParameters()
    {
        if (fovRenderCamera == null ||
            fovMaskTexture == null)
        {
            return;
        }

        // 1. 将遮罩纹理传给所有使用该全局属性的 Shader。
        Shader.SetGlobalTexture(
            FOVMapID,
            fovMaskTexture
        );

        // 2. 计算 FOV 摄像机的 GPU 投影矩阵。
        bool renderIntoTexture =
            fovRenderCamera.targetTexture != null;

        Matrix4x4 gpuProjection =
            GL.GetGPUProjectionMatrix(
                fovRenderCamera.projectionMatrix,
                renderIntoTexture
            );

        // 3. 世界坐标 -> 摄像机裁剪空间。
        Matrix4x4 worldToUV =
            gpuProjection *
            fovRenderCamera.worldToCameraMatrix;

        Shader.SetGlobalMatrix(
            FOVWorldToUVID,
            worldToUV
        );
    }
}