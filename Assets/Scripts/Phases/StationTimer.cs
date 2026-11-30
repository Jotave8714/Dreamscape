using UnityEngine;

namespace Dreamscape.Phases
{
    public sealed class StationTimer : MonoBehaviour
    {
        [SerializeField] TemporaryBridge bridge;
        [SerializeField] Renderer[] lamps;

        void Update()
        {
            if (!bridge.HasStarted)
                return;

            int lit = bridge.HasCollapsed ? 0 : Mathf.CeilToInt(lamps.Length * bridge.TimeRemaining / bridge.CollapseDelay);
            for (int i = 0; i < lamps.Length; i++)
                lamps[i].enabled = i < lit;
        }
    }
}
