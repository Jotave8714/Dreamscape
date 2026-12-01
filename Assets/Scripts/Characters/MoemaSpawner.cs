using System.Collections.Generic;
using Dreamscape.Core;
using Dreamscape.Hazards;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dreamscape.Characters
{
    /// <summary>
    /// Põe a Moema perseguidora nas fases que não a têm na cena (as geradas pelos builders), sem editar os
    /// arquivos .unity: ao carregar a fase, procura perto do spawn um lugar com chão, espaço livre, visível do
    /// jogador e longe de armadilhas, e cria a jaula ali (Resources/MoemaPerseguidora).
    /// </summary>
    public static class MoemaSpawner
    {
        const string PrefabPath = "MoemaPerseguidora";

        // lugares escolhidos à mão para a jaula; as outras fases usam a busca automática perto do spawn
        static readonly Dictionary<string, Vector3> FixedSpots = new Dictionary<string, Vector3>
        {
            // Fase 3: no chão verde em frente à estante esquerda da sala de leitura, à esquerda do spawn
            { "Fase3_CorredorDasLuzes", new Vector3(-1.5f, 0f, 0.45f) },
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single || MoemaChaser.SuppressedForTests || !GameFlow.IsPhase(scene.name))
                return;
            if (Object.FindAnyObjectByType<MoemaChaser>(FindObjectsInactive.Include) != null)
                return;
            var player = Object.FindAnyObjectByType<PlayerInputController>();
            var prefab = Resources.Load<GameObject>(PrefabPath);
            if (player == null || prefab == null)
                return;
            Vector3 spot;
            if (FixedSpots.TryGetValue(scene.name, out Vector3 fixedSpot))
                spot = Physics.Raycast(fixedSpot + Vector3.up * 2f, Vector3.down, out RaycastHit floor, 4f, ~0, QueryTriggerInteraction.Ignore)
                    ? floor.point : fixedSpot;
            else if (!FindSpot(player.transform, out spot))
                return;
            Vector3 toPlayer = player.transform.position - spot;
            toPlayer.y = 0f;
            var moema = Object.Instantiate(prefab, spot, toPlayer.sqrMagnitude > 0.01f ? Quaternion.LookRotation(toPlayer) : Quaternion.identity);
            moema.name = "Moema";
            if (moema.GetComponent<Dreamscape.Audio.MoemaSounds>() == null)
                moema.AddComponent<Dreamscape.Audio.MoemaSounds>();
            SceneManager.MoveGameObjectToScene(moema, scene);
        }

        /// <summary>Lugar para a jaula: atrás, ao lado ou à frente do spawn, a 2,5–7,5 m.</summary>
        public static bool FindSpot(Transform spawn, out Vector3 spot) =>
            Search(spawn, 0.8f, 1.8f, true, out spot) || Search(spawn, 0.45f, 1.0f, false, out spot);

        // estrito: jaula inteira cabe, longe de perigo e visível; relaxado (salas pequenas): só cabe ela
        static bool Search(Transform spawn, float clearance, float dangerRadius, bool needSight, out Vector3 spot)
        {
            Vector3 origin = spawn.position;
            Vector3 fwd = Vector3.ProjectOnPlane(spawn.forward, Vector3.up).normalized;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector3 eye = origin + Vector3.up * 1.6f;
            Vector3[] dirs =
            {
                (-fwd + right).normalized, (-fwd - right).normalized, -fwd, right, -right,
                (fwd + right).normalized, (fwd - right).normalized, fwd,
            };
            float[] distances = { 5f, 4f, 6f, 3f, 2.5f, 7.5f };
            foreach (float d in distances)
            foreach (Vector3 dir in dirs)
            {
                Vector3 probe = origin + dir * d;
                if (!Physics.Raycast(probe + Vector3.up * 2.5f, Vector3.down, out RaycastHit ground, 5f, ~0, QueryTriggerInteraction.Ignore))
                    continue;
                Vector3 p = ground.point;
                if (Mathf.Abs(p.y - origin.y) > 1.2f)
                    continue;
                // espaço para ela e para a jaula (raio 0,8 m)
                if (Physics.CheckCapsule(p + Vector3.up * (clearance + 0.1f), p + Vector3.up * 1.9f, clearance, ~0, QueryTriggerInteraction.Ignore))
                    continue;
                // longe de armadilhas e de zonas de queda
                if (NearDanger(p, dangerRadius))
                    continue;
                // o jogador consegue vê-la (e ela chega até ele em linha reta)
                if (needSight && Physics.Linecast(eye, p + Vector3.up * 1.2f, out RaycastHit block, ~0, QueryTriggerInteraction.Ignore) &&
                    block.transform.GetComponentInParent<PlayerInputController>() == null)
                    continue;
                spot = p;
                return true;
            }
            spot = default;
            return false;
        }

        static bool NearDanger(Vector3 p, float radius)
        {
            foreach (var c in Physics.OverlapSphere(p + Vector3.up, radius, ~0, QueryTriggerInteraction.Collide))
                if (c.GetComponentInParent<Hazard>() != null || c.GetComponentInParent<PhaseFallZone>() != null)
                    return true;
            return false;
        }
    }
}
