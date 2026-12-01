using UnityEngine;

namespace Dreamscape.Hazards
{
    /// <summary>Feixe que liga e desliga em ciclo fixo; pisca antes de ligar para o jogador aprender o ritmo.</summary>
    public sealed class LaserTrap : Hazard
    {
        [Tooltip("Visual do feixe. Vazio = sem visual.")]
        [SerializeField] Renderer beam;
        [SerializeField, Min(0.2f)] float timeOn = 1.5f;
        [SerializeField, Min(0.2f)] float timeOff = 1.8f;
        [SerializeField, Min(0f)] float offset;
        [SerializeField, Min(0.05f)] float warning = 0.4f;

        float Cycle => timeOn + timeOff;
        float T => (Time.timeSinceLevelLoad + offset) % Cycle;

        protected override bool IsDangerous => T < timeOn;

        const float HumVolume = 0.22f;
        AudioSource hum;
        bool wasOn;

        void Start()
        {
            hum = CreateSource(SoundRange * 0.8f);
            hum.clip = Dreamscape.Audio.GameAudio.Clip("laser_zumbido");
            hum.loop = true;
            hum.volume = 0f;
            if (hum.clip != null) hum.Play();
            wasOn = IsDangerous;
        }

        void Update()
        {
            bool on = IsDangerous;
            if (on && !wasOn) PlaySound("laser_liga", 0.45f);
            wasOn = on;
            // o zumbido acompanha o feixe ligado, com fade curto para não estalar
            if (hum != null)
                hum.volume = Mathf.MoveTowards(hum.volume, on ? HumVolume : 0f, Time.deltaTime * 3f);

            if (beam == null)
                return;
            float t = T;
            bool warn = t >= Cycle - warning;
            beam.enabled = t < timeOn || (warn && Mathf.FloorToInt(t * 12f) % 2 == 0);
        }
    }
}
