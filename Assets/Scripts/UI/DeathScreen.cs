using System;
using System.Collections;
using Dreamscape.Audio;
using Dreamscape.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Dreamscape.UI
{
    /// <summary>
    /// Morte por armadilha ou queda: som grave, clarão vermelho com vinheta e câmera lenta (~1 s), a tela
    /// escurece, a fase recarrega e a imagem volta do preto. Anima em tempo real e devolve o tempo normal
    /// antes de chamar <c>reload</c>.
    /// </summary>
    public sealed class DeathScreen : MonoBehaviour
    {
        public const float FlashSeconds = 0.12f, SlowSeconds = 0.8f, DarkenSeconds = 0.35f, RevealSeconds = 0.45f;
        const float SlowMotion = 0.25f;

        public static bool IsPlaying { get; private set; }

        /// <summary>Avisado quando a morte começa: o jogador perde o controle e a câmera desaba no chão.</summary>
        public static event Action Started;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            IsPlaying = false;
            Started = null;
        }

        static Texture2D vignette;

        RawImage red, edges, black;

        public static void Play(Action reload)
        {
            if (IsPlaying || ScreenCrack.IsPlaying) return;
            var go = new GameObject("Tela de morte");
            DontDestroyOnLoad(go);
            go.AddComponent<DeathScreen>().Begin(reload);
        }

        void Begin(Action reload)
        {
            IsPlaying = true;
            GameAudio.Play("morte", null, 0.75f, 0.03f, true);
            Build();
            Started?.Invoke();
            StartCoroutine(Run(reload));
        }

        IEnumerator Run(Action reload)
        {
            Time.timeScale = SlowMotion;

            // clarão
            for (float t = 0f; t < FlashSeconds; t += Time.unscaledDeltaTime)
            {
                float k = t / FlashSeconds;
                Alpha(red, Mathf.Lerp(0f, 0.45f, k));
                Alpha(edges, k);
                yield return null;
            }

            // câmera lenta com o vermelho baixando e a vinheta pulsando
            for (float t = 0f; t < SlowSeconds; t += Time.unscaledDeltaTime)
            {
                float k = t / SlowSeconds;
                Alpha(red, Mathf.Lerp(0.45f, 0.1f, k));
                Alpha(edges, 0.85f + 0.15f * Mathf.Sin(t * 18f));
                yield return null;
            }

            // escurece
            for (float t = 0f; t < DarkenSeconds; t += Time.unscaledDeltaTime)
            {
                Alpha(black, t / DarkenSeconds);
                yield return null;
            }
            Alpha(black, 1f);

            if (GamePause.IsPaused) GamePause.Resume();
            Time.timeScale = 1f;
            reload?.Invoke();
            yield return null;
            Alpha(red, 0f);
            Alpha(edges, 0f);

            // a fase nova aparece do preto
            for (float t = 0f; t < RevealSeconds; t += Time.unscaledDeltaTime)
            {
                Alpha(black, 1f - t / RevealSeconds);
                yield return null;
            }
            IsPlaying = false;
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (IsPlaying)
            {
                IsPlaying = false;
                if (Time.timeScale == SlowMotion) Time.timeScale = 1f;
            }
        }

        void Build()
        {
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 31999;
            red = Layer(canvasGo.transform, "Clarão", new Color(0.75f, 0.02f, 0.02f), null);
            edges = Layer(canvasGo.transform, "Vinheta", new Color(0.25f, 0f, 0f), Vignette());
            black = Layer(canvasGo.transform, "Escuro", Color.black, null);
        }

        static RawImage Layer(Transform parent, string name, Color color, Texture texture)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<RawImage>();
            img.raycastTarget = false;
            img.texture = texture;
            color.a = 0f;
            img.color = color;
            return img;
        }

        static void Alpha(RawImage img, float a)
        {
            Color c = img.color;
            c.a = Mathf.Clamp01(a);
            img.color = c;
        }

        // bordas escuras, centro transparente
        static Texture2D Vignette()
        {
            if (vignette != null) return vignette;
            const int size = 128;
            vignette = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / 1.41421f;
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1f, d));
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            vignette.SetPixels32(px);
            vignette.Apply();
            return vignette;
        }
    }
}
