using Sirenix.OdinInspector;
using UnityEngine;

namespace PawPawGo.Character
{
    public sealed class CharacterVitals : MonoBehaviour
    {
        [Title("生命")]
        [LabelText("数值")]
        [SerializeField, Required, AssetsOnly]
        CharacterStats stats;

        public float Current { get; private set; }
        public bool IsAlive => Current > 0f;

        void Awake()
        {
            Current = stats != null ? stats.MaxHealth : 0f;
        }
    }
}
