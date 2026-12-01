using System;
using System.Collections;
using Dreamscape.Audio;
using Dreamscape.Core;
using Dreamscape.UI;
using UnityEngine;

namespace Dreamscape.Characters
{
    /// <summary>
    /// Soco do protagonista (botão esquerdo do mouse / ação "Attack"). Alterna os braços; se a Moema estiver
    /// na frente e perto quando o punho chega, ela é empurrada para longe e fica atordoada um instante.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerPunch : MonoBehaviour
    {
        public const float Cooldown = 0.42f;
        public const float HitDelay = 0.09f;
        public const float Reach = 2.1f;
        const float HalfAngle = 55f;

        /// <summary>Disparado a cada soco com o lado do braço (1 = direito, -1 = esquerdo).</summary>
        public event Action<float> Thrown;

        float side = -1f;
        float ready;

        public static PlayerPunch For(GameObject player) =>
            player.TryGetComponent(out PlayerPunch punch) ? punch : player.AddComponent<PlayerPunch>();

        public bool TryPunch(Transform view)
        {
            if (Time.time < ready || GamePause.IsPaused || DeathScreen.IsPlaying || ScreenCrack.IsPlaying)
                return false;
            ready = Time.time + Cooldown;
            side = -side;
            Thrown?.Invoke(side);
            GameAudio.Play("soco_ar", null, 0.3f, 0.08f);
            StartCoroutine(Hit(view != null ? view : transform));
            return true;
        }

        IEnumerator Hit(Transform view)
        {
            yield return new WaitForSeconds(HitDelay);
            if (view == null)
                yield break;
            Vector3 forward = Vector3.ProjectOnPlane(view.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.0001f)
                forward = transform.forward;
            forward.Normalize();

            foreach (var moema in FindObjectsByType<MoemaChaser>(FindObjectsInactive.Exclude))
            {
                if (!moema.CanBeHit)
                    continue;
                Vector3 to = moema.transform.position - transform.position;
                float dy = to.y;
                to.y = 0f;
                if (to.magnitude > Reach || Mathf.Abs(dy) > 1.5f)
                    continue;
                if (to.sqrMagnitude > 0.04f && Vector3.Angle(forward, to) > HalfAngle)
                    continue;
                moema.Knockback(to.sqrMagnitude > 0.04f ? to.normalized : forward);
                GameAudio.Play("soco_acerta", moema.transform.position + Vector3.up * 1.2f, 0.8f);
            }
        }
    }
}
