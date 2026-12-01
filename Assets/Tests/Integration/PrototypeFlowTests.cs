#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using Dreamscape.CameraSystem;
using Dreamscape.Characters;
using Dreamscape.Core;
using Dreamscape.PowerUps;
using Dreamscape.Phases;
using Dreamscape.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Dreamscape.Tests
{
    public sealed class PrototypeFlowTests
    {
        const string FirstPhase = "DS07_Fase1_Jogavel";
        const string SecondPhase = "DS09_Fase2_Jogavel";
        const string ThirdPhase = "Fase3_CorredorDasLuzes";
        const string LastPhase = "Fase18_JardimDasEntrelinhas";

        byte[] originalSave;
        string savePath;
        Keyboard keyboard;
        InputSettings.BackgroundBehavior previousBackground;
        InputSettings.EditorInputBehaviorInPlayMode previousEditorInput;
        float previousCaptureDeltaTime;

        [OneTimeSetUp]
        public void PreserveSave()
        {
            savePath = Path.Combine(Application.persistentDataPath, "save.json");
            originalSave = File.Exists(savePath) ? File.ReadAllBytes(savePath) : null;
        }

        [OneTimeTearDown]
        public void RestoreSave()
        {
            if (originalSave != null)
                File.WriteAllBytes(savePath, originalSave);
            else
                File.Delete(savePath);
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GamePause.Resume();
            SaveSystem.Delete();
            previousCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            previousBackground = InputSystem.settings.backgroundBehavior;
            previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>();
            if (!Application.isBatchMode)
                EditorApplication.ExecuteMenuItem("Window/General/Game");
            yield return Load(GameFlow.MenuScene);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GamePause.Resume();
            yield return Load(GameFlow.MenuScene);
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = previousBackground;
            InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
            Time.captureDeltaTime = previousCaptureDeltaTime;
        }

        [UnityTest]
        public IEnumerator MenuStartsFirstPhaseWithoutSkippingIt()
        {
            yield return OpenMainMenu();
            Button start = Object.FindAnyObjectByType<MainMenu>().GetComponentsInChildren<Button>(true)
                .Single(button => button.name == "NOVO JOGO");
            Assert.That(start.interactable, Is.True);
            start.onClick.Invoke();
            yield return WaitForScene(FirstPhase);
            Assert.That(SaveSystem.LoadScene(), Is.EqualTo(FirstPhase));
            yield return new WaitForSeconds(0.2f);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(FirstPhase));
        }

        [UnityTest]
        public IEnumerator BothPhasesHavePlayerExitFallZoneAndTheirOwnPower()
        {
            foreach (string phase in new[] { FirstPhase, SecondPhase })
            {
                yield return Load(phase);
                Assert.That(Object.FindObjectsByType<PlayerInputController>().Length, Is.EqualTo(1));
                Assert.That(Object.FindAnyObjectByType<MoemaCompanion>(), Is.Null, phase);
                Assert.That(Object.FindObjectsByType<PhaseGoal>().Length, Is.EqualTo(1));
                Assert.That(Object.FindAnyObjectByType<PhaseGoal>().GetComponent<Collider>().isTrigger, Is.True);
                Assert.That(Object.FindAnyObjectByType<PhaseFallZone>().GetComponent<BoxCollider>().isTrigger, Is.True);
                Assert.That(Object.FindObjectsByType<Camera>().Count(camera => camera.enabled), Is.EqualTo(1));
                Assert.That(Object.FindObjectsByType<PowerUpPickup>().Length, Is.EqualTo(1));
                Assert.That(phase == FirstPhase
                    ? Object.FindAnyObjectByType<DoubleJumpPickup>() != null
                    : Object.FindAnyObjectByType<SpeedPickup>() != null, Is.True);
            }
        }

        [UnityTest]
        public IEnumerator BothPhaseCamerasFollowCrouchTeleportAndPauseInFirstPerson()
        {
            foreach (string phase in new[] { FirstPhase, SecondPhase })
            {
                yield return Load(phase);
                PlayerInputController player = Object.FindAnyObjectByType<PlayerInputController>();
                Camera camera = Camera.main;
                Assert.That(camera.GetComponent<FirstPersonCamera>(), Is.Not.Null, phase);
                Assert.That(Object.FindObjectsByType<ThirdPersonCamera>(), Is.Empty, phase);
                Assert.That(camera.transform.IsChildOf(player.transform), Is.True, phase);
                player.SetInputEnabled(false);
                CharacterController controller = player.GetComponent<CharacterController>();
                float standingEye = camera.transform.position.y - player.transform.position.y;
                player.Motor.SetCrouch(true);
                yield return new WaitForSeconds(0.4f);
                Assert.That(camera.transform.position.y - player.transform.position.y, Is.LessThan(standingEye - 0.5f), phase);
                AssertCameraAtEyes(camera, controller);

                Vector3 destination = player.transform.position + Vector3.right * 0.5f;
                player.Motor.Teleport(destination, Quaternion.Euler(0f, 90f, 0f));
                yield return null;
                yield return null;
                AssertCameraAtEyes(camera, controller);

                GamePause.Pause();
                Vector3 position = camera.transform.position;
                Quaternion rotation = camera.transform.rotation;
                yield return new WaitForSecondsRealtime(0.1f);
                Assert.That(Vector3.Distance(camera.transform.position, position), Is.LessThan(0.001f), phase);
                Assert.That(Quaternion.Angle(camera.transform.rotation, rotation), Is.LessThan(0.001f), phase);
                Assert.That(Cursor.lockState, Is.EqualTo(CursorLockMode.None), phase);
                GamePause.Resume();
                yield return null;
                yield return null;
                Assert.That(Cursor.lockState, Is.EqualTo(CursorLockMode.Locked), phase);
            }
        }

        static void AssertCameraAtEyes(Camera camera, CharacterController controller)
        {
            Vector3 eye = controller.transform.TransformPoint(controller.center + Vector3.up * (controller.height * 0.5f - 0.12f));
            Assert.That(Vector3.Distance(camera.transform.position, eye), Is.LessThan(0.001f));
        }

        [UnityTest]
        public IEnumerator NonPlayerCannotActivateTheExit()
        {
            yield return Load(FirstPhase);
            var other = new GameObject("Personagem sem controles", typeof(CharacterController));
            other.transform.position = ExitPosition();
            other.GetComponent<CharacterController>().Move(Vector3.down * 0.01f);
            yield return new WaitForSeconds(0.2f);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(FirstPhase));
        }

        [UnityTest]
        public IEnumerator SprintStaminaCapsRunningAndRecoversWithSubtleFov()
        {
            yield return Load(FirstPhase);
            CharacterMotor motor = PlayerMotor();
            Camera camera = Camera.main;
            float normalFov = camera.fieldOfView;
            Transform hud = motor.transform.Find("Estamina");
            var visibility = hud.GetComponent<CanvasGroup>();
            var fill = (RectTransform)hud.Find("Trilho/Preenchimento");
            Assert.That(visibility.alpha, Is.Zero);
            Assert.That(hud.GetComponentsInChildren<Text>(true), Is.Empty);

            Keys(Key.A, Key.LeftShift);
            yield return new WaitForSeconds(0.45f);
            Assert.That(camera.fieldOfView - normalFov, Is.InRange(2f, 3.1f));
            Assert.That(visibility.alpha, Is.GreaterThan(0.9f));
            Assert.That(fill.anchorMax.x, Is.EqualTo(motor.SprintStamina).Within(0.01f));

            yield return new WaitForSeconds(2.05f);
            Keys(Key.D, Key.LeftShift);
            yield return new WaitForSeconds(2.28f);
            Assert.That(motor.IsSprinting, Is.True);
            yield return new WaitForSeconds(0.35f);
            Assert.That(motor.IsSprinting, Is.False);
            Assert.That(motor.SprintStamina, Is.LessThan(0.02f));

            yield return new WaitForSeconds(0.95f);
            Assert.That(motor.IsSprinting, Is.False, "Segurar Shift não deve relançar a corrida.");
            Assert.That(motor.SprintStamina, Is.GreaterThan(0.15f));
            Assert.That(camera.fieldOfView, Is.EqualTo(normalFov).Within(0.05f));

            Keys();
            yield return new WaitForSeconds(1.7f);
            Assert.That(motor.SprintStamina, Is.EqualTo(1f));
            Assert.That(visibility.alpha, Is.LessThan(0.05f));
            Keys(Key.A, Key.LeftShift);
            yield return new WaitForSeconds(0.3f);
            Assert.That(motor.IsSprinting, Is.True);
        }

        [UnityTest]
        public IEnumerator SprintArmsAlternateOnlyWhileRunningAndHideAfterRelease()
        {
            yield return Load(FirstPhase);
            Transform camera = Object.FindAnyObjectByType<FirstPersonCamera>().transform;
            Transform left = camera.Find("Braço esquerdo");
            Transform right = camera.Find("Braço direito");
            Assert.That(left.gameObject.activeSelf || right.gameObject.activeSelf, Is.False);

            Keys(Key.LeftShift);
            yield return new WaitForSeconds(0.2f);
            Assert.That(left.gameObject.activeSelf || right.gameObject.activeSelf, Is.False);

            Keys(Key.A, Key.LeftShift);
            yield return new WaitForSeconds(0.16f);
            Assert.That(PlayerMotor().IsSprinting, Is.True);
            Assert.That(left.gameObject.activeSelf && right.gameObject.activeSelf, Is.True);
            Transform leftWrist = left.Find("Pulso");
            Transform rightWrist = right.Find("Pulso");
            float minDifference = 0f;
            float maxDifference = 0f;
            for (int i = 0; i < 38; i++)
            {
                float difference = leftWrist.localPosition.z - rightWrist.localPosition.z;
                minDifference = Mathf.Min(minDifference, difference);
                maxDifference = Mathf.Max(maxDifference, difference);
                yield return null;
            }
            Assert.That(minDifference, Is.LessThan(-0.07f));
            Assert.That(maxDifference, Is.GreaterThan(0.07f));
            Assert.That(left.GetComponentsInChildren<Collider>().Length, Is.Zero);
            Keys(Key.A);
            yield return new WaitForSeconds(0.2f);
            Assert.That(left.gameObject.activeSelf || right.gameObject.activeSelf, Is.False);
        }

        [UnityTest]
        public IEnumerator InteractOpensTheRoomDoorOnlyWhenAimedWithinReach()
        {
            yield return Load(FirstPhase);
            var door = Object.FindAnyObjectByType<PhaseRoomDoor>();
            var target = door.GetComponent<Collider>().bounds.center;
            var view = Camera.main.transform;
            Assert.That(door.IsOpen, Is.False);
            view.rotation = Quaternion.LookRotation(target - view.position);
            Keys(Key.E);
            InputSystem.Update();
            yield return new WaitForSeconds(0.65f);
            Assert.That(door.IsOpen, Is.False);
            Keys();
            InputSystem.Update();

            PlayerMotor().Teleport(new Vector3(target.x + 1f, 0f, target.z), Quaternion.identity);
            yield return null;
            view.rotation = Quaternion.LookRotation(target - view.position);
            Keys(Key.E);
            InputSystem.Update();
            yield return new WaitForSeconds(0.65f);
            Assert.That(door.IsOpen, Is.True);
        }

        [UnityTest]
        public IEnumerator FirstExitLoadsSecondPhaseWithFreshPlayerAndCheckpoint()
        {
            yield return Load(FirstPhase);
            yield return Collect<DoubleJumpPickup>();
            Assert.That(PlayerMotor().MaxAirJumps, Is.EqualTo(1));
            PlayerMotor().Teleport(ExitPosition(), Quaternion.identity);
            float deadline = Time.realtimeSinceStartup + 2f;
            while (!GameFlow.IsCrossingGate && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(GameFlow.IsCrossingGate, Is.True);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(FirstPhase));
            Assert.That(SaveSystem.LoadScene(), Is.EqualTo(FirstPhase));
            Assert.That(GameFlow.CompletePhase(SceneManager.GetActiveScene()), Is.False);
            deadline = Time.realtimeSinceStartup + 5f;
            while (SceneManager.GetActiveScene().name != SecondPhase && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(SecondPhase));
            Assert.That(GamePause.IsPaused, Is.True, "A fase seguinte aguarda o fim do fade para iniciar.");
            yield return WaitForScene(SecondPhase);
            Assert.That(GamePause.IsPaused, Is.False);
            Assert.That(PlayerMotor().MaxAirJumps, Is.Zero);
            Assert.That(PlayerMotor().SpeedMultiplier, Is.EqualTo(1f));
            Assert.That(SaveSystem.LoadScene(), Is.EqualTo(SecondPhase));
        }

        [UnityTest]
        public IEnumerator SecondExitLoadsThirdPhaseWithoutSpeedAndCheckpoint()
        {
            yield return Load(SecondPhase);
            yield return Collect<SpeedPickup>();
            Assert.That(PlayerMotor().SpeedMultiplier, Is.EqualTo(1.5f));
            PlayerMotor().Teleport(ExitPosition(), Quaternion.identity);
            yield return WaitForScene(ThirdPhase);
            Assert.That(PlayerMotor().SpeedMultiplier, Is.EqualTo(1f));
            Assert.That(SaveSystem.LoadScene(), Is.EqualTo(ThirdPhase));
        }

        [UnityTest]
        public IEnumerator CampaignPortalsLeadFromPhaseThreeToPhaseFive()
        {
            const string fourth = "Fase4_BlocoDeAulas";
            const string fifth = "Fase5_Laboratorio";
            yield return Load(ThirdPhase);

            foreach (string scene in new[] { fourth, fifth })
            {
                var exit = Object.FindAnyObjectByType<PhaseGoal>();
                Assert.That(exit, Is.Not.Null);
                PlayerMotor().Teleport(ExitPosition(), Quaternion.identity);
                yield return WaitForScene(scene);
                Assert.That(Object.FindAnyObjectByType<PlayerInputController>(), Is.Not.Null);
                Assert.That(Object.FindAnyObjectByType<PhaseFallZone>(), Is.Not.Null);
                Assert.That(Object.FindAnyObjectByType<MoemaCompanion>(), Is.Null);
                Assert.That(SaveSystem.LoadScene(), Is.EqualTo(scene));
            }
        }

        [UnityTest]
        public IEnumerator FinalExitShowsEndingAndPlayAgainStartsFresh()
        {
            yield return Load(LastPhase);
            PlayerMotor().Teleport(ExitPosition(), Quaternion.identity);
            yield return WaitForScene(GameFlow.EndingScene);
            Assert.That(Object.FindAnyObjectByType<PlayerInputController>(), Is.Null);
            Assert.That(Object.FindAnyObjectByType<PrototypeEnding>(), Is.Not.Null);
            Assert.That(SaveSystem.LoadScene(), Is.Null);
            Assert.That(GameFlow.HasSave, Is.False);
            EndingButton("NewGame").onClick.Invoke();
            yield return WaitForScene(FirstPhase);
            Assert.That(PlayerMotor().SpeedMultiplier, Is.EqualTo(1f));
            Assert.That(PlayerMotor().MaxAirJumps, Is.Zero);
        }

        [UnityTest]
        public IEnumerator EndingMenuButtonReturnsToMenuWithoutAContinueSave()
        {
            yield return Load(LastPhase);
            PlayerMotor().Teleport(ExitPosition(), Quaternion.identity);
            yield return WaitForScene(GameFlow.EndingScene);
            EndingButton("MainMenu").onClick.Invoke();
            yield return WaitForScene(GameFlow.MenuScene);
            Assert.That(GameFlow.HasSave, Is.False);
            yield return OpenMainMenu();
            Button resume = Object.FindAnyObjectByType<MainMenu>().GetComponentsInChildren<Button>(true)
                .Single(button => button.name == "CONTINUAR");
            Assert.That(resume.interactable, Is.False);
        }

        [UnityTest]
        public IEnumerator ContinueAcceptsOnlyPlayablePhases()
        {
            foreach (string invalid in new[] { GameFlow.MenuScene, GameFlow.EndingScene, "SampleScene", "CenaRemovida" })
            {
                SaveSystem.SaveScene(invalid);
                Assert.That(GameFlow.HasSave, Is.False);
                GameFlow.Continue();
                yield return null;
                Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(GameFlow.MenuScene));
            }
            SaveSystem.SaveScene(SecondPhase);
            Assert.That(GameFlow.HasSave, Is.True);
            GameFlow.Continue();
            yield return WaitForScene(SecondPhase);
            Assert.That(PlayerMotor().MaxAirJumps, Is.Zero);
            Assert.That(PlayerMotor().SpeedMultiplier, Is.EqualTo(1f));
        }

        [UnityTest]
        public IEnumerator FiveDeathsRestorePhaseTwoPowerAndSpawn()
        {
            yield return Load(SecondPhase);
            Vector3 spawn = Object.FindAnyObjectByType<PlayerInputController>().transform.position;
            for (int attempt = 0; attempt < 5; attempt++)
            {
                yield return Collect<SpeedPickup>();
                Assert.That(PlayerMotor().SpeedMultiplier, Is.EqualTo(1.5f));
                PlayerInputController oldPlayer = Object.FindAnyObjectByType<PlayerInputController>();
                Vector3 fall = Object.FindAnyObjectByType<PhaseFallZone>().GetComponent<BoxCollider>().bounds.center;
                oldPlayer.Motor.Teleport(fall, Quaternion.identity);
                float deadline = Time.realtimeSinceStartup + 5f;
                while (oldPlayer != null && Time.realtimeSinceStartup < deadline)
                    yield return null;
                Assert.That(oldPlayer == null, Is.True, "A zona de queda deve recarregar a fase.");
                yield return null;
                Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(SecondPhase));
                Assert.That(PlayerMotor().SpeedMultiplier, Is.EqualTo(1f));
                Assert.That(PlayerMotor().MaxAirJumps, Is.Zero);
                Assert.That(Object.FindAnyObjectByType<SpeedPickup>(), Is.Not.Null);
                Assert.That(Vector3.Distance(PlayerMotor().transform.position, spawn), Is.LessThan(0.2f));
            }
        }

        [UnityTest]
        public IEnumerator PauseMenuButtonsRespondToMouseAndRestartTheCurrentPhase()
        {
            yield return Load(FirstPhase);
            var oldPlayer = Object.FindAnyObjectByType<PlayerInputController>();
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                yield return OpenPauseWithKeyboard();
                yield return ClickPauseButton(mouse, "Continuar");
                Assert.That(GamePause.IsPaused, Is.False);
                Assert.That(Object.FindAnyObjectByType<PlayerInputController>(), Is.SameAs(oldPlayer));

                oldPlayer.Motor.SetMaxAirJumps(1);
                yield return OpenPauseWithKeyboard();
                yield return ClickPauseButton(mouse, "Reiniciar fase");
                float deadline = Time.realtimeSinceStartup + 5f;
                while (oldPlayer != null && Time.realtimeSinceStartup < deadline)
                    yield return null;
                Assert.That(oldPlayer == null, Is.True, "O clique deve recarregar a mesma fase.");
                Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(FirstPhase));
                Assert.That(PlayerMotor().MaxAirJumps, Is.Zero);
                Assert.That(GamePause.IsPaused, Is.False);

                yield return OpenPauseWithKeyboard();
                yield return ClickPauseButton(mouse, "Menu principal");
                yield return WaitForScene(GameFlow.MenuScene);
                Assert.That(GamePause.IsPaused, Is.False);
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
            }
        }

        IEnumerator OpenPauseWithKeyboard()
        {
            Keys(Key.Escape);
            yield return null;
            Keys();
            yield return null;
            Assert.That(GamePause.IsPaused, Is.True);
            Assert.That(Cursor.lockState, Is.EqualTo(CursorLockMode.None));
        }

        static IEnumerator ClickPauseButton(Mouse mouse, string name)
        {
            var menu = Object.FindAnyObjectByType<PauseMenu>();
            var button = menu.GetComponentsInChildren<Button>().Single(item => item.name == name);
            Canvas.ForceUpdateCanvases();
            Vector2 point = RectTransformUtility.WorldToScreenPoint(null, button.transform.position);
            var hits = new System.Collections.Generic.List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
            Assert.That(hits.Count > 0 ? hits[0].gameObject.GetComponentInParent<Button>() : null, Is.SameAs(button));
            var pointer = new MouseState { position = point };
            var press = new MouseState { position = point }.WithButton(MouseButton.Left);
            mouse.MakeCurrent();
            InputSystem.QueueStateEvent(mouse, pointer);
            InputSystem.Update();
            yield return null;
            InputSystem.QueueStateEvent(mouse, press);
            InputSystem.Update();
            Assert.That(mouse.leftButton.isPressed, Is.True);
            yield return null;
            InputSystem.QueueStateEvent(mouse, pointer);
            InputSystem.Update();
            Assert.That(mouse.leftButton.isPressed, Is.False);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator PauseBlocksExitAndReturningToMenuRestoresTimeAndAudio()
        {
            yield return Load(SecondPhase);
            Keys(Key.Escape);
            yield return null;
            yield return null;
            Keys();
            yield return null;
            Assert.That(GamePause.IsPaused, Is.True);
            Assert.That(GameFlow.CompletePhase(SceneManager.GetActiveScene()), Is.False);
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(SecondPhase));
            GameFlow.ReturnToMenu();
            yield return WaitForScene(GameFlow.MenuScene);
            Assert.That(GamePause.IsPaused, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(AudioListener.pause, Is.False);
            Assert.That(Object.FindAnyObjectByType<PauseMenu>().transform.Find("Painel").gameObject.activeSelf, Is.False);
            GameFlow.NewGame();
            yield return WaitForScene(FirstPhase);
            Assert.That(PlayerMotor().SpeedMultiplier, Is.EqualTo(1f));
        }

        IEnumerator OpenMainMenu()
        {
            Keys(Key.F6);
            yield return null;
            yield return null;
            Keys();
            yield return null;
        }

        static IEnumerator Collect<T>() where T : PowerUpPickup
        {
            T pickup = Object.FindAnyObjectByType<T>();
            Assert.That(pickup, Is.Not.Null);
            PlayerMotor().Teleport(pickup.GetComponent<Collider>().bounds.center - Vector3.up * 0.5f, Quaternion.identity);
            yield return new WaitForSeconds(0.12f);
            Assert.That(pickup.gameObject.activeSelf, Is.False, "O jogador deve coletar pelo trigger real.");
        }

        static CharacterMotor PlayerMotor() => Object.FindAnyObjectByType<PlayerInputController>().Motor;

        static Vector3 ExitPosition() => Object.FindAnyObjectByType<PhaseGoal>().GetComponent<Collider>().bounds.center - Vector3.up * 0.8f;

        static Button EndingButton(string name) => Object.FindAnyObjectByType<PrototypeEnding>()
            .GetComponentsInChildren<Button>().Single(button => button.name == name);

        static IEnumerator Load(string scene)
        {
            yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            yield return null;
        }

        static IEnumerator WaitForScene(string scene)
        {
            float deadline = Time.realtimeSinceStartup + 5f;
            while ((SceneManager.GetActiveScene().name != scene || GameFlow.IsCrossingGate) &&
                   Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(scene));
            Assert.That(GameFlow.IsCrossingGate, Is.False);
            yield return null;
        }

        void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
    }
}
#endif
