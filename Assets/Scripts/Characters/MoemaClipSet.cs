using UnityEngine;

namespace Dreamscape.Characters
{
    /// <summary>
    /// Clipes avulsos da biblioteca Quaternius (UAL) que a Moema usa por cima do controlador de animação dela:
    /// cair desmaiada, levantar e levar soco. O asset fica em Resources/MoemaClips para valer em todas as fases.
    /// </summary>
    [CreateAssetMenu(menuName = "Dreamscape/Clipes da Moema", fileName = "MoemaClips")]
    public sealed class MoemaClipSet : ScriptableObject
    {
        [Tooltip("Cair no chão desmaiada (UAL1 Death01).")]
        public AnimationClip faint;
        [Tooltip("Levantar do chão (UAL2 LayToIdle).")]
        public AnimationClip getUp;
        [Tooltip("Levar um soco (UAL1 Hit_Chest).")]
        public AnimationClip hit;
        [Tooltip("Os clipes foram gravados quase de costas: graus para girar o modelo enquanto eles tocam.")]
        public float facingOffset = 164f;

        static MoemaClipSet cached;

        public static MoemaClipSet Load()
        {
            if (cached == null)
                cached = Resources.Load<MoemaClipSet>("MoemaClips");
            return cached;
        }
    }
}
