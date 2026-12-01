using Dreamscape.Characters;
using UnityEngine;

namespace Dreamscape.Dream
{
    /// <summary>
    /// Mostra um caminho por alguns segundos e apaga: as peças em <see cref="marks"/> acendem uma a uma quando o
    /// jogador entra no gatilho (e de novo a cada vez que voltar a ele), depois somem. Desafio de memória.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class MemoryReveal : MonoBehaviour
    {
        [SerializeField] GameObject[] marks = new GameObject[0];
        [SerializeField] float stepSeconds = 0.45f;
        [SerializeField] float holdSeconds = 2.5f;

        float startedAt = -100f;

        public void Configure(GameObject[] pieces, float step, float hold) { marks = pieces; stepSeconds = step; holdSeconds = hold; }

        void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
            foreach (var m in marks) if (m != null) m.SetActive(false);
        }

        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PlayerInputController>() == null) return;
            if (Time.time - startedAt < marks.Length * stepSeconds + holdSeconds) return;
            startedAt = Time.time;
            Dreamscape.Audio.GameAudio.Play("powerup", null, 0.4f, 0f);
        }

        void Update()
        {
            float t = Time.time - startedAt;
            float end = marks.Length * stepSeconds + holdSeconds;
            for (int i = 0; i < marks.Length; i++)
                if (marks[i] != null) marks[i].SetActive(t >= i * stepSeconds && t < end);
        }
    }
}
