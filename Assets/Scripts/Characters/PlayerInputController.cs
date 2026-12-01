using Dreamscape.Core;
using Dreamscape.Phases;
using Dreamscape.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Dreamscape.Characters
{
    /// <summary>
    /// Lê o Input System (mapa "Player" do InputSystem_Actions) e comanda o <see cref="CharacterMotor"/>
    /// do protagonista. O movimento é relativo à câmera.
    /// Teclado: WASD anda, Shift corre, C agacha, Espaço pula, botão esquerdo do mouse dá soco.
    /// Controle: analógico esquerdo, L3, B/Círculo, A/X.
    /// </summary>
    [RequireComponent(typeof(CharacterMotor))]
    [DisallowMultipleComponent]
    public class PlayerInputController : MonoBehaviour
    {
        [Tooltip("Vazio = ações project-wide (Project Settings > Input System Package).")]
        [SerializeField] InputActionAsset actions;
        [SerializeField] string actionMap = "Player";
        [Tooltip("Vazio = Camera.main.")]
        [SerializeField] Transform cameraTransform;
        [Tooltip("Vazio = Resources/ProtagonistAnimator.")]
        [SerializeField] RuntimeAnimatorController animatorController;

        [Header("Preferências")]
        [Tooltip("Agachar alterna ao apertar (desligado = segurar).")]
        [SerializeField] bool toggleCrouch = true;
        [Tooltip("Correr alterna ao apertar (desligado = segurar). Desliga sozinho ao parar.")]
        [SerializeField] bool toggleSprint;

        CharacterMotor motor;
        InputActionMap map;
        InputAction move, sprint, crouch, jump, interact, attack;
        PlayerPunch punch;
        bool crouchToggled, sprintToggled;
        bool inputEnabled = true;
        bool CanReadInput => inputEnabled && !GameFlow.IsCrossingGate;

        public CharacterMotor Motor => motor;

        void Awake()
        {
            motor = GetComponent<CharacterMotor>();
            // corrida sem limite de estamina (decisão de design); o motor ainda suporta estamina se for preciso
            AssignAnimatorController();
            InputActionAsset asset = actions != null ? actions : InputSystem.actions;
            if (asset == null)
            {
                Debug.LogError($"{name}: nenhum InputActionAsset configurado nem ações project-wide.", this);
                enabled = false;
                return;
            }
            map = asset.FindActionMap(actionMap, true);
            move = map.FindAction("Move", true);
            sprint = map.FindAction("Sprint", true);
            crouch = map.FindAction("Crouch", true);
            jump = map.FindAction("Jump", true);
            interact = map.FindAction("Interact");
            attack = map.FindAction("Attack");
            punch = PlayerPunch.For(gameObject);
        }

        // feito aqui, e não na cena, para valer em todas as fases sem editar os arquivos .unity
        void AssignAnimatorController()
        {
            Animator animator = GetComponentInChildren<Animator>();
            if (animator == null || animator.runtimeAnimatorController != null)
                return;
            animator.runtimeAnimatorController = animatorController != null
                ? animatorController
                : Resources.Load<RuntimeAnimatorController>("ProtagonistAnimator");
        }

        void OnEnable()
        {
            if (map == null)
                return;
            map.Enable();
            jump.performed += OnJump;
            crouch.performed += OnCrouch;
            sprint.performed += OnSprint;
            if (interact != null)
                interact.performed += OnInteract;
            if (attack != null)
                attack.performed += OnAttack;
            DeathScreen.Started += OnDeath;
        }

        void OnDisable()
        {
            if (map == null)
                return;
            jump.performed -= OnJump;
            crouch.performed -= OnCrouch;
            sprint.performed -= OnSprint;
            if (interact != null)
                interact.performed -= OnInteract;
            if (attack != null)
                attack.performed -= OnAttack;
            DeathScreen.Started -= OnDeath;
            StopMotor();
        }

        /// <summary>Liga/desliga o controle do jogador (menus, diálogos, cutscenes).</summary>
        public void SetInputEnabled(bool value)
        {
            inputEnabled = value;
            if (!value)
                StopMotor();
        }

        void Update()
        {
            if (!CanReadInput)
                return;

            Vector2 input = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f);
            motor.SetMoveInput(CameraRelative(input));

            if (input.sqrMagnitude < 0.01f || motor.IsSprintExhausted)
                sprintToggled = false;
            motor.SetSprint(toggleSprint ? sprintToggled : sprint.IsPressed());
            motor.SetCrouch(toggleCrouch ? crouchToggled : crouch.IsPressed());
        }

        Vector3 CameraRelative(Vector2 input)
        {
            Transform cam = cameraTransform != null ? cameraTransform : Camera.main != null ? Camera.main.transform : null;
            if (cam == null)
                return new Vector3(input.x, 0f, input.y);

            Vector3 forward = Vector3.ProjectOnPlane(cam.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.0001f) // câmera olhando reto para baixo
                forward = Vector3.ProjectOnPlane(cam.up, Vector3.up);
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            return forward * input.y + right * input.x;
        }

        void OnJump(InputAction.CallbackContext _)
        {
            if (!CanReadInput)
                return;
            if (crouchToggled)
            {
                crouchToggled = false; // pular levanta
                return;
            }
            motor.RequestJump();
        }

        void OnCrouch(InputAction.CallbackContext _)
        {
            if (!CanReadInput || !toggleCrouch)
                return;
            crouchToggled = !crouchToggled;
            if (crouchToggled)
                sprintToggled = false;
        }

        void OnSprint(InputAction.CallbackContext _)
        {
            if (!CanReadInput)
                return;
            crouchToggled = false; // correr levanta
            if (toggleSprint)
                sprintToggled = !sprintToggled;
        }

        void OnInteract(InputAction.CallbackContext _)
        {
            if (!CanReadInput || GamePause.IsPaused)
                return;

            Transform view = cameraTransform != null ? cameraTransform : Camera.main?.transform;
            if (view != null && Physics.Raycast(view.position, view.forward, out RaycastHit hit, 2.5f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                hit.collider.TryGetComponent(out PhaseRoomDoor door))
                door.Open();
        }

        void OnAttack(InputAction.CallbackContext context)
        {
            if (!CanReadInput || GamePause.IsPaused)
                return;
            // com o mouse solto, o primeiro clique só prende o cursor na janela (ver FirstPersonCamera)
            if (context.control?.device is Pointer && Cursor.lockState != CursorLockMode.Locked)
                return;
            punch.TryPunch(cameraTransform != null ? cameraTransform : Camera.main?.transform);
        }

        void OnDeath() => SetInputEnabled(false);

        void StopMotor()
        {
            if (motor == null)
                return;
            motor.SetMoveInput(Vector3.zero);
            motor.SetSprint(false);
            motor.ClearJumpRequest();
        }
    }
}
