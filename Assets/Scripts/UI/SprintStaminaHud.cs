using Dreamscape.Characters;
using Dreamscape.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Dreamscape.UI
{
    internal sealed class SprintStaminaHud : MonoBehaviour
    {
        CharacterMotor motor;
        static readonly Color FillColor = new Color(1f, 1f, 1f, 0.84f);
        RectTransform fill;
        CanvasGroup visibility;

        internal static void Attach(CharacterMotor motor)
        {
            var root = new GameObject("Estamina", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(CanvasGroup), typeof(SprintStaminaHud));
            root.transform.SetParent(motor.transform, false);
            root.GetComponent<SprintStaminaHud>().Build(motor);
        }

        void Build(CharacterMotor source)
        {
            motor = source;
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 95;
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            visibility = GetComponent<CanvasGroup>();
            visibility.alpha = 0f;
            visibility.blocksRaycasts = false;
            visibility.interactable = false;

            RectTransform track = Bar("Trilho", transform, new Color(1f, 1f, 1f, 0.22f));
            track.anchorMin = track.anchorMax = new Vector2(0.5f, 0f);
            track.anchoredPosition = new Vector2(0f, 40f);
            track.sizeDelta = new Vector2(150f, 4f);
            fill = Bar("Preenchimento", track, FillColor);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = fill.offsetMax = Vector2.zero;
        }

        void LateUpdate()
        {
            float amount = motor.SprintStamina;
            fill.anchorMax = new Vector2(amount, 1f);
            if (GamePause.IsPaused || GameFlow.IsCrossingGate)
                visibility.alpha = 0f;
            else
                visibility.alpha = Mathf.MoveTowards(visibility.alpha, amount < 0.999f ? 1f : 0f, Time.deltaTime * 7f);
        }

        static RectTransform Bar(string name, Transform parent, Color color)
        {
            var bar = new GameObject(name, typeof(RectTransform), typeof(Image));
            bar.transform.SetParent(parent, false);
            var image = bar.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image.rectTransform;
        }
    }
}
