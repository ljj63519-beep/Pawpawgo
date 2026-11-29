using Sirenix.OdinInspector;
using System.Collections.Generic;
using UnityEngine;

[TypeInfoBox("AutoApplyFOVShader:材质替换FlashlightRevealURP，能自动兼容其他美术材质")]
public class AutoApplyFOVShader : MonoBehaviour
{
    [Header("视野裁切 Shader 的名称,记得将物体Layer转换为item")]
    public string fovShaderName = "Custom/FlashlightRevealURP";

    [Header("显影控制")]
    [Tooltip("【系统总开关】物体会受光照裁切影响")]
    public bool enableCutout = true;
    [Tooltip("【反转】不勾选=光照到显示；勾选=光照到消失")]
    public bool invertMask = false;
    [Range(0f, 1f)]
    [Tooltip("【裁切阈值】光影边缘 多亮才算被照到")]
    public float cutoffThreshold = 0.1f;

    // 缓存生成的实例化材质，避免 Update 每帧产生内存垃圾
    private List<Material> instancedMaterials = new List<Material>();

    void Start()
    {
        Shader fovShader = Shader.Find(fovShaderName);
        if (fovShader == null) return;

        Renderer[] renderers = GetComponentsInChildren<Renderer>();

        foreach (Renderer r in renderers)
        {
            Material[] mats = r.materials;

            for (int i = 0; i < mats.Length; i++)
            {
                Material originalMat = mats[i];
                Material newMat = new Material(fovShader);

                newMat.CopyPropertiesFromMaterial(originalMat);

                // 贴图与颜色映射兼容
                Texture mainTexture = null;
                Color mainColor = Color.white;

                if (originalMat.HasProperty("_BaseMap")) mainTexture = originalMat.GetTexture("_BaseMap");
                else if (originalMat.HasProperty("_MainTex")) mainTexture = originalMat.GetTexture("_MainTex");

                if (mainTexture != null) newMat.SetTexture("_MainTex", mainTexture);

                if (originalMat.HasProperty("_BaseColor")) mainColor = originalMat.GetColor("_BaseColor");
                else if (originalMat.HasProperty("_Color")) mainColor = originalMat.GetColor("_Color");

                newMat.SetColor("_BaseColor", mainColor);

                mats[i] = newMat;
                instancedMaterials.Add(newMat); // 存入缓存列表
            }
            r.materials = mats;
        }

        SyncMaterialProperties(); // 初始化时强制同步一次
    }

    void Update()
    {
        // 游戏运行时，只要面板上的勾选状态改变，立即同步给所有替换后的材质
        SyncMaterialProperties();
    }

    private void SyncMaterialProperties()
    {
        foreach (Material mat in instancedMaterials)
        {
            if (mat != null)
            {
                mat.SetFloat("_AlphaCutout", enableCutout ? 1f : 0f);
                mat.SetFloat("_InvertMask", invertMask ? 1f : 0f);
                mat.SetFloat("_Cutoff", cutoffThreshold);
            }
        }
    }
}