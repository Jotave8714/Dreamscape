using UnityEngine;

namespace Dreamscape.Cutscenes
{
    /// <summary>Objeto que se solta e sobe devagar, girando — os livros começando a sonhar.</summary>
    public sealed class DreamFloat : MonoBehaviour
    {
        [SerializeField] float rise = 1.6f;
        [SerializeField] float seconds = 7f;
        [SerializeField] Vector3 spin = new Vector3(20f, 45f, 10f);
        Vector3 start;
        float t;

        void OnEnable() { start = transform.position; t = 0f; }

        public void Evaluate(float time)
        {
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time / seconds));
            transform.position = start + Vector3.up * (rise * k) + new Vector3(Mathf.Sin(time * 1.3f), 0f, Mathf.Cos(time * 1.1f)) * 0.08f * k;
            transform.rotation = Quaternion.Euler(spin * (time * k * 0.3f));
        }

        void Update() { t += Time.deltaTime; Evaluate(t); }
    }
}
