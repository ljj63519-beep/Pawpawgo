using Sirenix.OdinInspector;
using UnityEngine;

namespace PawPawGo.Items
{
    public sealed class PickupHighlight : MonoBehaviour
    {
        public const uint DefaultLayerMask = 1u << 8;

        [Title("描边")]
        [LabelText("渲染层")]
        [Tooltip("选中时加到 Renderer 上的渲染层。需要和 Soft Outline 设置里的渲染层一致。")]
        [SerializeField]
        uint highlightLayerMask = DefaultLayerMask;

        [LabelText("渲染器")]
        [Tooltip("留空时使用自身和子物体上的渲染器。")]
        [SerializeField]
        Renderer[] renderers;

        uint[] baseMasks;
        bool highlighted;

        void Awake()
        {
            if (renderers == null || renderers.Length == 0)
                renderers = GetComponentsInChildren<Renderer>(true);

            baseMasks = new uint[renderers.Length];
            for (var i = 0; i < renderers.Length; i++)
                baseMasks[i] = renderers[i] != null ? renderers[i].renderingLayerMask : 0u;
        }

        public void SetHighlighted(bool selected)
        {
            if (highlighted == selected || renderers == null)
                return;

            highlighted = selected;
            for (var i = 0; i < renderers.Length; i++)
            {
                var renderer = renderers[i];
                if (renderer == null)
                    continue;

                var mask = baseMasks != null && i < baseMasks.Length ? baseMasks[i] : renderer.renderingLayerMask;
                renderer.renderingLayerMask = selected ? mask | highlightLayerMask : mask & ~highlightLayerMask;
            }
        }

        void OnDisable()
        {
            if (highlighted)
                SetHighlighted(false);
        }
    }
}
