using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Dreamscape.Characters
{
    /// <summary>
    /// Toca clipes avulsos no Animator da Moema (desmaio, levantar, levar soco) com transição curta entre eles.
    /// Enquanto toca, o grafo substitui o controlador de animação; ao parar, o controlador volta sozinho.
    /// Usa o tempo do jogo, então pausa junto com ele.
    /// Os clipes da biblioteca foram gravados quase de costas: enquanto um clipe toca, o modelo fica girado por
    /// <c>facingOffset</c> graus para o corpo ficar de frente para onde a Moema olha; ao parar, volta ao normal.
    /// </summary>
    internal sealed class MoemaClipPlayer
    {
        readonly Animator animator;
        readonly Transform model;
        readonly Quaternion modelRest;
        readonly AnimationClipPlayable[] slots = new AnimationClipPlayable[2];
        readonly float facingOffset;
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        int active = -1, previous = -1;
        float fadeStart, fadeDuration;

        public MoemaClipPlayer(Animator animator, float facingOffset)
        {
            this.animator = animator;
            this.facingOffset = facingOffset;
            if (animator != null)
            {
                model = animator.transform;
                modelRest = model.localRotation;
            }
        }

        public bool IsPlaying => graph.IsValid();

        /// <summary>Tempo do clipe atual, em segundos.</summary>
        public float ClipTime => graph.IsValid() && active >= 0 ? (float)slots[active].GetTime() : 0f;

        public void Play(AnimationClip clip, float fade = 0.15f)
        {
            if (animator == null || clip == null)
                return;
            if (!graph.IsValid())
            {
                graph = PlayableGraph.Create("Moema - clipes");
                graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
                mixer = AnimationMixerPlayable.Create(graph, 2);
                var output = AnimationPlayableOutput.Create(graph, "Moema", animator);
                output.SetSourcePlayable(mixer);
                graph.Play();
                active = previous = -1;
                // no mesmo quadro em que o clipe entra, para o corpo nunca aparecer de costas
                if (model != null)
                    model.localRotation = Quaternion.AngleAxis(facingOffset, Vector3.up) * modelRest;
            }
            int slot = active < 0 ? 0 : 1 - active;
            if (slots[slot].IsValid())
            {
                mixer.DisconnectInput(slot);
                slots[slot].Destroy();
            }
            slots[slot] = AnimationClipPlayable.Create(graph, clip);
            slots[slot].SetApplyFootIK(false);
            mixer.ConnectInput(slot, slots[slot], 0, 0f);
            previous = active;
            active = slot;
            fadeStart = Time.time;
            fadeDuration = Mathf.Max(0.01f, fade);
            if (previous < 0)
                mixer.SetInputWeight(active, 1f);
        }

        /// <summary>Congela o clipe atual no último quadro (ex.: deitada depois de cair).</summary>
        public void HoldLastFrame()
        {
            if (!graph.IsValid() || active < 0)
                return;
            AnimationClip clip = slots[active].GetAnimationClip();
            slots[active].SetTime(clip.length - 0.001f);
            slots[active].SetSpeed(0);
        }

        /// <summary>Avança a transição entre o clipe anterior e o atual. Chamar a cada quadro.</summary>
        public void Tick()
        {
            if (!graph.IsValid() || previous < 0)
                return;
            float k = Mathf.Clamp01((Time.time - fadeStart) / fadeDuration);
            mixer.SetInputWeight(active, k);
            mixer.SetInputWeight(previous, 1f - k);
        }

        public void Stop()
        {
            if (graph.IsValid())
                graph.Destroy();
            active = previous = -1;
            if (model != null)
                model.localRotation = modelRest;
        }
    }
}
