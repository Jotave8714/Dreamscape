using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Dreamscape.Core
{
    internal sealed class GateCrossing : MonoBehaviour
    {
        static readonly Color PortalBlue = new Color(0.18f, 0.43f, 0.64f);
        static readonly Color DreamInk = new Color(0.035f, 0.025f, 0.085f);
        internal static bool InProgress { get; private set; }
        internal static string Destination { get; private set; }
        bool ownsCrossing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState()
        {
            Destination = null;
            InProgress = false;
        }

        internal static void StartCrossing(string destination)
        {
            var root = new GameObject("Travessia do portal", typeof(Canvas), typeof(GateCrossing));
            DontDestroyOnLoad(root);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1100;

            var veil = new GameObject("Véu", typeof(RectTransform), typeof(Image));
            var rect = veil.GetComponent<RectTransform>();
            rect.SetParent(root.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = veil.GetComponent<Image>();
            image.raycastTarget = false;
            image.color = Color.clear;

            Destination = destination;
            InProgress = true;
            var crossing = root.GetComponent<GateCrossing>();
            crossing.ownsCrossing = true;
            crossing.StartCoroutine(crossing.Cross(image));
        }

        IEnumerator Cross(Image veil)
        {
            GamePause.Pause();
            try
            {
                yield return AnimateVeil(veil, 0f, 1f, 0.27f);
                AsyncOperation load = SceneManager.LoadSceneAsync(Destination, LoadSceneMode.Single);
                if (load != null)
                    yield return load;
                yield return AnimateVeil(veil, 1f, 0f, 0.38f);
            }
            finally
            {
                Release();
                if (this != null)
                    Destroy(gameObject);
            }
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

        static IEnumerator AnimateVeil(Image veil, float from, float to, float duration)
        {
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                SetVeil(veil, Mathf.SmoothStep(from, to, elapsed / duration));
                yield return null;
            }
            SetVeil(veil, to);
        }

        static void SetVeil(Image veil, float coverage)
        {
            Color color = Color.Lerp(PortalBlue, DreamInk, coverage);
            color.a = coverage;
            veil.color = color;
        }
    }
}
