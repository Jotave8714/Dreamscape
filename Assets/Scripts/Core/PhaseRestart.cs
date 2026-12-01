using System.Collections;
using Dreamscape.Audio;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Dreamscape.Core
{
    /// <summary>
    /// Recomeço da fase depois de uma queda ou armadilha: um baque e a tela escurece rápido antes de recarregar,
    /// e clareia de novo na cena nova. Nos testes (cutscenes puladas) recarrega na hora, como antes.
    /// </summary>
    public sealed class PhaseRestart : MonoBehaviour
    {
        const float FadeOut = 0.28f, FadeIn = 0.35f;
        public static bool InProgress { get; private set; }
        static PhaseRestart current;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => InProgress = false;

        public static void Restart(Scene scene)
        {
            if (InProgress || scene.buildIndex < 0 || GameFlow.IsCrossingGate || Dreamscape.UI.ScreenCrack.IsPlaying) return;
            if (GameFlow.SkipCutscenes || Application.isBatchMode)
            {
                SceneManager.LoadScene(scene.buildIndex, LoadSceneMode.Single);
                return;
            }
            InProgress = true;
            var go = new GameObject("Recomeço da fase", typeof(Canvas), typeof(PhaseRestart));
            DontDestroyOnLoad(go);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1090;
            var veil = new GameObject("Véu", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            veil.transform.SetParent(go.transform, false);
            var r = veil.rectTransform;
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            veil.raycastTarget = false;
            veil.color = Color.clear;
            GameAudio.Play("aterrissagem", null, 0.7f, 0.02f);
            current = go.GetComponent<PhaseRestart>();
            current.StartCoroutine(current.Run(veil, scene.buildIndex));
        }

        IEnumerator Run(Image veil, int buildIndex)
        {
            Color ink = new Color(0.06f, 0.02f, 0.1f, 1f);
            for (float t = 0f; t < FadeOut; t += Time.unscaledDeltaTime)
            {
                veil.color = new Color(ink.r, ink.g, ink.b, t / FadeOut);
                yield return null;
            }
            veil.color = ink;
            GamePause.Resume();
            AsyncOperation load = SceneManager.LoadSceneAsync(buildIndex, LoadSceneMode.Single);
            if (load != null) yield return load;
            else SceneManager.LoadScene(buildIndex, LoadSceneMode.Single);
            if (current == this) InProgress = false;
            for (float t = 0f; t < FadeIn; t += Time.unscaledDeltaTime)
            {
                veil.color = new Color(ink.r, ink.g, ink.b, 1f - t / FadeIn);
                yield return null;
            }
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (current != this) return;
            current = null;
            InProgress = false;
        }
    }
}
