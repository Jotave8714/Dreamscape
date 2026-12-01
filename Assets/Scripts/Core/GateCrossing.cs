using System.Collections;
using System.Text;
using System.Text.RegularExpressions;
using Dreamscape.Audio;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Dreamscape.Core
{
    /// <summary>
    /// Travessia entre cenas: o sonho "engole" a tela (tinta roxa, brilho no centro e páginas subindo),
    /// mostra o nome da fase seguinte e se abre de novo. Nos testes (cutscenes puladas) fica o véu curto antigo.
    /// </summary>
    internal sealed class GateCrossing : MonoBehaviour
    {
        static readonly Color PortalBlue = new Color(0.18f, 0.43f, 0.64f);
        static readonly Color DreamInk = new Color(0.035f, 0.025f, 0.085f);
        static readonly Color Glow = new Color(0.62f, 0.45f, 1f);
        static readonly Regex PhaseName = new Regex(@"Fase(\d+)(?:_([A-Za-z]+))?", RegexOptions.Compiled);
        internal static bool InProgress { get; private set; }
        internal static string Destination { get; private set; }
        static Sprite radial;
        bool ownsCrossing;
        Image veil, glow;
        Text number, title;
        RectTransform[] pages;
        Vector2[] pageSeeds;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState()
        {
            Destination = null;
            InProgress = false;
        }

        internal static void StartCrossing(string destination)
        {
            var root = new GameObject("Travessia do portal", typeof(Canvas), typeof(CanvasScaler), typeof(GateCrossing));
            DontDestroyOnLoad(root);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1100;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            Destination = destination;
            InProgress = true;
            var crossing = root.GetComponent<GateCrossing>();
            crossing.ownsCrossing = true;
            crossing.Build();
            crossing.StartCoroutine(crossing.Cross());
        }

        void Build()
        {
            veil = Stretch(NewImage("Véu", null));
            veil.color = Color.clear;
            if (GameFlow.SkipCutscenes) return;

            glow = NewImage("Brilho", RadialSprite());
            glow.rectTransform.sizeDelta = new Vector2(1400, 1400);
            glow.color = Color.clear;

            pages = new RectTransform[22];
            pageSeeds = new Vector2[pages.Length];
            for (int i = 0; i < pages.Length; i++)
            {
                var p = NewImage("Página", null);
                p.rectTransform.sizeDelta = new Vector2(Random.Range(18f, 34f), Random.Range(24f, 44f));
                p.color = Color.clear;
                pages[i] = p.rectTransform;
                pageSeeds[i] = new Vector2(Random.Range(-900f, 900f), Random.Range(0f, 1f));
            }

            Font font = Resources.Load<Font>("Fonts/PressStart2P");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            number = NewText("Número da fase", font, 26, new Vector2(0, 70));
            title = NewText("Nome da fase", font, 46, new Vector2(0, -10));
            if (PhaseTitle(Destination, out string n, out string name))
            {
                number.text = n;
                title.text = name;
            }
        }

        IEnumerator Cross()
        {
            GamePause.Pause();
            try
            {
                if (GameFlow.SkipCutscenes)
                {
                    yield return Animate(0.27f, k => SetVeil(k));
                    yield return Load();
                    yield return Animate(0.38f, k => SetVeil(1f - k));
                    yield break;
                }

                GameAudio.Play("portal", null, 0.55f, 0f, true);
                float spin = 0f;
                yield return Animate(0.75f, k =>
                {
                    SetVeil(k);
                    spin += Time.unscaledDeltaTime * 40f;
                    SetGlow(Mathf.Sin(k * Mathf.PI * 0.5f), Mathf.Lerp(0.3f, 1.1f, k), spin);
                    SetPages(k, 1f);
                });
                yield return Load();
                bool hasTitle = !string.IsNullOrEmpty(title.text);
                if (hasTitle)
                {
                    yield return Animate(1.9f, k =>
                    {
                        spin += Time.unscaledDeltaTime * 25f;
                        float a = Mathf.Clamp01(k * 4f) * Mathf.Clamp01((1f - k) * 4f);
                        SetTitle(a, k);
                        SetGlow(0.7f + 0.3f * Mathf.Sin(k * 6f), 1.1f, spin);
                        SetPages(1f, 1f);
                    });
                }
                yield return Animate(0.9f, k =>
                {
                    SetVeil(1f - Mathf.SmoothStep(0f, 1f, k));
                    spin += Time.unscaledDeltaTime * 40f;
                    SetGlow(1f - k, Mathf.Lerp(1.1f, 3.2f, k), spin);
                    SetPages(1f, 1f - k);
                    SetTitle(0f, 1f);
                });
            }
            finally
            {
                Release();
                if (this != null)
                    Destroy(gameObject);
            }
        }

        IEnumerator Load()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(Destination, LoadSceneMode.Single);
            if (load != null)
                yield return load;
        }

        static IEnumerator Animate(float duration, System.Action<float> step)
        {
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                step(Mathf.SmoothStep(0f, 1f, elapsed / duration));
                yield return null;
            }
            step(1f);
        }

        void OnDestroy() => Release();

        void Release()
        {
            if (!ownsCrossing)
                return;

            ownsCrossing = false;
            ResetState();
            GamePause.Resume();
        }

        void SetVeil(float coverage)
        {
            Color color = Color.Lerp(PortalBlue, DreamInk, coverage);
            color.a = coverage;
            veil.color = color;
        }

        void SetGlow(float alpha, float scale, float angle)
        {
            if (glow == null) return;
            var c = Glow; c.a = Mathf.Clamp01(alpha) * 0.85f;
            glow.color = c;
            glow.rectTransform.localScale = Vector3.one * scale;
            glow.rectTransform.localEulerAngles = new Vector3(0, 0, angle);
        }

        void SetPages(float progress, float alpha)
        {
            if (pages == null) return;
            float t = Time.unscaledTime;
            for (int i = 0; i < pages.Length; i++)
            {
                Vector2 s = pageSeeds[i];
                float y = Mathf.Repeat(s.y + t * (0.08f + 0.05f * (i % 3)), 1f) * 1300f - 650f;
                float x = s.x + Mathf.Sin(t * 0.8f + i) * 40f;
                pages[i].anchoredPosition = new Vector2(x, y);
                pages[i].localEulerAngles = new Vector3(0, 0, Mathf.Sin(t * 1.3f + i * 2f) * 35f);
                var img = pages[i].GetComponent<Image>();
                img.color = new Color(0.95f, 0.9f, 1f, alpha * progress * (0.25f + 0.25f * Mathf.Sin(t * 2f + i) * Mathf.Sin(t * 2f + i)));
            }
        }

        void SetTitle(float alpha, float k)
        {
            if (number == null) return;
            number.color = new Color(0.78f, 0.68f, 1f, alpha * 0.9f);
            title.color = new Color(1f, 0.97f, 0.9f, alpha);
            title.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.96f, 1.03f, k);
        }

        /// <summary>Cartão da travessia: "FASE 3" (ou "FASE 3 · PARTE 2") e o nome do trecho, tirado do nome da cena.</summary>
        internal static bool PhaseTitle(string scene, out string number, out string name)
        {
            number = name = null;
            if (!GameFlow.PhaseInfo(scene, out int phase, out int part, out int parts)) return false;
            string levelWord = GameSettings.Text("FASE", "LEVEL"), partWord = GameSettings.Text("PARTE", "PART");
            number = parts > 1 && part > 1 ? $"{levelWord} {phase}  ·  {partWord} {part}" : $"{levelWord} {phase}";
            switch (phase)
            {
                case 1: name = "A Biblioteca"; return true;
                case 2: name = "A Ponte"; return true;
            }
            if (scene == "Fase7_Despertar") { name = "Falso Despertar"; return true; }
            var m = PhaseName.Match(scene ?? "");
            string raw = m.Success && m.Groups[2].Success ? m.Groups[2].Value : "";
            var sb = new StringBuilder();
            foreach (Match w in Regex.Matches(raw, "[A-Z][a-z]*"))
            {
                string word = Accent(w.Value);
                if (sb.Length > 0)
                {
                    sb.Append(' ');
                    string low = word.ToLowerInvariant();
                    if (low == "da" || low == "das" || low == "de" || low == "do" || low == "dos" || low == "e" || low == "sem") word = low;
                }
                sb.Append(word);
            }
            name = sb.ToString();
            return true;
        }

        static string Accent(string w)
        {
            switch (w)
            {
                case "Saguao": return "Saguão";
                case "Laboratorio": return "Laboratório";
                case "Lembrancas": return "Lembranças";
                case "Relogio": return "Relógio";
                case "Paginas": return "Páginas";
                case "Observatorio": return "Observatório";
                default: return w;
            }
        }

        Image NewImage(string name, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            return img;
        }

        static Image Stretch(Image img)
        {
            var r = img.rectTransform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            return img;
        }

        Text NewText(string name, Font font, int size, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(transform, false);
            var t = go.GetComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.raycastTarget = false;
            t.color = Color.clear;
            t.rectTransform.sizeDelta = new Vector2(1600, 90);
            t.rectTransform.anchoredPosition = pos;
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.6f);
            shadow.effectDistance = new Vector2(3, -3);
            return t;
        }

        static Sprite RadialSprite()
        {
            if (radial != null) return radial;
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    float swirl = 0.75f + 0.25f * Mathf.Sin(ang * 5f + r * 9f);
                    float a = Mathf.Clamp01(1f - r) ;
                    px[y * size + x] = new Color(1, 1, 1, a * a * swirl);
                }
            tex.SetPixels(px);
            tex.Apply();
            radial = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            return radial;
        }
    }
}
