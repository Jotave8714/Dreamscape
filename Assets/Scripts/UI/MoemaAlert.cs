using System;
using Dreamscape.Audio;
using UnityEngine;
using UnityEngine.UI;

namespace Dreamscape.UI
{
    /// <summary>
    /// Aviso no alto da tela antes de a Moema ser solta: "A MOEMA VAI SER SOLTA" pulsando em vermelho e a
    /// contagem 3, 2, 1 (com sino a cada número). Na soltura mostra "CORRA!" e some.
    /// </summary>
    public sealed class MoemaAlert : MonoBehaviour
    {
        const float GoneSeconds = 1.6f;

        Func<float> remaining;
        Text title, count;
        RawImage flash;
        AudioSource alarm;
        CanvasGroup group;
        int shown = -1;
        float bump;
        float releasedAt = -1f;

        public static MoemaAlert Show(Func<float> secondsToRelease)
        {
            var go = new GameObject("Aviso da Moema");
            var alert = go.AddComponent<MoemaAlert>();
            alert.remaining = secondsToRelease;
            alert.Build();
            GameAudio.Play("alerta", null, 0.7f, 0f);
            // alarme de sabotagem em laço até a soltura (pausa junto com o jogo)
            alert.alarm = go.AddComponent<AudioSource>();
            alert.alarm.clip = GameAudio.Clip("alarme_sabotagem");
            alert.alarm.loop = true;
            alert.alarm.spatialBlend = 0f;
            alert.alarm.volume = 0.32f;
            if (alert.alarm.clip != null) alert.alarm.Play();
            return alert;
        }

        /// <summary>Aviso curto que aparece e some (ex.: "A MOEMA CAIU!").</summary>
        public static void Notice(string titleText, string bigText)
        {
            var go = new GameObject("Aviso da Moema");
            var alert = go.AddComponent<MoemaAlert>();
            alert.Build();
            alert.releasedAt = Time.time;
            alert.title.text = titleText;
            alert.count.text = bigText;
            alert.bump = 1f;
        }

        public void Released()
        {
            if (releasedAt >= 0f)
                return;
            releasedAt = Time.time;
            if (alarm != null) alarm.Stop();
            title.text = "A MOEMA FOI SOLTA";
            count.text = "CORRA!";
            bump = 1f;
        }

        void Build()
        {
            var font = Resources.Load<Font>("Fonts/PressStart2P");
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 31000;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            group = canvasGo.GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            // tela piscando vermelho no ritmo do alarme
            var flashGo = new GameObject("Pisca", typeof(RectTransform), typeof(RawImage));
            flashGo.transform.SetParent(canvasGo.transform, false);
            var frt = flashGo.GetComponent<RectTransform>();
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = frt.offsetMax = Vector2.zero;
            flash = flashGo.GetComponent<RawImage>();
            flash.raycastTarget = false;
            flash.color = new Color(1f, 0f, 0f, 0f);

            title = Label(canvasGo.transform, "Título", font, 34, new Vector2(0f, -120f), "A MOEMA VAI SER SOLTA");
            count = Label(canvasGo.transform, "Contagem", font, 84, new Vector2(0f, -230f), "");
        }

        static Text Label(Transform parent, string name, Font font, int size, Vector2 offset, string text)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Outline), typeof(Shadow));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = offset;
            rt.sizeDelta = new Vector2(1800f, size * 1.6f);
            var label = go.GetComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            label.text = text;
            label.color = new Color(1f, 0.25f, 0.2f);
            var outline = go.GetComponent<Outline>();
            outline.effectColor = new Color(0.1f, 0f, 0f, 0.9f);
            outline.effectDistance = new Vector2(3f, -3f);
            go.GetComponent<Shadow>().effectDistance = new Vector2(5f, -6f);
            return label;
        }

        void Update()
        {
            if (releasedAt < 0f && remaining != null)
            {
                int n = Mathf.CeilToInt(remaining());
                if (n > 0 && n != shown)
                {
                    shown = n;
                    count.text = n.ToString();
                    bump = 1f;
                    GameAudio.Play("contagem", null, 0.45f, 0f);
                }
            }

            bump = Mathf.MoveTowards(bump, 0f, Time.unscaledDeltaTime * 4f);
            count.transform.localScale = Vector3.one * (1f + 0.45f * bump * bump);
            float blink = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 10f);
            title.color = Color.Lerp(new Color(1f, 0.85f, 0.3f), new Color(1f, 0.15f, 0.1f), blink);

            if (alarm != null && alarm.isPlaying)
            {
                float cycle = (alarm.time % 1f);
                flash.color = new Color(1f, 0f, 0f, 0.11f * Mathf.Clamp01(1f - Mathf.Abs(cycle - 0.25f) * 2.2f));
            }
            else flash.color = new Color(1f, 0f, 0f, 0f);

            if (releasedAt >= 0f)
            {
                float k = (Time.time - releasedAt) / GoneSeconds;
                group.alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, k));
                if (k >= 1f)
                    Destroy(gameObject);
            }
        }
    }
}
