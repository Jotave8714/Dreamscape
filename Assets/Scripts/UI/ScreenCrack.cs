using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Dreamscape.UI
{
    /// <summary>
    /// A tela "racha como vidro" e cai em cacos (~1,4 s) antes de recomeçar a fase. Congela o jogo
    /// (Time.timeScale = 0) e anima em tempo real; devolve o tempo normal antes de chamar <c>onDone</c>.
    /// </summary>
    public sealed class ScreenCrack : MonoBehaviour
    {
        public const float CrackSeconds = 0.28f, HoldSeconds = 0.18f, FallSeconds = 0.95f;
        public static bool IsPlaying { get; private set; }

        Action onDone;
        Texture2D shot;

        public static void Play(Action onDone)
        {
            if (IsPlaying) return;
            var go = new GameObject("Tela rachando");
            go.AddComponent<ScreenCrack>().Begin(onDone);
        }

        void Begin(Action done)
        {
            IsPlaying = true;
            onDone = done;
            Dreamscape.Audio.GameAudio.Play("vidro", null, 0.85f, 0f, true);
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            // WaitForEndOfFrame não termina em -batchmode (testes por linha de comando): lá os cacos ficam sem imagem
            if (Application.isBatchMode)
                yield return null;
            else
            {
                yield return new WaitForEndOfFrame();
                shot = ScreenCapture.CaptureScreenshotAsTexture();
            }
            float previousScale = Time.timeScale;
            Time.timeScale = 0f;

            var canvasGo = new GameObject("Cacos", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;

            var black = new GameObject("Fundo", typeof(RectTransform), typeof(RawImage));
            black.transform.SetParent(canvasGo.transform, false);
            Stretch(black.GetComponent<RectTransform>());
            black.GetComponent<RawImage>().color = Color.black;

            var impact = new Vector2(UnityEngine.Random.Range(0.42f, 0.58f), UnityEngine.Random.Range(0.4f, 0.6f));
            float aspect = Screen.height > 0 ? Screen.width / (float)Screen.height : 16f / 9f;
            List<CrackShards.Shard> shards = CrackShards.Build(impact, aspect, UnityEngine.Random.Range(0, 100000));

            var shardGo = new GameObject("Vidro", typeof(RectTransform), typeof(CanvasRenderer), typeof(CrackShardGraphic));
            shardGo.transform.SetParent(canvasGo.transform, false);
            Stretch(shardGo.GetComponent<RectTransform>());
            var glass = shardGo.GetComponent<CrackShardGraphic>();
            glass.Setup(shot, shards);

            var linesGo = new GameObject("Trincas", typeof(RectTransform), typeof(CanvasRenderer), typeof(CrackLineGraphic));
            linesGo.transform.SetParent(canvasGo.transform, false);
            Stretch(linesGo.GetComponent<RectTransform>());
            var lines = linesGo.GetComponent<CrackLineGraphic>();
            lines.Setup(shards, impact);

            float t = 0f;
            while (t < CrackSeconds + HoldSeconds + FallSeconds)
            {
                t += Time.unscaledDeltaTime;
                float grow = Mathf.Clamp01(t / CrackSeconds);
                float fall = Mathf.Clamp01((t - CrackSeconds - HoldSeconds) / FallSeconds);
                float shake = t < CrackSeconds + HoldSeconds ? (1f - grow * 0.5f) * 6f : 0f;
                glass.Animate(fall, shake, t);
                lines.Animate(grow, fall, shake, t);
                yield return null;
            }

            if (shot != null) Destroy(shot);
            shot = null;
            Time.timeScale = previousScale <= 0f ? 1f : previousScale;
            IsPlaying = false;
            Action done = onDone;
            Destroy(gameObject);
            done?.Invoke();
        }

        void OnDestroy()
        {
            if (shot != null) Destroy(shot);
            if (IsPlaying)
            {
                IsPlaying = false;
                Time.timeScale = 1f;
            }
        }

        static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }
    }
}
