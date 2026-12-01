using Dreamscape.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Dreamscape.UI
{
    /// <summary>
    /// Bolinha no canto superior direito do menu: abre o painel do modo de teste (senha 6767 liga voo e
    /// invencibilidade; "Desligar poderes" volta ao normal).
    /// </summary>
    public sealed class DevCheatsButton : MonoBehaviour
    {
        Font font;
        GameObject panel;
        InputField field;
        Text status;

        public static void Attach(Transform canvas, Font font)
        {
            var go = new GameObject("Modo de teste", typeof(RectTransform));
            go.transform.SetParent(canvas, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = Vector2.one;
            rect.pivot = Vector2.one;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
            go.AddComponent<DevCheatsButton>().Build(font);
        }

        void Build(Font f)
        {
            font = f != null ? f : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var dot = Rect("Bolinha", transform, new Vector2(-24f, -24f), new Vector2(34f, 34f));
            var img = dot.gameObject.AddComponent<Image>();
            img.sprite = Resources.GetBuiltinResource<Sprite>("UI/Skin/Knob.psd");
            img.color = new Color(1f, 1f, 1f, 0.55f);
            var btn = dot.gameObject.AddComponent<Button>();
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            btn.onClick.AddListener(Toggle);

            var p = Rect("Painel", transform, new Vector2(-24f, -66f), new Vector2(420f, 250f));
            panel = p.gameObject;
            panel.AddComponent<Image>().color = new Color(0.06f, 0.04f, 0.14f, 0.92f);
            Label("MODO DE TESTE", p, new Vector2(0f, -18f), 16, Color.white);
            Label("voar, correr rápido, não morrer, Moema parada", p, new Vector2(0f, -46f), 11, new Color(0.8f, 0.8f, 1f));

            var inputRect = Rect("Senha", p, new Vector2(-30f, -78f), new Vector2(360f, 40f));
            inputRect.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);
            field = inputRect.gameObject.AddComponent<InputField>();
            var text = Label("", inputRect, Vector2.zero, 16, Color.white);
            Stretch(text.rectTransform);
            var hint = Label("senha", inputRect, Vector2.zero, 14, new Color(1f, 1f, 1f, 0.35f));
            Stretch(hint.rectTransform);
            field.textComponent = text;
            field.placeholder = hint;
            field.contentType = InputField.ContentType.Pin;
            field.characterLimit = 8;
            field.onEndEdit.AddListener(_ => { if (UnityEngine.InputSystem.Keyboard.current?.enterKey.wasPressedThisFrame == true) Activate(); });

            MakeButton("ATIVAR", p, new Vector2(-30f, -132f), Activate);
            MakeButton("DESLIGAR PODERES", p, new Vector2(-30f, -178f), () => { DevCheats.Disable(); Refresh(); });
            status = Label("", p, new Vector2(0f, -226f), 11, Color.white);
            panel.SetActive(false);
            Refresh();
        }

        void Toggle()
        {
            panel.SetActive(!panel.activeSelf);
            if (panel.activeSelf) { field.text = ""; field.ActivateInputField(); Refresh(); }
        }

        void Activate()
        {
            bool ok = DevCheats.TryEnable(field.text);
            field.text = "";
            Refresh(ok ? null : "senha errada");
        }

        void Refresh(string error = null)
        {
            if (status == null) return;
            status.text = error ?? (DevCheats.Active ? "LIGADO · Espaço sobe, Ctrl desce, Shift rápido" : "desligado");
            status.color = error != null ? new Color(1f, 0.45f, 0.45f) : DevCheats.Active ? new Color(0.5f, 1f, 0.6f) : new Color(0.8f, 0.8f, 0.8f);
        }

        void MakeButton(string label, Transform parent, Vector2 pos, UnityEngine.Events.UnityAction onClick)
        {
            var r = Rect(label, parent, pos, new Vector2(360f, 38f));
            r.gameObject.AddComponent<Image>().color = new Color(0.35f, 0.25f, 0.7f, 0.9f);
            var b = r.gameObject.AddComponent<Button>();
            b.onClick.AddListener(onClick);
            var t = Label(label, r, Vector2.zero, 13, Color.white);
            Stretch(t.rectTransform);
        }

        Text Label(string value, Transform parent, Vector2 pos, int size, Color color)
        {
            var r = Rect("Texto", parent, pos, new Vector2(400f, 30f), new Vector2(0.5f, 1f));
            var t = r.gameObject.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.color = color; t.text = value;
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
            return t;
        }

        static RectTransform Rect(string name, Transform parent, Vector2 pos, Vector2 size, Vector2? anchor = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var r = go.GetComponent<RectTransform>();
            Vector2 a = anchor ?? Vector2.one;
            r.anchorMin = r.anchorMax = a;
            r.pivot = anchor.HasValue ? new Vector2(0.5f, 1f) : Vector2.one;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            return r;
        }

        static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.pivot = new Vector2(0.5f, 0.5f);
            r.offsetMin = new Vector2(10f, 0f); r.offsetMax = new Vector2(-10f, 0f);
        }
    }
}
