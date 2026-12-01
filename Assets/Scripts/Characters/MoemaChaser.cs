using System.Collections.Generic;
using Dreamscape.Core;
using Dreamscape.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dreamscape.Characters
{
    /// <summary>
    /// Moema perseguidora: depois de um tempo de folga, aparece na entrada da fase e refaz exatamente o caminho
    /// do jogador (as pegadas dele, inclusive os pulos), um pouco mais devagar que a corrida e mais rápido que a
    /// caminhada. Se alcançar o jogador, a tela racha e a fase recomeça. Sem física própria: ela não cai nem trava.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MoemaChaser : MonoBehaviour
    {
        /// <summary>Os testes automáticos de percurso desligam a perseguição para medir só o movimento do jogador.</summary>
        public static bool SuppressedForTests;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => SuppressedForTests = false;

        [SerializeField] float graceSeconds = 5f;
        [SerializeField] float startSpeed = 2.7f;
        [SerializeField] float maxSpeed = 3.6f;
        [Tooltip("Quanto a velocidade sobe por segundo de perseguição.")]
        [SerializeField] float speedGain = 0.02f;
        [SerializeField] float catchDistance = 0.85f;
        [SerializeField] float footprintSpacing = 0.12f;

        // rastro: lista com índice de cabeça (as pegadas antes de "head" já foram percorridas)
        readonly List<Vector3> footprints = new List<Vector3>();
        int head;
        int Remaining => footprints.Count - head;
        Transform player;
        Animator animator;
        Vector3 lastFootprint;
        float elapsed;
        float speed;
        bool appeared;
        bool caught;
        Vector3 fullScale;

        public bool HasAppeared => appeared;
        public bool HasCaught => caught;
        public float Speed => speed;

        void Awake()
        {
            // o corpo dela é só visual aqui: quem move é este componente
            foreach (var b in GetComponents<MonoBehaviour>())
                if (b is MoemaCompanion || b is CharacterMotor)
                    b.enabled = false;
            if (TryGetComponent(out CharacterController controller)) controller.enabled = false;
            animator = GetComponentInChildren<Animator>();
            if (animator != null && animator.runtimeAnimatorController == null)
                animator.runtimeAnimatorController = Resources.Load<RuntimeAnimatorController>("MoemaAnimator");
            fullScale = transform.localScale;
            speed = startSpeed;
        }

        void Start()
        {
            var input = FindAnyObjectByType<PlayerInputController>();
            if (input == null || SuppressedForTests)
            {
                gameObject.SetActive(false);
                return;
            }
            player = input.transform;
            lastFootprint = player.position;
            footprints.Add(lastFootprint);
            transform.position = lastFootprint;
            transform.localScale = Vector3.one * 0.001f;
            SetVisible(false);
        }

        void Update()
        {
            if (SuppressedForTests)
            {
                gameObject.SetActive(false);
                return;
            }
            if (player == null || caught || GamePause.IsPaused || GameFlow.IsCrossingGate || PhaseRestart.InProgress)
                return;

            Record();
            elapsed += Time.deltaTime;
            if (!appeared)
            {
                if (elapsed < graceSeconds) return;
                appeared = true;
                SetVisible(true);
            }

            // aparece crescendo, como quem sai de um sonho
            transform.localScale = Vector3.Lerp(transform.localScale, fullScale, 1f - Mathf.Exp(-Time.deltaTime * 6f));
            speed = Mathf.Min(maxSpeed, speed + speedGain * Time.deltaTime);
            if (Time.time >= nextShortcutCheck)
            {
                nextShortcutCheck = Time.time + 0.2f;
                TakeShortcut();
            }
            // elástico: muito longe ela apressa o passo (até 1,6x); perto volta ao normal, abaixo da corrida do jogador
            Vector3 gap = player.position - transform.position;
            float far = Mathf.InverseLerp(10f, 25f, new Vector2(gap.x, gap.z).magnitude);
            Walk(speed * Mathf.Lerp(1f, 1.6f, far) * Time.deltaTime);

            Vector3 toPlayer = player.position - transform.position;
            if (new Vector2(toPlayer.x, toPlayer.z).magnitude < catchDistance && Mathf.Abs(toPlayer.y) < 1.3f)
                Catch();
        }

        float nextShortcutCheck;

        // não repete o caminho inteiro: se enxerga uma pegada mais recente (ou o próprio jogador) com chão
        // contínuo até lá, corta direto. Assim dar voltas não a deixa "presa" seguindo o rastro.
        void TakeShortcut()
        {
            if (Remaining < 2) return;
            // só as 400 pegadas mais recentes, sem copiar o rastro
            for (int i = footprints.Count - 1; i > head && i >= footprints.Count - 400; i--)
                if (Reachable(transform.position, footprints[i])) { head = i; break; }
            Compact();
        }

        bool Reachable(Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            float flat = new Vector2(delta.x, delta.z).magnitude;
            if (flat > 14f || Mathf.Abs(delta.y) > 0.6f) return false;
            Vector3 chestA = from + Vector3.up * 1.1f, chestB = to + Vector3.up * 1.1f;
            if (Physics.Linecast(chestA, chestB, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore) &&
                hit.transform.GetComponentInParent<PlayerInputController>() == null)
                return false;
            // chão em todo o trajeto (sem atravessar vãos)
            int samples = Mathf.CeilToInt(flat / 0.6f);
            for (int s = 1; s <= samples; s++)
            {
                Vector3 p = Vector3.Lerp(from, to, s / (float)samples) + Vector3.up * 0.5f;
                if (!Physics.Raycast(p, Vector3.down, 1.3f, ~0, QueryTriggerInteraction.Ignore)) return false;
            }
            return true;
        }

        // descarta de vez as pegadas já percorridas quando acumulam
        void Compact()
        {
            if (head < 512) return;
            footprints.RemoveRange(0, head);
            head = 0;
        }

        void Record()
        {
            Vector3 p = player.position;
            if ((p - lastFootprint).sqrMagnitude >= footprintSpacing * footprintSpacing)
            {
                footprints.Add(p);
                lastFootprint = p;
            }
        }

        void Walk(float distance)
        {
            Vector3 before = transform.position;
            while (distance > 0f && Remaining > 0)
            {
                Vector3 next = footprints[head];
                Vector3 delta = next - transform.position;
                float d = delta.magnitude;
                if (d <= distance)
                {
                    transform.position = next;
                    head++;
                    distance -= d;
                }
                else
                {
                    transform.position += delta / d * distance;
                    distance = 0f;
                }
            }
            // quando já está nas pegadas mais recentes, vai direto ao jogador
            Compact();
            if (Remaining == 0 && distance > 0f)
                transform.position = Vector3.MoveTowards(transform.position, player.position, distance);

            Vector3 moved = transform.position - before;
            Vector3 flat = new Vector3(moved.x, 0f, moved.z);
            if (flat.sqrMagnitude > 1e-6f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat), 1f - Mathf.Exp(-Time.deltaTime * 10f));
            if (animator != null && Time.deltaTime > 0f)
            {
                animator.SetFloat("Speed", flat.magnitude / Time.deltaTime);
                animator.SetFloat("VerticalSpeed", moved.y / Time.deltaTime);
                animator.SetBool("Grounded", Mathf.Abs(moved.y) < 0.02f);
            }
        }

        void Catch()
        {
            caught = true;
            Scene scene = gameObject.scene;
            ScreenCrack.Play(() =>
            {
                if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex, LoadSceneMode.Single);
                else SceneManager.LoadScene(scene.name, LoadSceneMode.Single);
            });
        }

        void SetVisible(bool visible)
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = visible;
        }
    }
}
