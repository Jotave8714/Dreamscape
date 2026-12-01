using System.Collections.Generic;
using Dreamscape.Audio;
using Dreamscape.Core;
using Dreamscape.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dreamscape.Characters
{
    /// <summary>
    /// Moema perseguidora: começa presa numa jaula de sonho onde foi posicionada na cena. Pouco antes da soltura
    /// aparece o aviso com contagem; ao ser solta ela grita como ave, a jaula estoura, a música fica tensa e ela
    /// refaz o caminho do jogador (as pegadas dele, inclusive os pulos), um pouco mais devagar que a corrida e
    /// mais rápido que a caminhada. Se alcançar o jogador, a tela racha e a fase recomeça.
    /// Anda no chão com gravidade seguindo as pegadas do jogador; onde ele pulou (ou o chão sumiu) ela pula também,
    /// com pulo duplo batendo as asas. Se o vão ficou grande demais (piso falso que caiu), procura outro caminho
    /// pelos pisos da fase (<see cref="MoemaNav"/>) e, sem caminho, atravessa voando.
    /// Soco empurra e atordoa (sem derrubar); dez socos a fazem desmaiar (cai, fica deitada e levanta). Empurrada
    /// para fora do mapa ou pega por uma armadilha, ela some e, depois de um tempo, volta voando de onde caiu até
    /// onde estava antes. A jaula é só do começo da fase.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MoemaChaser : MonoBehaviour
    {
        /// <summary>Os testes automáticos de percurso desligam a perseguição para medir só o movimento do jogador.</summary>
        public static bool SuppressedForTests;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => SuppressedForTests = false;

        [SerializeField] float graceSeconds = 10f;
        [Tooltip("Quantos segundos antes da soltura aparece o aviso com contagem.")]
        [SerializeField] float warningSeconds = 3f;
        [Tooltip("Música que entra quando ela é solta (Resources/Musica).")]
        [SerializeField] string chaseMusic = "perseguicao";
        [Tooltip("Distância em que ela solta o grito de ataque.")]
        [SerializeField] float attackCryDistance = 4.5f;
        [SerializeField] float startSpeed = 2.7f;
        [SerializeField] float maxSpeed = 3.6f;
        [Tooltip("Quanto a velocidade sobe por segundo de perseguição.")]
        [SerializeField] float speedGain = 0.02f;
        [SerializeField] float catchDistance = 0.85f;
        [SerializeField] float footprintSpacing = 0.12f;
        [Header("Soco do jogador")]
        [Tooltip("Quantos metros o soco empurra a Moema para trás.")]
        [SerializeField] float knockbackDistance = 3.2f;
        [Tooltip("Tempo parada depois de levar o soco.")]
        [SerializeField] float stunSeconds = 1f;
        [Tooltip("Socos acertados até ela desmaiar.")]
        [SerializeField] int punchesToFaint = 10;
        [Tooltip("Tempo deitada desmaiada (depois de terminar de cair).")]
        [SerializeField] float faintSeconds = 3f;
        [Header("Queda e volta")]
        [Tooltip("Depois de cair do mapa ou morrer numa armadilha, quanto tempo até ela voltar voando.")]
        [SerializeField] float respawnDelay = 10f;
        [Tooltip("Velocidade do voo de volta (m/s).")]
        [SerializeField] float flySpeed = 4.5f;

        const float Gravity = 25f;
        const float FallDeathDepth = 6f;
        const float KnockDecay = 5f;
        const float FlapsPerSecond = 2.6f;
        const float StepUp = 0.35f;
        const float JumpReach = 5.5f;
        const float JumpRise = 2.6f;

        // rastro: lista com índice de cabeça (as pegadas antes de "head" já foram percorridas)
        readonly List<Vector3> footprints = new List<Vector3>();
        int head;
        int Remaining => footprints.Count - head;
        Transform player;
        Animator animator;
        MoemaClipPlayer clips;
        MoemaClipSet clipSet;
        Vector3 lastFootprint;
        float elapsed;
        float speed;
        bool appeared;
        bool caught;
        bool dead;
        bool knocked;
        bool flying;
        bool fainted;
        float verticalSpeed;
        float lastGroundY;
        CharacterController body;

        public float GraceSeconds => graceSeconds;
        public bool HasAppeared => appeared;
        public bool HasCaught => caught;
        public bool IsDead => dead;
        public bool IsFlying => flying;
        public bool IsFainted => fainted;
        public float Speed => speed;
        public bool IsStunned => Time.time < stunnedUntil;
        /// <summary>Um soco agora tem efeito (solta, de pé e no chão).</summary>
        public bool CanBeHit => appeared && !caught && !dead && !flying && !fainted && !jumping && leapTime < 0f;
        public bool IsJumping => jumping;
        public int Hits => hits;

        Vector3 knockVelocity;
        float stunnedUntil;
        int hits;
        Vector3 knockStart;
        float hitClipUntil = -1f;

        // ------------------------------------------------------------------ soco

        /// <summary>Soco do jogador: empurra a Moema na direção dada e a deixa atordoada. No décimo, ela desmaia.</summary>
        public void Knockback(Vector3 direction)
        {
            if (!CanBeHit)
                return;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f)
                return;
            hits++;
            if (hits >= punchesToFaint)
            {
                Faint();
                return;
            }
            // de onde ela saiu: se cair do mapa, é para cá que volta voando
            if (!knocked)
                knockStart = transform.position;
            // velocidade inicial que, freando exponencialmente, percorre knockbackDistance
            knockVelocity = direction.normalized * knockbackDistance * KnockDecay;
            stunnedUntil = Time.time + stunSeconds;
            speed = startSpeed;
            knocked = true;
            verticalSpeed = 2f; // pulinho com o impacto
            GameAudio.Play("ema_dor", transform.position + Vector3.up * 1.4f, 0.9f, 0.06f);
            if (clipSet != null && clipSet.hit != null && clips != null)
            {
                clips.Play(clipSet.hit, 0.06f);
                hitClipUntil = Time.time + clipSet.hit.length - 0.12f;
            }
        }

        // empurrada: desliza com o impulso do soco, colide com as paredes e, sem chão, cai até morrer
        void Stagger()
        {
            Vector3 step = knockVelocity * Time.deltaTime;
            knockVelocity *= Mathf.Exp(-KnockDecay * Time.deltaTime);
            if (knockVelocity.sqrMagnitude < 0.01f)
                knockVelocity = Vector3.zero;
            verticalSpeed -= Gravity * Time.deltaTime;
            Move(step + Vector3.up * verticalSpeed * Time.deltaTime);
            if (body.isGrounded)
            {
                verticalSpeed = -1f;
                lastGroundY = transform.position.y;
                if (!IsStunned && knockVelocity == Vector3.zero)
                    knocked = false;
            }
            else if (transform.position.y < lastGroundY - FallDeathDepth)
            {
                Kill();
                return;
            }

            // inclinada para trás, de frente para o jogador, voltando ao normal (o clipe do soco faz o resto)
            Vector3 toPlayer = player.position - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude > 1e-4f)
                transform.rotation = Quaternion.LookRotation(toPlayer);
            if (animator != null)
            {
                animator.SetFloat("Speed", 0f);
                animator.SetBool("Grounded", body.isGrounded);
            }
        }

        // ------------------------------------------------------------------ desmaio

        int faintStage;
        float faintTime, getUpAt;
        bool faintThud;
        readonly List<Transform> stars = new List<Transform>();
        static Material starMaterial;

        void Faint()
        {
            fainted = true;
            faintStage = 0;
            faintTime = 0f;
            faintThud = false;
            hits = 0;
            knocked = false;
            knockVelocity = Vector3.zero;
            // deita no chão de verdade, mesmo se o soco a pegou no ar
            if (Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down, out RaycastHit ground, 3f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (body != null) body.enabled = false;
                transform.position = ground.point;
            }
            if (body != null) body.enabled = false;
            Vector3 toPlayer = player.position - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude > 1e-4f)
                transform.rotation = Quaternion.LookRotation(toPlayer);
            GameAudio.Play("ema_dor", transform.position + Vector3.up * 1.2f, 1f, 0f);
            MoemaAlert.Notice("A MOEMA DESMAIOU!", "NOCAUTE!");
            if (clipSet != null && clipSet.faint != null)
                clips.Play(clipSet.faint, 0.1f);
            SpawnStars();
        }

        void UpdateFaint()
        {
            faintTime += Time.deltaTime;
            float fall = clipSet != null && clipSet.faint != null ? clipSet.faint.length : 1f;
            float rise = clipSet != null && clipSet.getUp != null ? clipSet.getUp.length : 1f;
            if (!faintThud && faintTime >= Mathf.Min(1f, fall * 0.35f))
            {
                faintThud = true;
                GameAudio.Play("aterrissagem", transform.position, 1f, 0.02f);
            }
            if (faintStage == 0 && faintTime >= fall - 0.05f)
            {
                faintStage = 1;
                clips.HoldLastFrame();
            }
            else if (faintStage == 1 && faintTime >= fall + faintSeconds)
            {
                faintStage = 2;
                getUpAt = faintTime;
                ClearStars();
                if (clipSet != null && clipSet.getUp != null)
                    clips.Play(clipSet.getUp, 0.3f);
                GameAudio.Play("ave_grito", transform.position + Vector3.up * 1.2f, 0.6f, 0.05f);
            }
            else if (faintStage == 2 && faintTime >= getUpAt + rise - 0.1f)
            {
                clips.Stop();
                fainted = false;
                EnableBody();
                stunnedUntil = Time.time + 0.3f;
                TakeShortcut();
            }
        }

        // estrelinhas girando sobre a cabeça enquanto está desmaiada
        void SpawnStars()
        {
            ClearStars();
            if (starMaterial == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                starMaterial = new Material(shader != null ? shader : Shader.Find("Standard"));
                starMaterial.SetColor("_BaseColor", new Color(1f, 0.85f, 0.2f));
                starMaterial.EnableKeyword("_EMISSION");
                starMaterial.SetColor("_EmissionColor", new Color(1f, 0.8f, 0.15f) * 3f);
            }
            for (int i = 0; i < 4; i++)
            {
                var star = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(star.GetComponent<Collider>());
                star.name = "Estrelinha";
                star.transform.SetParent(transform, false);
                star.transform.localScale = new Vector3(0.11f, 0.11f, 0.03f);
                var r = star.GetComponent<Renderer>();
                r.sharedMaterial = starMaterial;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                stars.Add(star.transform);
            }
        }

        void ClearStars()
        {
            foreach (var s in stars)
                if (s != null) Destroy(s.gameObject);
            stars.Clear();
        }

        void OrbitStars()
        {
            if (stars.Count == 0)
                return;
            Transform headBone = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            Vector3 center = (headBone != null ? headBone.position : transform.position + Vector3.up * 0.5f) + Vector3.up * 0.3f;
            for (int i = 0; i < stars.Count; i++)
            {
                float a = Time.time * 4f + i * Mathf.PI * 2f / stars.Count;
                stars[i].position = center + new Vector3(Mathf.Cos(a), Mathf.Sin(a * 2f) * 0.15f, Mathf.Sin(a)) * 0.28f;
                stars[i].rotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg * 2f, 0f);
            }
        }

        // ------------------------------------------------------------------ queda, morte e volta voando

        Vector3 deathPoint, returnPoint;
        // lugares recentes onde ela pisou firme (para voltar a um ponto seguro quando morre numa armadilha)
        readonly Queue<Vector3> safeTrail = new Queue<Vector3>();
        float nextSafeSample;

        /// <summary>Morte da Moema: caiu para fora do mapa ou encostou numa armadilha. Volta voando depois.</summary>
        public void Kill()
        {
            if (!appeared || dead || caught)
                return;
            dead = true;
            jumping = false;
            hopIndex = -1;
            deathPoint = transform.position;
            returnPoint = knocked ? knockStart : SafePoint();
            knocked = false;
            fainted = false;
            knockVelocity = Vector3.zero;
            clips?.Stop();
            ClearStars();
            CancelInvoke(nameof(Revive));
            GameAudio.Play("ema_dor", transform.position + Vector3.up * 1.2f, 1f, 0f);
            GameAudio.Play("ave_grito", null, 0.5f, 0.1f);
            MoemaAlert.Notice("A MOEMA CAIU!", "UFA!");
            GameAudio.RestoreSceneMusic();
            if (body != null) body.enabled = false;
            SetVisible(false);
            Invoke(nameof(Revive), respawnDelay);
        }

        Vector3 SafePoint() => safeTrail.Count > 0 ? safeTrail.Peek() : homePosition;

        // reaparece onde caiu e voa até onde estava antes (sem jaula)
        void Revive()
        {
            if (player == null)
                return;
            dead = false;
            flying = true;
            flyTime = 0f;
            flapPhase = 0f;
            lastFlap = 0f;
            transform.position = deathPoint;
            SetVisible(true);
            flyFrom = deathPoint;
            flyTo = returnPoint;
            float top = Mathf.Max(flyFrom.y, flyTo.y) + 2f;
            flyA = new Vector3(flyFrom.x, top, flyFrom.z);
            flyB = new Vector3(flyTo.x, top, flyTo.z);
            float length = Vector3.Distance(flyFrom, flyA) + Vector3.Distance(flyA, flyB) + Vector3.Distance(flyB, flyTo);
            flyDuration = Mathf.Clamp(length / Mathf.Max(0.5f, flySpeed), 2.5f, 7f);
            GameAudio.Play("ave_grito", deathPoint + Vector3.up, 0.7f, 0.03f);
            GameAudio.SwitchMusic(chaseMusic);
            MoemaAlert.Notice("A MOEMA VOLTOU!", "CORRA!");
        }

        Vector3 flyFrom, flyA, flyB, flyTo;
        float flyTime, flyDuration, flapPhase, lastFlap;

        void Fly()
        {
            flyTime += Time.deltaTime;
            float k = Mathf.Clamp01(flyTime / flyDuration);
            float e = k * k * (3f - 2f * k);
            float u = 1f - e;
            Vector3 p = u * u * u * flyFrom + 3f * u * u * e * flyA + 3f * u * e * e * flyB + e * e * e * flyTo;
            Vector3 flat = p - transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude > 1e-6f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat), 1f - Mathf.Exp(-Time.deltaTime * 6f));
            transform.position = p;
            if (animator != null)
            {
                animator.SetFloat("Speed", 0f);
                animator.SetBool("Grounded", false);
                animator.SetFloat("VerticalSpeed", k < 0.5f ? 1.5f : -1.5f);
            }
            if (k >= 1f)
            {
                flying = false;
                GameAudio.Play("aterrissagem", transform.position, 0.9f);
                if (animator != null) animator.SetBool("Grounded", true);
                EnableBody();
                stunnedUntil = Time.time + 0.4f;
                TakeShortcut();
            }
        }

        // bate os braços (asas) por cima da animação e toca a batida no começo de cada descida
        void FlapWings(float flapsPerSecond = FlapsPerSecond)
        {
            if (animator == null || !animator.isHuman)
                return;
            flapPhase += Time.deltaTime * flapsPerSecond * Mathf.PI * 2f;
            float s = Mathf.Sin(flapPhase);
            float raise = 95f + 60f * s; // graus a partir do braço pendurado: 35 (baixo) a 155 (alto)
            Rotate(HumanBodyBones.LeftUpperArm, -raise);
            Rotate(HumanBodyBones.RightUpperArm, raise);
            Rotate(HumanBodyBones.LeftLowerArm, -15f * s);
            Rotate(HumanBodyBones.RightLowerArm, 15f * s);
            float c = Mathf.Cos(flapPhase);
            // cosseno passa de positivo para negativo no topo da batida: a asa começa a descer
            if (lastFlap > 0f && c <= 0f)
                GameAudio.Play("asa_bater", transform.position + Vector3.up * 1.2f, 0.75f, 0.08f);
            lastFlap = c;
        }

        void Rotate(HumanBodyBones bone, float angle)
        {
            Transform t = animator.GetBoneTransform(bone);
            if (t != null)
                t.rotation = Quaternion.AngleAxis(angle, transform.forward) * t.rotation;
        }

        // ------------------------------------------------------------------ pulo (com pulo duplo batendo as asas)

        bool jumping;
        bool jumpDouble;
        float jumpTime, jumpDuration;
        Vector3 jumpFrom, jumpA, jumpB, jumpTo;

        float JumpProgress => jumpDuration > 0f ? Mathf.Clamp01(jumpTime / jumpDuration) : 1f;

        void StartJump(Vector3 landing)
        {
            jumpFrom = transform.position;
            jumpTo = landing;
            Vector3 flat = landing - jumpFrom;
            flat.y = 0f;
            float dist = flat.magnitude;
            float rise = landing.y - jumpFrom.y;
            // longe ou alto demais para um pulo só: no meio do pulo ela bate as asas e sobe de novo
            jumpDouble = rise > 0.9f || dist > 2.6f;
            float apex = Mathf.Max(jumpFrom.y, landing.y) + (jumpDouble ? 1.4f : 0.75f) + dist * 0.05f;
            jumpA = jumpFrom + flat * 0.2f;
            jumpA.y = apex;
            jumpB = jumpFrom + flat * 0.8f;
            jumpB.y = apex;
            jumpDuration = Mathf.Clamp(0.45f + dist * 0.12f + Mathf.Max(0f, rise) * 0.1f, 0.5f, 1.4f);
            jumpTime = 0f;
            jumping = true;
            flapPhase = 0f;
            lastFlap = 0f;
            if (body != null) body.enabled = false;
            if (flat.sqrMagnitude > 1e-4f)
                transform.rotation = Quaternion.LookRotation(flat);
            GameAudio.Play("pulo", transform.position, 0.5f, 0.1f);
        }

        void UpdateJump()
        {
            jumpTime += Time.deltaTime;
            float k = JumpProgress, u = 1f - k;
            transform.position = u * u * u * jumpFrom + 3f * u * u * k * jumpA + 3f * u * k * k * jumpB + k * k * k * jumpTo;
            if (animator != null)
            {
                animator.SetFloat("Speed", 0f);
                animator.SetBool("Grounded", false);
                animator.SetFloat("VerticalSpeed", k < 0.5f ? 3f : -3f);
            }
            if (k >= 1f)
            {
                jumping = false;
                EnableBody();
                if (animator != null) animator.SetBool("Grounded", true);
                GameAudio.Play("aterrissagem", transform.position, 0.45f, 0.05f);
            }
        }

        bool CanJump(Vector3 from, Vector3 to)
        {
            Vector3 flat = to - from;
            flat.y = 0f;
            if (flat.magnitude > JumpReach || to.y - from.y > JumpRise)
                return false;
            Vector3 a = from + Vector3.up * 1.1f, b = to + Vector3.up * 1.1f;
            if (b.y > a.y) a.y = b.y;
            float span = Vector3.Distance(a, b);
            if (span < 0.05f)
                return true;
            foreach (RaycastHit h in Physics.RaycastAll(a, (b - a) / span, span, ~0, QueryTriggerInteraction.Ignore))
                if (!(h.collider is CharacterController))
                    return false;
            return true;
        }

        // ------------------------------------------------------------------ rastro com gravidade

        float nextGapCheck;

        // há chão logo abaixo deste ponto do rastro? (o piso falso que caiu não conta mais)
        static bool Supported(Vector3 p, out Vector3 ground)
        {
            RaycastHit[] hits = Physics.RaycastAll(p + Vector3.up * 0.3f, Vector3.down, 1.1f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            ground = p;
            foreach (RaycastHit h in hits)
                if (!(h.collider is CharacterController) && h.distance < best)
                {
                    best = h.distance;
                    ground = h.point;
                }
            return best < float.MaxValue;
        }

        static bool Supported(Vector3 p) => Supported(p, out _);

        int NextSupported(int from)
        {
            int last = Mathf.Min(footprints.Count, from + 320);
            for (int j = from; j < last; j++)
                if (Supported(footprints[j]))
                    return j;
            return -1;
        }

        // anda pelas pegadas com o CharacterController e gravidade; pegada no ar ou sem chão vira pulo
        void FollowTrail(float distance)
        {
            Vector3 pos = transform.position;
            while (Remaining > 0 && Flat(footprints[head] - pos) < 0.2f && Mathf.Abs(footprints[head].y - pos.y) < StepUp)
                head++;
            if (Remaining == 0)
            {
                // nas pegadas mais recentes: vai direto ao jogador (se ele está num nível acima, é um vão)
                if (player.position.y - pos.y > StepUp + 0.4f)
                {
                    HandleGap();
                    return;
                }
                Vector3 d = player.position - pos;
                d.y = 0f;
                if (MoveGrounded(d.magnitude > 0.05f ? Vector3.ClampMagnitude(d, distance) : Vector3.zero))
                    HandleGap(true);
                return;
            }
            Vector3 next = footprints[head];
            if (next.y - pos.y > StepUp || !Supported(next))
            {
                HandleGap();
                return;
            }
            Vector3 target = pos;
            float left = distance;
            int h = head;
            while (left > 0f && h < footprints.Count)
            {
                Vector3 fp = footprints[h];
                if (fp.y - pos.y > StepUp)
                    break;
                Vector3 seg = fp - target;
                seg.y = 0f;
                float d = seg.magnitude;
                if (d <= left)
                {
                    target += seg;
                    left -= d;
                    h++;
                    if (h < footprints.Count && !Supported(footprints[h]))
                        break;
                }
                else
                {
                    target += seg / d * left;
                    left = 0f;
                }
            }
            head = h;
            Vector3 move = target - pos;
            move.y = 0f;
            if (MoveGrounded(move))
                HandleGap(true);
        }

        // o rastro passa pelo ar: pula até a próxima pegada com chão; longe demais, procura outro caminho
        void HandleGap(bool alreadyMoved = false)
        {
            if (!alreadyMoved)
                MoveGrounded(Vector3.zero);
            if (Time.time < nextGapCheck || body == null || !body.isGrounded)
                return;
            nextGapCheck = Time.time + 0.35f;
            int j = NextSupported(head);
            if (j >= 0 && Supported(footprints[j], out Vector3 land) && CanJump(transform.position, land))
            {
                head = j + 1;
                StartJump(land);
                return;
            }
            PlanRoute();
        }

        // ------------------------------------------------------------------ rota pelos pisos (e voo, sem rota)

        readonly List<MoemaNav.Hop> route = new List<MoemaNav.Hop>();
        int hopIndex = -1;
        bool hopLanding;
        float routeReplanAt, stuckTime, nextCrossingFlight;

        Vector3 PlayerFooting()
        {
            Vector3 p = player.position;
            return Supported(p + Vector3.up * 0.2f, out Vector3 ground) ? ground : p;
        }

        void PlanRoute()
        {
            Vector3 goal = PlayerFooting();
            if (MoemaNav.Route(transform.position, goal, route))
            {
                hopIndex = route.Count > 0 ? 0 : -1;
                hopLanding = false;
                routeReplanAt = Time.time + 1.5f;
                stuckTime = 0f;
                return;
            }
            hopIndex = -1;
            // nenhum caminho só com pulos: atravessa voando até perto do jogador (no máximo de tempos em tempos)
            if (Time.time >= nextCrossingFlight)
            {
                nextCrossingFlight = Time.time + 6f;
                Vector3 toMe = transform.position - goal;
                toMe.y = 0f;
                Vector3 near = goal + (toMe.sqrMagnitude > 0.01f ? toMe.normalized * 1.8f : Vector3.zero);
                FlyTo(Supported(near + Vector3.up * 0.5f, out Vector3 g) ? g : goal);
            }
        }

        void FollowRoute(float distance)
        {
            if (Time.time >= routeReplanAt)
            {
                PlanRoute();
                if (hopIndex < 0)
                {
                    TakeShortcut();
                    return;
                }
            }
            if (hopIndex >= route.Count)
            {
                hopIndex = -1;
                TakeShortcut();
                return;
            }
            MoemaNav.Hop hop = route[hopIndex];
            // trecho sem pulo: depois da "decolagem", anda até o pouso, já dentro do piso seguinte
            Vector3 to = (hopLanding ? hop.landing : hop.takeoff) - transform.position;
            to.y = 0f;
            if (to.magnitude > 0.3f)
            {
                Vector3 before = transform.position;
                MoveGrounded(Vector3.ClampMagnitude(to, distance));
                // empacou numa parede ou quina: pula direto até o ponto de decolagem
                if (Flat(transform.position - before) < distance * 0.2f)
                {
                    stuckTime += Time.deltaTime;
                    if (stuckTime > 0.8f && body != null && body.isGrounded)
                    {
                        stuckTime = 0f;
                        StartJump(hop.takeoff);
                    }
                }
                else stuckTime = 0f;
                return;
            }
            if (hop.jump)
            {
                if (body == null || !body.isGrounded)
                    return;
                hopIndex++;
                hopLanding = false;
                StartJump(hop.landing);
            }
            else if (!hopLanding)
                hopLanding = true;
            else
            {
                hopIndex++;
                hopLanding = false;
            }
        }

        void FlyTo(Vector3 target)
        {
            flying = true;
            flyTime = 0f;
            flapPhase = 0f;
            lastFlap = 0f;
            if (body != null) body.enabled = false;
            flyFrom = transform.position;
            flyTo = target;
            float top = Mathf.Max(flyFrom.y, flyTo.y) + 2f;
            flyA = new Vector3(flyFrom.x, top, flyFrom.z);
            flyB = new Vector3(flyTo.x, top, flyTo.z);
            float length = Vector3.Distance(flyFrom, flyA) + Vector3.Distance(flyA, flyB) + Vector3.Distance(flyB, flyTo);
            flyDuration = Mathf.Clamp(length / Mathf.Max(0.5f, flySpeed), 1.5f, 7f);
        }

        // anda no chão: horizontal pedido + gravidade, com colisão; cair longe demais é morte.
        // Devolve true se parou na beira de um vão (andando ela não cai: o vão vira pulo).
        bool MoveGrounded(Vector3 horizontal)
        {
            if (body == null || !body.enabled)
            {
                transform.position += horizontal;
                return false;
            }
            bool edge = false;
            if (body.isGrounded && horizontal.sqrMagnitude > 1e-6f && !GroundAhead(horizontal))
            {
                horizontal = Vector3.zero;
                edge = true;
            }
            verticalSpeed = body.isGrounded ? -2f : verticalSpeed - Gravity * Time.deltaTime;
            body.Move(horizontal + Vector3.up * verticalSpeed * Time.deltaTime);
            if (body.isGrounded)
                lastGroundY = transform.position.y;
            else if (transform.position.y < lastGroundY - FallDeathDepth)
            {
                Kill();
                return false;
            }
            Vector3 flat = new Vector3(horizontal.x, 0f, horizontal.z);
            if (flat.sqrMagnitude > 1e-6f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat), 1f - Mathf.Exp(-Time.deltaTime * 10f));
            if (animator != null && Time.deltaTime > 0f)
            {
                animator.SetFloat("Speed", flat.magnitude / Time.deltaTime);
                animator.SetFloat("VerticalSpeed", body.isGrounded ? 0f : verticalSpeed);
                animator.SetBool("Grounded", body.isGrounded);
            }
            return edge;
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        // há chão logo à frente no sentido do passo (degrau de até 0,6 m para baixo)?
        bool GroundAhead(Vector3 horizontal)
        {
            Vector3 dir = new Vector3(horizontal.x, 0f, horizontal.z).normalized;
            Vector3 probe = transform.position + dir * 0.4f + Vector3.up * 0.5f;
            foreach (RaycastHit h in Physics.RaycastAll(probe, Vector3.down, 1.1f, ~0, QueryTriggerInteraction.Ignore))
                if (!(h.collider is CharacterController))
                    return true;
            return false;
        }

        // ------------------------------------------------------------------ corpo

        // anda com colisão (o CharacterController dela) depois de solta; presa, saltando ou voando, move direto
        void Move(Vector3 delta)
        {
            if (body != null && body.enabled) body.Move(delta);
            else transform.position += delta;
        }

        void EnableBody()
        {
            if (body == null) return;
            body.enabled = true;
            lastGroundY = transform.position.y;
            verticalSpeed = -1f;
        }

        void SetVisible(bool visible)
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = visible;
        }

        Vector3 homePosition;

        void Awake()
        {
            // o corpo dela é só visual aqui: quem move é este componente
            foreach (var b in GetComponents<MonoBehaviour>())
                if (b is MoemaCompanion || b is CharacterMotor)
                    b.enabled = false;
            // o CharacterController só liga quando ela é solta (presa em lugar alto ele a empurraria para fora)
            body = GetComponent<CharacterController>();
            if (body == null)
            {
                body = gameObject.AddComponent<CharacterController>();
                body.height = 1.8f;
                body.radius = 0.26f;
                body.center = new Vector3(0f, 0.9f, 0f);
                body.stepOffset = 0.3f;
            }
            body.enabled = false;
            animator = GetComponentInChildren<Animator>();
            if (animator != null && animator.runtimeAnimatorController == null)
                animator.runtimeAnimatorController = Resources.Load<RuntimeAnimatorController>("MoemaAnimator");
            clipSet = MoemaClipSet.Load();
            clips = new MoemaClipPlayer(animator, clipSet != null ? clipSet.facingOffset : 0f);
            speed = startSpeed;
        }

        void OnDestroy()
        {
            clips?.Stop();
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
            homePosition = transform.position;
            // fica visível, presa onde foi posicionada na cena, até ser solta
            cage = MoemaCage.Build(transform.position);
        }

        MoemaCage cage;
        MoemaAlert alert;
        float nextAttackCry;

        // presa: olha para o jogador e se debate, cada vez mais perto da soltura
        void HeldInCage()
        {
            float warnAt = graceSeconds - warningSeconds;
            if (alert == null && elapsed >= warnAt)
                alert = MoemaAlert.Show(() => graceSeconds - elapsed);
            float urgency = Mathf.Clamp01((elapsed - warnAt) / Mathf.Max(0.01f, warningSeconds));
            if (cage != null) cage.SetShake(0.15f + urgency * 0.85f);

            Vector3 toPlayer = player.position - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude > 1e-4f)
            {
                Quaternion look = Quaternion.LookRotation(toPlayer) *
                                  Quaternion.Euler(0f, Mathf.Sin(Time.time * (4f + urgency * 10f)) * (6f + urgency * 10f), 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-Time.deltaTime * 6f));
            }
            if (animator != null)
                animator.SetFloat("Speed", 0f);
        }

        void Release()
        {
            appeared = true;
            if (cage != null) cage.Break();
            if (alert == null) alert = MoemaAlert.Show(() => 0f);
            alert.Released();
            GameAudio.Play("ave_grito", null, 0.8f, 0.03f);
            GameAudio.SwitchMusic(chaseMusic);
            nextAttackCry = Time.time + 2f;
            StartLeapIfHigh();
            if (leapTime < 0f)
            {
                EnableBody();
                TakeShortcut();
            }
        }

        // presa num lugar alto (ex.: em cima do forro do corredor): ao ser solta salta até o chão à frente
        const float LeapSeconds = 0.8f;
        float leapTime = -1f;
        Vector3 leapFrom, leapTo;

        void StartLeapIfHigh()
        {
            Vector3 feet = transform.position;
            float below = Physics.Raycast(feet + Vector3.up * 0.3f, Vector3.down, out RaycastHit under, 20f, ~0, QueryTriggerInteraction.Ignore)
                ? under.distance - 0.3f : 0f;
            if (below < 1f)
                return;
            Vector3 toPlayer = player.position - feet;
            toPlayer.y = 0f;
            Vector3 dir = toPlayer.sqrMagnitude > 0.01f ? toPlayer.normalized : transform.forward;
            Vector3 probe = feet + dir * Mathf.Min(3f, toPlayer.magnitude);
            if (!Physics.Raycast(probe + Vector3.up * 0.3f, Vector3.down, out RaycastHit ground, 20f, ~0, QueryTriggerInteraction.Ignore))
                return;
            leapFrom = feet;
            leapTo = ground.point;
            leapTime = 0f;
        }

        void Leap()
        {
            leapTime += Time.deltaTime;
            float k = Mathf.Clamp01(leapTime / LeapSeconds);
            Vector3 p = Vector3.Lerp(leapFrom, leapTo, k);
            p.y += Mathf.Sin(k * Mathf.PI) * 1.2f;
            transform.position = p;
            Vector3 flat = leapTo - leapFrom;
            flat.y = 0f;
            if (flat.sqrMagnitude > 1e-4f)
                transform.rotation = Quaternion.LookRotation(flat);
            if (animator != null)
            {
                animator.SetBool("Grounded", false);
                animator.SetFloat("VerticalSpeed", k < 0.5f ? 4f : -6f);
            }
            if (k >= 1f)
            {
                leapTime = -1f;
                GameAudio.Play("aterrissagem", transform.position, 0.9f);
                if (animator != null) animator.SetBool("Grounded", true);
                EnableBody();
                TakeShortcut();
            }
        }

        void Update()
        {
            if (SuppressedForTests)
            {
                gameObject.SetActive(false);
                return;
            }
            if (player == null || caught || Dreamscape.Core.DevCheats.Active || GamePause.IsPaused || GameFlow.IsCrossingGate || DeathScreen.IsPlaying || PhaseRestart.InProgress)
                return;

            // o rastro continua sendo gravado mesmo com ela fora de ação, para ela retomar a perseguição depois
            Record();
            clips?.Tick();
            if (dead)
                return;
            if (flying)
            {
                Fly();
                return;
            }
            if (fainted)
            {
                UpdateFaint();
                return;
            }

            elapsed += Time.deltaTime;
            if (!appeared)
            {
                if (elapsed < graceSeconds)
                {
                    HeldInCage();
                    return;
                }
                Release();
            }

            if (leapTime >= 0f)
            {
                Leap();
                return;
            }
            if (hitClipUntil > 0f && Time.time >= hitClipUntil)
            {
                hitClipUntil = -1f;
                clips.Stop();
            }
            if (jumping)
            {
                UpdateJump();
                return;
            }
            if (knocked || IsStunned || knockVelocity != Vector3.zero)
            {
                Stagger();
                return;
            }
            speed = Mathf.Min(maxSpeed, speed + speedGain * Time.deltaTime);
            if (hopIndex >= 0)
                FollowRoute(speed * Time.deltaTime);
            else
            {
                if (Time.time >= nextShortcutCheck)
                {
                    nextShortcutCheck = Time.time + 0.2f;
                    TakeShortcut();
                }
                FollowTrail(speed * Time.deltaTime);
            }
            if (dead || flying || jumping)
                return;
            SampleSafeGround();

            Vector3 toPlayer = player.position - transform.position;
            // grito de ave quando parte para o ataque
            if (Time.time >= nextAttackCry && toPlayer.magnitude < attackCryDistance)
            {
                nextAttackCry = Time.time + 3.5f;
                GameAudio.Play("ave_ataque", transform.position + Vector3.up * 1.4f, 0.9f, 0.05f);
            }
            if (new Vector2(toPlayer.x, toPlayer.z).magnitude < catchDistance && Mathf.Abs(toPlayer.y) < 1.3f)
                Catch();
        }

        void LateUpdate()
        {
            if (flying && !GamePause.IsPaused)
                FlapWings();
            // pulo duplo: bate as asas no meio do pulo, mais rápido que no voo
            else if (jumping && jumpDouble && !GamePause.IsPaused && JumpProgress > 0.25f && JumpProgress < 0.9f)
                FlapWings(4f);
            if (fainted)
                OrbitStars();
        }

        void SampleSafeGround()
        {
            if (Time.time < nextSafeSample || body == null || !body.enabled || !body.isGrounded)
                return;
            nextSafeSample = Time.time + 0.5f;
            safeTrail.Enqueue(transform.position);
            while (safeTrail.Count > 6)
                safeTrail.Dequeue();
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

        void Catch()
        {
            if (Dreamscape.Core.DevCheats.Active) return;
            caught = true;
            Scene scene = gameObject.scene;
            ScreenCrack.Play(() =>
            {
                if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex, LoadSceneMode.Single);
                else SceneManager.LoadScene(scene.name, LoadSceneMode.Single);
            });
        }
    }
}
