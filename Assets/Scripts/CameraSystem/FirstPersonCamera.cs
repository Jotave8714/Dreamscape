using Dreamscape.Characters;
using Dreamscape.Core;
using Dreamscape.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Dreamscape.CameraSystem
{
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class FirstPersonCamera : MonoBehaviour
    {
        [SerializeField] CharacterController character;
        [SerializeField] Vector2 mouseSensitivity = new Vector2(0.12f, 0.1f);
        [SerializeField] Vector2 stickSensitivity = new Vector2(180f, 120f);
        [SerializeField, Range(0.05f, 0.3f)] float eyeInset = 0.12f;
        [SerializeField, Range(1f, 89f)] float pitchLimit = 85f;

        InputAction look;
        float yaw;
        float pitch;
        bool wasPaused;
        SprintArms sprintArms;
        CharacterMotor motor;
        Camera view;
        PlayerPunch punch;
        float normalFov, sprintFov, powerFov;
        float dip, dipVelocity;

        // queda ao morrer: a visão desaba até o chão, de cara, em tempo real (a tela de morte usa câmera lenta)
        const float FallSeconds = 0.5f;
        float deathStart = -1f;
        float deathPitch;
        bool fallToFloor, landed;

        internal void SetPowerFov(float offset) => powerFov = offset;

        void Awake()
        {
            if (character == null)
                character = GetComponentInParent<CharacterController>();
            look = InputSystem.actions?.FindAction("Player/Look", true);
            yaw = transform.eulerAngles.y;
            view = GetComponent<Camera>();
            normalFov = view.fieldOfView;
            if (character != null && character.TryGetComponent(out motor))
            {
                sprintArms = gameObject.AddComponent<SprintArms>();
                sprintArms.Initialize(motor, view);
                motor.Landed += OnLanded;
                punch = PlayerPunch.For(character.gameObject);
                punch.Thrown += sprintArms.Punch;
            }
        }

        void OnDestroy()
        {
            if (motor != null) motor.Landed -= OnLanded;
            if (punch != null && sprintArms != null)
                punch.Thrown -= sprintArms.Punch;
        }

        // pouso dá um leve afundar da câmera, proporcional à queda
        void OnLanded()
        {
            // só quedas de verdade (pulo ou mais): pousar de um degrau ou de um teletransporte não mexe a câmera
            if (motor.LastLandingSpeed > 4.5f)
                dip = -Mathf.Lerp(0.03f, 0.13f, Mathf.InverseLerp(4.5f, 14f, motor.LastLandingSpeed));
        }

        void OnDeath()
        {
            if (deathStart >= 0f)
                return;
            deathStart = Time.unscaledTime;
            deathPitch = pitch;
            fallToFloor = motor == null || motor.IsGrounded;
            sprintArms?.PlayDeath();
        }

        void OnEnable()
        {
            look?.Enable();
            DeathScreen.Started += OnDeath;
            if (sprintArms != null)
                sprintArms.enabled = true;
            SetCursorLocked(!GamePause.IsPaused);
        }

        void OnDisable()
        {
            SetCursorLocked(false);
            DeathScreen.Started -= OnDeath;
            if (sprintArms == null)
                return;
            sprintArms.Hide();
            sprintArms.enabled = false;
        }

        void Update()
        {
            if (GamePause.IsPaused)
            {
                wasPaused = true;
                SetCursorLocked(false);
                return;
            }
            if (wasPaused)
            {
                wasPaused = false;
                SetCursorLocked(true);
                return;
            }
            if (look == null || Time.deltaTime <= 0f || deathStart >= 0f)
                return;

            bool pointer = look.activeControl?.device is Pointer;
            if (pointer && Cursor.lockState != CursorLockMode.Locked)
            {
                if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                    SetCursorLocked(true);
                return;
            }

            Vector2 delta = look.ReadValue<Vector2>();
            Vector2 step = pointer
                ? Vector2.Scale(delta, mouseSensitivity)
                : Vector2.Scale(delta, stickSensitivity) * Time.deltaTime;
            yaw += step.x;
            pitch = Mathf.Clamp(pitch - step.y, -pitchLimit, pitchLimit);
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        void LateUpdate()
        {
            if (character == null)
                return;
            Vector3 eye = character.center + Vector3.up * (character.height * 0.5f - eyeInset);
            dip = Mathf.SmoothDamp(dip, 0f, ref dipVelocity, 0.09f);
            transform.position = character.transform.TransformPoint(eye) + Vector3.up * dip;
            if (motor != null && !view.orthographic && !GamePause.IsPaused)
            {
                bool running = motor.IsSprinting && motor.HorizontalSpeed > motor.WalkSpeed * 0.55f;
                sprintFov = Mathf.MoveTowards(sprintFov, running ? 3f : 0f, 12f * Time.deltaTime);
                view.fieldOfView = normalFov + Mathf.Max(sprintFov, powerFov);
            }
            // O motor gira o corpo ao andar; a direção da visão permanece independente.
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            if (deathStart >= 0f)
                Fall(eye.y - (character.center.y - character.height * 0.5f));
        }

        // cai de cara: aceleração de gravidade, um quique curto ao bater e um tremor
        void Fall(float eyeHeight)
        {
            float t = (Time.unscaledTime - deathStart) / FallSeconds;
            float k = Mathf.Clamp01(t);
            float e = k * k;
            float bounce = t > 1f ? Mathf.Sin(Mathf.Clamp01((t - 1f) / 0.35f) * Mathf.PI) * 0.06f * Mathf.Exp(-(t - 1f) * 4f) : 0f;
            Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            float drop = fallToFloor ? (eyeHeight - 0.3f) * e - bounce : 0f;
            transform.position += Vector3.down * drop + forward * 0.45f * e;
            float shake = t > 1f ? Mathf.Exp(-(t - 1f) * 9f) * 2.2f : 0f;
            transform.rotation = Quaternion.Euler(Mathf.Lerp(deathPitch, 62f, e) + Mathf.Sin(t * 70f) * shake, yaw,
                Mathf.Lerp(0f, 14f, e) + Mathf.Cos(t * 55f) * shake);
            if (t >= 1f && !landed)
            {
                landed = true;
                if (fallToFloor) Dreamscape.Audio.GameAudio.Play("aterrissagem", null, 0.7f, 0f, true);
            }
        }

        static void SetCursorLocked(bool value)
        {
            Cursor.lockState = value ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !value;
        }
    }
}
