using System;
using Dreamscape.Characters;
using Dreamscape.Core;
using UnityEngine;

namespace Dreamscape.Phases
{
    [RequireComponent(typeof(BoxCollider))]
    [DisallowMultipleComponent]
    public sealed class TemporaryBridge : MonoBehaviour
    {
        [SerializeField] GameObject[] floorTiles;
        [Tooltip("Tempo entre cruzar a faixa de ativação e a queda de todos os pisos.")]
        [SerializeField, Min(0.1f)] float collapseDelay = 1.6f;
        [SerializeField] TextMesh statusLabel;
        [SerializeField] bool spawnDebris;
        [SerializeField] float unpoweredDelay;

        public bool HasStarted { get; private set; }
        public bool HasCollapsed { get; private set; }
        public bool HasCrossed { get; private set; }
        public float TimeRemaining { get; private set; }
        public float CollapseDelay => collapseDelay;
        public event Action Collapsed;
        public event Action Crossed;

        void Awake()
        {
            GetComponent<BoxCollider>().isTrigger = true;
            if (floorTiles == null || floorTiles.Length == 0 || System.Array.Exists(floorTiles, tile => tile == null))
            {
                Debug.LogError("Configure os pisos da ponte temporária no Inspector.", this);
                enabled = false;
                return;
            }
            TimeRemaining = collapseDelay;
            RefreshLabel();
        }

        void OnTriggerEnter(Collider other) => TryStart(other);

        void OnTriggerStay(Collider other) => TryStart(other);

        void TryStart(Collider other)
        {
            if (!enabled || HasStarted || GamePause.IsPaused || other.GetComponentInParent<PlayerInputController>() is not { } player)
                return;

            HasStarted = true;
            if (unpoweredDelay > 0f && player.Motor.SpeedMultiplier <= 1f)
                TimeRemaining = Mathf.Min(collapseDelay, unpoweredDelay);
            RefreshLabel();
        }

        public bool CompleteCrossing()
        {
            if (!HasStarted || HasCollapsed || HasCrossed || GamePause.IsPaused)
                return false;
            HasCrossed = true;
            RefreshLabel();
            Crossed?.Invoke();
            return true;
        }

        void Update()
        {
            if (!HasStarted || HasCollapsed || GamePause.IsPaused)
                return;

            TimeRemaining = Mathf.Max(0f, TimeRemaining - Time.deltaTime);
            if (TimeRemaining <= 0f)
            {
                HasCollapsed = true;
                foreach (GameObject tile in floorTiles)
                {
                    if (spawnDebris)
                        BreakTile(tile);
                    tile.SetActive(false);
                }
                Collapsed?.Invoke();
            }
            RefreshLabel();
        }

        static void BreakTile(GameObject tile)
        {
            Material material = tile.GetComponent<Renderer>().sharedMaterial;
            Vector3 size = tile.transform.lossyScale;
            for (int row = 0; row < 2; row++)
            for (int column = 0; column < 3; column++)
            {
                Vector3 offset = new Vector3((column - 1) * size.x / 3f, 0f, (row - 0.5f) * size.z / 2f);
                var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                piece.name = "Destroço da ponte";
                piece.transform.SetPositionAndRotation(tile.transform.position + tile.transform.rotation * offset,
                    tile.transform.rotation);
                piece.transform.localScale = new Vector3(size.x / 3f - 0.10f, size.y, size.z / 2f - 0.10f);
                piece.GetComponent<Collider>().enabled = false;
                piece.GetComponent<Renderer>().sharedMaterial = material;
                var body = piece.AddComponent<Rigidbody>();
                body.linearVelocity = new Vector3(offset.x * 0.65f, -0.8f - column * 0.22f, offset.z * 1.15f);
                body.angularVelocity = new Vector3(1.6f + column, row - 0.5f, (column - 1) * 3f);
                Destroy(piece, 2.2f);
            }
        }

        void RefreshLabel()
        {
            if (statusLabel == null)
                return;
            statusLabel.color = HasCrossed ? Color.green : HasCollapsed ? Color.red : HasStarted ? Color.yellow : Color.white;
            statusLabel.text = HasCrossed
                ? "TRAVESSIA CONCLUIDA\nSIGA ATE A SAIDA"
                : HasCollapsed
                ? "PISO CEDEU\nESC: REINICIAR FASE"
                : HasStarted
                    ? $"CORRA!\n{TimeRemaining:0.0} s"
                    : $"PONTE TEMPORARIA\nA FAIXA INICIA {collapseDelay:0.0} s";
        }
    }
}
