using System.IO;
using Dreamscape.Characters;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dreamscape.Core
{
    /// <summary>
    /// Navegação entre o menu, as fases e o encerramento. As fases seguem a ordem do build: a primeira é a primeira
    /// cena depois do menu e concluir uma fase carrega a cena seguinte. O encerramento fecha a sequência; cenas de
    /// demonstração ficam depois dele no build, fora do fluxo. Entrar numa fase com jogador salva o progresso.
    /// </summary>
    public static class GameFlow
    {
        public const string MenuScene = "MainMenu";
        public const string EndingScene = "PrototypeEnding";
        const string UnusedTemplateScene = "SampleScene"; // cena vazia do template da Unity
        public const string IntroScene = "Cutscene_Abertura";
        public const string FinalScene = "Cutscene_Final";

        /// <summary>Os testes automáticos pulam as cutscenes (vão direto da escolha para a fase ou o encerramento).</summary>
        public static bool SkipCutscenes;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCutsceneSkip()
        {
            SkipCutscenes = false;
            runStart = -1f; Restarts = 0; lastPhaseScene = null;
        }

        // estatísticas da partida atual (só existem se ela começou nesta sessão, por Novo Jogo)
        static float runStart = -1f;
        static string lastPhaseScene;
        public static int Restarts { get; private set; }
        /// <summary>Segundos desde o Novo Jogo, ou negativo se a partida veio de um save.</summary>
        public static float RunSeconds => runStart < 0f ? -1f : Time.realtimeSinceStartup - runStart;

        /// <summary>
        /// As 10 fases do jogo. As duas primeiras têm uma cena; as outras juntam duas cenas seguidas do build (duas
        /// partes): a porta da primeira parte leva à segunda e quem cai na segunda recomeça dela.
        /// </summary>
        static readonly string[][] Phases =
        {
            new[] { "DS07_Fase1_Jogavel" },
            new[] { "DS09_Fase2_Jogavel" },
            new[] { "Fase3_CorredorDasLuzes", "Fase4_BlocoDeAulas" },
            new[] { "Fase5_Laboratorio", "Fase6_OficinaDasSerras" },
            new[] { "Fase7_Despertar", "Fase8_SaguaoDosSussurros" },
            new[] { "Fase9_EstantesSemFim", "Fase10_EscadariaDeLivros" },
            new[] { "Fase11_SalaDeLeituraFlutuante", "Fase12_ArquivoDasLembrancas" },
            new[] { "Fase13_AlaProibida", "Fase14_TorreDoRelogio" },
            new[] { "Fase15_MarDePaginas", "Fase16_ObservatorioDosSonhos" },
            new[] { "Fase17_Despertar", "Fase18_JardimDasEntrelinhas" },
        };

        public static int PhaseCount => Phases.Length;

        /// <summary>Número da fase (1 a 10) e da parte (1 ou 2) de uma cena; falso para cenas fora das fases.</summary>
        public static bool PhaseInfo(string scene, out int phase, out int part, out int parts)
        {
            for (int i = 0; i < Phases.Length; i++)
            {
                int k = System.Array.IndexOf(Phases[i], scene);
                if (k < 0) continue;
                phase = i + 1; part = k + 1; parts = Phases[i].Length;
                return true;
            }
            phase = part = parts = 0;
            return false;
        }

        public static bool HasSave => SavedSceneAvailable(out _);
        public static bool CanStartNewGame => FirstPhase() != null;
        public static bool MenuAvailable => Application.CanStreamedLevelBeLoaded(MenuScene);
        public static bool IsCrossingGate => GateCrossing.InProgress;

        public static void NewGame()
        {
            string first = FirstPhase();
            if (first == null)
            {
                Debug.LogError("Dreamscape: nenhuma fase no build. Adicione as fases em Build Profiles.");
                return;
            }
            SaveSystem.Delete();
            runStart = Time.realtimeSinceStartup; Restarts = 0; lastPhaseScene = null;
            if (!SkipCutscenes && Application.CanStreamedLevelBeLoaded(IntroScene))
                LoadScene(IntroScene);
            else
                LoadScene(first);
        }

        /// <summary>Fim da cutscene de abertura: começa a primeira fase.</summary>
        public static void StartFirstPhase()
        {
            string first = FirstPhase();
            if (first != null)
            {
                // a abertura termina mergulhando no sonho: a travessia mostra o nome da primeira fase
                if (!SkipCutscenes && !IsCrossingGate) GateCrossing.StartCrossing(first);
                else LoadScene(first);
            }
            else if (MenuAvailable) LoadScene(MenuScene);
        }

        /// <summary>Fim da cutscene final: apaga o save e mostra o encerramento.</summary>
        public static void FinishGame()
        {
            SaveSystem.Delete();
            LoadScene(Application.CanStreamedLevelBeLoaded(EndingScene) ? EndingScene : MenuScene);
        }

        public static void Continue()
        {
            lastPhaseScene = null;
            if (SavedSceneAvailable(out string scene))
                LoadScene(scene);
        }

        public static void ReturnToMenu()
        {
            lastPhaseScene = null;
            LoadScene(MenuScene);
        }

        /// <summary>
        /// Conclui a fase ativa: carrega a próxima cena do build ou, sem próxima, o encerramento (ou o menu).
        /// Chegar ao encerramento apaga o save. Recusa durante a pausa ou para uma cena que não é a ativa.
        /// </summary>
        public static bool CompletePhase(Scene phase, string nextScene = null)
        {
            if (IsCrossingGate || PhaseRestart.InProgress || GamePause.IsPaused || phase != SceneManager.GetActiveScene())
                return false;

            string next = !string.IsNullOrEmpty(nextScene) && Application.CanStreamedLevelBeLoaded(nextScene)
                ? nextScene
                : NextInBuild(phase);
            if (next == null)
                next = Application.CanStreamedLevelBeLoaded(EndingScene) ? EndingScene : MenuAvailable ? MenuScene : null;
            if (next == null)
                return false;
            // depois da última fase vem a cutscene final, que leva ao encerramento
            if (next == EndingScene && !SkipCutscenes && Application.CanStreamedLevelBeLoaded(FinalScene))
                next = FinalScene;

            GateCrossing.StartCrossing(next);
            return true;
        }

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>Verdadeiro para cenas jogáveis (fora menu, template e encerramento) presentes no build.</summary>
        public static bool IsPhase(string scene) =>
            !string.IsNullOrEmpty(scene) && scene != MenuScene && scene != UnusedTemplateScene && scene != EndingScene &&
            !scene.StartsWith("Cutscene_") &&
            Application.CanStreamedLevelBeLoaded(scene);

        static void LoadScene(string scene)
        {
            GamePause.Resume();
            SceneManager.LoadScene(scene, LoadSceneMode.Single);
        }

        static string NextInBuild(Scene phase)
        {
            int next = phase.buildIndex + 1;
            if (phase.buildIndex < 0 || next >= SceneManager.sceneCountInBuildSettings)
                return null;
            return SceneName(next);
        }

        static bool SavedSceneAvailable(out string scene)
        {
            scene = SaveSystem.LoadScene();
            // o save pode apontar para uma fase que saiu do build numa versão nova do jogo
            return IsPhase(scene);
        }

        static string FirstPhase()
        {
            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
            {
                string name = SceneName(i);
                if (name == EndingScene)
                    return null;
                if (name != MenuScene && name != UnusedTemplateScene && !name.StartsWith("Cutscene_"))
                    return name;
            }
            return null;
        }

        static string SceneName(int buildIndex) =>
            Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(buildIndex));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single)
                return;

            if (scene.name == EndingScene && GateCrossing.Destination == EndingScene)
                SaveSystem.Delete();
            else if (IsPhase(scene.name) && Object.FindAnyObjectByType<PlayerInputController>() != null)
            {
                if (scene.name == lastPhaseScene) Restarts++;
                lastPhaseScene = scene.name;
                SaveSystem.SaveScene(scene.name);
            }
        }
    }
}
