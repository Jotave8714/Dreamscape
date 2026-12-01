using UnityEngine;

namespace Dreamscape.Hazards
{
    /// <summary>
    /// Piso que cede depois que o jogador pisa (como o chão falso do DS-08), com um tremor de aviso.
    /// Recarregar a cena restaura o piso, então a tentativa seguinte é idêntica.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class CrumblingFloor : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] float delay = 0.8f;
        [SerializeField, Min(0.1f)] float fallSpeed = 12f;
        [SerializeField] float shake = 0.04f;
        [SerializeField] bool reactToAirbornePlayers;
        [Tooltip("Fração do comprimento (eixo Z local) a partir da qual pisar faz ceder. 0 = qualquer ponto.")]
        [SerializeField, Range(0f, 1f)] float triggerFraction;

        float stepTime = -1f;
        Vector3 rest;
        Collider solid;

        void Awake()
        {
            solid = GetComponent<Collider>();
            rest = transform.localPosition;
        }

        void Step(Component other)
        {
            if (stepTime >= 0f) return;
            var player = other.GetComponentInParent<Dreamscape.Characters.PlayerInputController>();
            if (player == null) return;
            // rampa longa: só cede quando o jogador já subiu boa parte dela
            if (triggerFraction > 0f && transform.InverseTransformPoint(player.transform.position).z + 0.5f < triggerFraction)
                return;
            stepTime = Time.time;
        }

        // O CharacterController não gera OnCollisionEnter. A primeira fase também detecta
        // quem salta por cima, para que o piso falso não sirva de apoio para um segundo salto comum.
        void FixedUpdate()
        {
            if (stepTime >= 0f)
                return;
            if (reactToAirbornePlayers && solid is BoxCollider box)
            {
                Vector3 size = Vector3.Scale(box.transform.lossyScale, box.size);
                size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
                Vector3 origin = box.transform.TransformPoint(box.center) + transform.up * (size.y * 0.5f + 1.60f);
                DetectPlayers(origin, new Vector3(size.x * 0.5f, 1.65f, size.z * 0.5f));
                return;
            }
            Bounds b = solid.bounds;
            DetectPlayers(new Vector3(b.center.x, b.max.y + 0.1f, b.center.z),
                new Vector3(b.extents.x * 0.9f, 0.15f, b.extents.z * 0.9f));
        }

        void DetectPlayers(Vector3 center, Vector3 half)
        {
            foreach (Collider c in Physics.OverlapBox(center, half, transform.rotation, ~0, QueryTriggerInteraction.Ignore))
                Step(c);
        }

        void Update()
        {
            if (stepTime < 0f)
                return;
            float elapsed = Time.time - stepTime;
            if (elapsed < delay)
            {
                transform.localPosition = rest + Random.insideUnitSphere * shake;
                return;
            }
            if (solid.enabled) Dreamscape.Audio.GameAudio.Play("desabar", transform.position, 0.8f);
            solid.enabled = false;
            transform.localPosition += Vector3.down * fallSpeed * Time.deltaTime;
            if (elapsed > delay + 3f)
                gameObject.SetActive(false);
        }
    }
}
