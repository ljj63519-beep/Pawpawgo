using UnityEngine;



[ExecuteAlways]

[RequireComponent(typeof(Camera))]

public class FOVMaskProvider : MonoBehaviour

{

    [Header("FOV 遮罩摄像机")]
    [SerializeField] private Camera fovCamera;
    [Header("FOV RenderTexture")]
    [SerializeField] private RenderTexture fovRT;
    [Header("调试Renderer，拖入渲染材质debug测试是否照到2")]
    [SerializeField] private Renderer debugGrassRenderer;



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

        if (fovCamera == null)

            fovCamera = GetComponent<Camera>();



        if (fovCamera == null)

            return;



        if (fovRT == null)

            fovRT = fovCamera.targetTexture;



        if (fovRT == null)

        {

            Debug.LogError(

                "FOVMaskProvider: 请绑定 RT_FOVMask。",

                this

            );

            return;

        }



        if (fovCamera.targetTexture != fovRT)

            fovCamera.targetTexture = fovRT;



        fovCamera.aspect =

            (float)fovRT.width / fovRT.height;

    }



    private void LateUpdate()

    {

        UpdateShaderParameters();

    }



    private void UpdateShaderParameters()

    {

        if (fovCamera == null || fovRT == null)

            return;



        if (!fovRT.IsCreated())

            fovRT.Create();



        Shader.SetGlobalTexture(FOVMapID, fovRT);



        Matrix4x4 gpuProjection =

            GL.GetGPUProjectionMatrix(

                fovCamera.projectionMatrix,

                true

            );



        Matrix4x4 clipToUV = Matrix4x4.identity;



        clipToUV.m00 = 0.5f;

        clipToUV.m03 = 0.5f;



        clipToUV.m11 = 0.5f;

        clipToUV.m13 = 0.5f;



        Matrix4x4 worldToUV =

            clipToUV *

            gpuProjection *

            fovCamera.worldToCameraMatrix;



        Shader.SetGlobalMatrix(

            FOVWorldToUVID,

            worldToUV

        );

    }



    private Vector2 GetShaderUV(Vector3 worldPosition)

    {

        Matrix4x4 gpuProjection =

            GL.GetGPUProjectionMatrix(

                fovCamera.projectionMatrix,

                true

            );



        Matrix4x4 clipToUV = Matrix4x4.identity;



        clipToUV.m00 = 0.5f;

        clipToUV.m03 = 0.5f;



        clipToUV.m11 = 0.5f;

        clipToUV.m13 = 0.5f;



        Matrix4x4 worldToUV =

            clipToUV *

            gpuProjection *

            fovCamera.worldToCameraMatrix;



        Vector4 p = worldToUV *

            new Vector4(

                worldPosition.x,

                worldPosition.y,

                worldPosition.z,

                1f

            );



        if (Mathf.Abs(p.w) < 0.00001f)

            return new Vector2(-1f, -1f);



        return new Vector2(

            p.x / p.w,

            p.y / p.w

        );

    }



    [ContextMenu("Debug FOV Mask Texture")]

    private void DebugFOVMaskTexture()

    {

        if (fovCamera == null || fovRT == null)

        {

            Debug.LogError(

                "请先绑定 FOV Camera 和 RT_FOVMask。",

                this

            );

            return;

        }



        if (!fovRT.IsCreated())

        {

            Debug.LogError(

                "RT_FOVMask 尚未创建。",

                this

            );

            return;

        }



        if (debugGrassRenderer == null)

        {

            Debug.LogError(

                "请将草地的 Mesh Renderer 拖入 Debug Grass Renderer。",

                this

            );

            return;

        }



        Vector3 grassPosition =

            debugGrassRenderer.bounds.center;



        Vector3 viewport =

            fovCamera.WorldToViewportPoint(grassPosition);



        Vector2 shaderUV = GetShaderUV(grassPosition);



        Vector2 flippedUV = new Vector2(

            shaderUV.x,

            1f - shaderUV.y

        );



        RenderTexture previousRT = RenderTexture.active;

        Texture2D readableTexture = null;



        try

        {

            RenderTexture.active = fovRT;



            readableTexture = new Texture2D(

                fovRT.width,

                fovRT.height,

                TextureFormat.RGBA32,

                false,

                true

            );



            readableTexture.ReadPixels(

                new Rect(

                    0,

                    0,

                    fovRT.width,

                    fovRT.height

                ),

                0,

                0,

                false

            );



            readableTexture.Apply(

                false,

                false

            );



            // 获取两个候选 UV 的采样值。

            Color colorNormal =

                SampleAtUV(readableTexture, shaderUV);



            Color colorFlipped =

                SampleAtUV(readableTexture, flippedUV);



            // 扫描整张纹理，检查是否存在有效白色区域。

            Color[] pixels = readableTexture.GetPixels();



            int whitePixelCount = 0;

            float maxRed = 0f;



            int minX = fovRT.width;

            int minY = fovRT.height;

            int maxX = -1;

            int maxY = -1;



            for (int y = 0; y < fovRT.height; y++)

            {

                for (int x = 0; x < fovRT.width; x++)

                {

                    Color c = pixels[y * fovRT.width + x];



                    maxRed = Mathf.Max(maxRed, c.r);



                    if (c.r > 0.5f)

                    {

                        whitePixelCount++;



                        minX = Mathf.Min(minX, x);

                        minY = Mathf.Min(minY, y);



                        maxX = Mathf.Max(maxX, x);

                        maxY = Mathf.Max(maxY, y);

                    }

                }

            }



            float whitePercentage =

                100f * whitePixelCount /

                Mathf.Max(1, pixels.Length);



            string whiteBounds = whitePixelCount > 0

                ? $"({minX}, {minY}) - ({maxX}, {maxY})"

                : "无白色区域";



            Debug.Log(

                "[FOV MASK DIAGNOSTICS]\n" +

                $"RT 尺寸: {fovRT.width} x {fovRT.height}\n" +

                $"最大红色通道值: {maxRed:F3}\n" +

                $"白色像素数量 (R > 0.5): {whitePixelCount}\n" +

                $"白色像素比例: {whitePercentage:F2}%\n" +

                $"白色区域像素范围: {whiteBounds}\n\n" +

                $"草地世界坐标: {grassPosition}\n" +

                $"Camera Viewport: {viewport}\n" +

                $"Shader UV: {shaderUV}\n" +

                $"翻转 UV: {flippedUV}\n" +

                $"当前 UV 采样 RGBA: {colorNormal}\n" +

                $"翻转 UV 采样 RGBA: {colorFlipped}",

                this

            );

        }

        catch (System.Exception e)

        {

            Debug.LogError(

                "读取 RT_FOVMask 失败：" + e.Message,

                this

            );

        }

        finally

        {

            RenderTexture.active = previousRT;



            if (readableTexture != null)

            {

                if (Application.isPlaying)

                    Destroy(readableTexture);

                else

                    DestroyImmediate(readableTexture);

            }

        }

    }



    private Color SampleAtUV(

        Texture2D texture,

        Vector2 uv)

    {

        if (

            uv.x < 0f || uv.x > 1f ||

            uv.y < 0f || uv.y > 1f

        )

        {

            return Color.magenta;

        }



        int x = Mathf.Clamp(

            Mathf.FloorToInt(uv.x * texture.width),

            0,

            texture.width - 1

        );



        int y = Mathf.Clamp(

            Mathf.FloorToInt(uv.y * texture.height),

            0,

            texture.height - 1

        );



        return texture.GetPixel(x, y);

    }

}