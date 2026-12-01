using Dreamscape.Characters;
using UnityEngine;

namespace Dreamscape.Dream
{
    /// <summary>Gravidade da fase inteira (ex.: espaço): aplica a escala no jogador ao começar.</summary>
    public sealed class SceneGravity : MonoBehaviour
    {
        [SerializeField, Range(0.1f, 1f)] float scale = 0.6f;

        public void Configure(float value) => scale = value;

        void Start()
        {
            var input = FindAnyObjectByType<PlayerInputController>();
            if (input != null && input.TryGetComponent(out CharacterMotor motor)) motor.SetGravityScale(scale);
        }
    }
}
