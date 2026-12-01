using Dreamscape.Characters;
using Dreamscape.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dreamscape.CameraSystem
{
    /// <summary>
    /// Braços em primeira pessoa, montados com primitivas: manga em cápsulas, cotovelo, punho e mão com dedos
    /// articulados (fecham em punho, abrem na queda). Aparecem ao correr (balanço alternado), ao dar soco
    /// (guarda + jab alternando os braços) e ao morrer (estendidos para a frente, aparando a queda).
    /// </summary>
    internal sealed class SprintArms : MonoBehaviour
    {
        sealed class Arm
        {
            public Transform root, upper, elbow, forearm, wrist;
            public GameObject fist, open;
            public float punchStart = -10f;
        }

        const float PunchSeconds = 0.32f;
        const float GuardHold = 1.4f;

        CharacterMotor motor;
        Camera view;
        Arm left, right;
        Material sleeve, cuff, skin;
        float blend;
        float phase;
        float guard;
        float lastPunch = -10f;
        float deathStart = -1f;

        internal void Initialize(CharacterMotor owner, Camera camera)
        {
            motor = owner;
            view = camera;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                return;

            sleeve = Finish(shader, new Color(0.22f, 0.29f, 0.43f), 0.15f, 0.28f);
            cuff = Finish(shader, new Color(0.15f, 0.19f, 0.29f), 0.2f, 0.28f);
            skin = Finish(shader, new Color(0.86f, 0.64f, 0.52f), 0.38f, 0.22f);
            left = BuildArm("Braço esquerdo", -1f);
            right = BuildArm("Braço direito", 1f);
            Hide();
        }

        /// <summary>Soco com o braço do lado indicado (1 = direito, -1 = esquerdo).</summary>
        internal void Punch(float side)
        {
            if (left == null)
                return;
            (side > 0f ? right : left).punchStart = Time.time;
            lastPunch = Time.time;
        }

        /// <summary>Morte: os braços vão para a frente, mãos abertas, como quem cai de cara no chão.</summary>
        internal void PlayDeath() => deathStart = Time.unscaledTime;

        internal void Hide()
        {
            blend = 0f;
            left?.root.gameObject.SetActive(false);
            right?.root.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (left == null)
                return;
            bool dying = deathStart >= 0f;
            if (!view.enabled || (!dying && (GamePause.IsPaused || GameFlow.IsCrossingGate)))
            {
                Hide();
                return;
            }

            float delta = Time.deltaTime;
            bool running = motor.IsSprinting && motor.HorizontalSpeed > motor.WalkSpeed * 0.55f;
            blend = Mathf.MoveTowards(blend, running ? 1f : 0f, delta * (running ? 7f : 8f));
            bool guarding = Time.time - lastPunch < GuardHold;
            guard = Mathf.MoveTowards(guard, guarding ? 1f : 0f, delta * (guarding ? 14f : 4f));
            float death = dying ? Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - deathStart) / 0.22f) : 0f;

            if (blend <= 0f && guard <= 0f && death <= 0f)
            {
                Hide();
                phase = 0f;
                return;
            }

            float pace = motor.HorizontalSpeed / Mathf.Max(0.1f, motor.SprintSpeed);
            float frequency = Mathf.Lerp(1.15f, 2.05f, Mathf.Clamp01((pace - 0.65f) / 1.1f));
            phase = Mathf.Repeat(phase + delta * (motor.IsGrounded ? frequency : frequency * 0.63f), 1f);
            float reach = motor.IsGrounded ? 1f : 0.68f;
            Pose(left, -1f, phase * 2f * Mathf.PI, reach, death);
            Pose(right, 1f, phase * 2f * Mathf.PI + Mathf.PI, reach, death);
        }

        struct Joints
        {
            public Vector3 shoulder, elbow, hand;
            public float roll, bend, curl;

            public static Joints Lerp(Joints a, Joints b, float t) => new Joints
            {
                shoulder = Vector3.Lerp(a.shoulder, b.shoulder, t),
                elbow = Vector3.Lerp(a.elbow, b.elbow, t),
                hand = Vector3.Lerp(a.hand, b.hand, t),
                roll = Mathf.Lerp(a.roll, b.roll, t),
                bend = Mathf.Lerp(a.bend, b.bend, t),
                curl = Mathf.Lerp(a.curl, b.curl, t),
            };
        }

        void Pose(Arm arm, float side, float angle, float reach, float death)
        {
            arm.root.gameObject.SetActive(true);

            // corrida: balanço alternado, punho meio fechado
            float swing = Mathf.Sin(angle) * reach;
            float roll = Mathf.Cos(angle);
            float drop = Mathf.Lerp(0.28f, 0f, Mathf.SmoothStep(0f, 1f, Mathf.Max(blend, guard)));
            var run = new Joints
            {
                shoulder = new Vector3(side * 0.30f, -0.34f - drop, 0.34f),
                elbow = new Vector3(side * (0.245f + 0.018f * roll), -0.265f + swing * 0.04f - drop, 0.36f + swing * 0.095f),
                hand = new Vector3(side * (0.169f - swing * 0.025f), -0.151f + swing * 0.081f - drop, 0.47f + swing * 0.103f),
                roll = side * (12f + 10f * roll),
                curl = 0.8f,
            };

            // guarda de boxe: punhos fechados perto do rosto, palmas para dentro
            var guardPose = new Joints
            {
                shoulder = new Vector3(side * 0.30f, -0.42f - drop, 0.18f),
                elbow = new Vector3(side * 0.22f, -0.27f - drop, 0.30f),
                hand = new Vector3(side * 0.13f, -0.105f - drop, 0.46f),
                roll = side * 30f,
                bend = 8f,
                curl = 1f,
            };
            Joints pose = blend > 0f ? Joints.Lerp(run, guardPose, guard) : guardPose;

            // jab: o punho vai reto para o centro da tela e volta
            float pt = (Time.time - arm.punchStart) / PunchSeconds;
            if (pt >= 0f && pt < 1f)
            {
                float extend = pt < 0.3f ? Mathf.SmoothStep(0f, 1f, pt / 0.3f) : 1f - Mathf.SmoothStep(0f, 1f, (pt - 0.38f) / 0.62f);
                extend = Mathf.Clamp01(extend);
                var jab = new Joints
                {
                    shoulder = new Vector3(side * 0.25f, -0.33f, 0.38f),
                    elbow = new Vector3(side * 0.16f, -0.24f, 0.56f),
                    hand = new Vector3(side * 0.05f, -0.12f, 0.74f),
                    roll = side * 8f,
                    curl = 1f,
                };
                pose = Joints.Lerp(pose, jab, extend);
            }

            // queda: braços esticados para a frente, mãos abertas e dobradas para cima (aparando o chão)
            if (death > 0f)
            {
                var fall = new Joints
                {
                    shoulder = new Vector3(side * 0.27f, -0.34f, 0.32f),
                    elbow = new Vector3(side * 0.24f, -0.27f, 0.54f),
                    hand = new Vector3(side * 0.20f, -0.20f, 0.76f),
                    roll = -side * 6f,
                    bend = -38f,
                    curl = 0f,
                };
                pose = Joints.Lerp(pose, fall, death);
            }

            Segment(arm.upper, pose.shoulder, pose.elbow, 0.098f);
            Segment(arm.forearm, pose.elbow, pose.hand, 0.084f);
            arm.elbow.localPosition = pose.elbow;
            arm.wrist.localPosition = pose.hand;
            arm.wrist.localRotation = Quaternion.LookRotation(pose.hand - pose.elbow, Vector3.up) *
                Quaternion.Euler(0f, 0f, pose.roll) * Quaternion.Euler(pose.bend, 0f, 0f);
            Curl(arm, side, pose.curl);
        }

        // punho fechado (corrida, guarda, soco) ou mão aberta (aparando a queda)
        static void Curl(Arm arm, float side, float curl)
        {
            bool closed = curl >= 0.5f;
            if (arm.fist.activeSelf != closed) arm.fist.SetActive(closed);
            if (arm.open.activeSelf == closed) arm.open.SetActive(!closed);
        }

        Arm BuildArm(string name, float side)
        {
            var arm = new Arm { root = Child(transform, name) };
            arm.upper = Shape(arm.root, "Manga superior", PrimitiveType.Capsule, Vector3.zero, Vector3.one, sleeve);
            arm.forearm = Shape(arm.root, "Manga do antebraço", PrimitiveType.Capsule, Vector3.zero, Vector3.one, sleeve);
            arm.elbow = Shape(arm.root, "Cotovelo", PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.094f, sleeve);

            // mão: +Z aponta para os dedos, +Y é o dorso, -Y a palma; o polegar fica do lado de dentro (-side em X)
            arm.wrist = Child(arm.root, "Pulso");
            Shape(arm.wrist, "Punho da manga", PrimitiveType.Cylinder, new Vector3(0f, 0f, -0.03f),
                new Vector3(0.09f, 0.014f, 0.084f), cuff).localRotation = Quaternion.Euler(90f, 0f, 0f);
            Shape(arm.wrist, "Pele do pulso", PrimitiveType.Capsule, new Vector3(0f, 0f, -0.008f),
                new Vector3(0.060f, 0.022f, 0.050f), skin).localRotation = Quaternion.Euler(90f, 0f, 0f);

            arm.fist = BuildFist(arm.wrist, side);
            arm.open = BuildOpenHand(arm.wrist, side);
            arm.open.SetActive(false);
            return arm;
        }

        // punho cerrado em peças sólidas: dorso, rolo dos dedos dobrados, nós dos dedos e polegar por baixo
        GameObject BuildFist(Transform wrist, float side)
        {
            Transform fist = Child(wrist, "Punho fechado");
            Shape(fist, "Dorso", PrimitiveType.Sphere, new Vector3(0f, 0.006f, 0.030f),
                new Vector3(0.084f, 0.050f, 0.078f), skin);
            Shape(fist, "Base do polegar", PrimitiveType.Sphere, new Vector3(-side * 0.032f, -0.012f, 0.026f),
                new Vector3(0.036f, 0.034f, 0.050f), skin);
            Shape(fist, "Dedos dobrados", PrimitiveType.Capsule, new Vector3(0f, -0.010f, 0.068f),
                new Vector3(0.056f, 0.043f, 0.054f), skin).localRotation = Quaternion.Euler(0f, 0f, 90f);
            for (int i = 0; i < 4; i++)
            {
                float x = side * (-0.029f + 0.0195f * i);
                Shape(fist, "Nó do dedo", PrimitiveType.Sphere, new Vector3(x, 0.010f, 0.074f - Mathf.Abs(i - 1.2f) * 0.002f),
                    new Vector3(0.021f, 0.018f, 0.020f), skin);
            }
            Shape(fist, "Polegar", PrimitiveType.Capsule, new Vector3(-side * 0.010f, -0.034f, 0.064f),
                new Vector3(0.024f, 0.028f, 0.022f), skin).localRotation = Quaternion.Euler(0f, -side * 18f, 90f);
            return fist.gameObject;
        }

        // mão aberta, dedos retos e levemente afastados, polegar para dentro e à frente
        GameObject BuildOpenHand(Transform wrist, float side)
        {
            Transform hand = Child(wrist, "Mão aberta");
            Shape(hand, "Palma", PrimitiveType.Sphere, new Vector3(0f, 0f, 0.034f),
                new Vector3(0.082f, 0.030f, 0.080f), skin);
            float[] length = { 0.058f, 0.064f, 0.060f, 0.048f };
            for (int i = 0; i < 4; i++)
            {
                var finger = Child(hand, "Dedo " + (i + 1));
                finger.localPosition = new Vector3(side * (-0.027f + 0.018f * i), 0.002f, 0.066f);
                finger.localRotation = Quaternion.Euler(6f, side * (i - 1.5f) * 5f, 0f);
                Bone(finger, length[i], 0.018f);
            }
            var thumb = Child(hand, "Polegar");
            thumb.localPosition = new Vector3(-side * 0.036f, -0.006f, 0.018f);
            thumb.localRotation = Quaternion.Euler(14f, -side * 38f, 0f);
            Bone(thumb, 0.050f, 0.021f);
            return hand.gameObject;

            // cápsula ao longo de +Z a partir do pivô
            void Bone(Transform pivot, float len, float thickness)
            {
                Shape(pivot, "Falange", PrimitiveType.Capsule, new Vector3(0f, 0f, len * 0.5f),
                    new Vector3(thickness, (len + thickness) * 0.5f, thickness), skin).localRotation =
                    Quaternion.Euler(90f, 0f, 0f);
            }
        }

        static void Segment(Transform mesh, Vector3 start, Vector3 end, float width)
        {
            Vector3 axis = end - start;
            mesh.localPosition = (start + end) * 0.5f;
            mesh.localRotation = Quaternion.FromToRotation(Vector3.up, axis);
            // cápsula: altura 2 e raio 0,5 → comprimento total = 2 * escala Y
            mesh.localScale = new Vector3(width, (axis.magnitude + width) * 0.5f, width * 0.94f);
        }

        static Transform Child(Transform parent, string name)
        {
            var node = new GameObject(name) { layer = parent.gameObject.layer };
            node.transform.SetParent(parent, false);
            return node.transform;
        }

        static Transform Shape(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
        {
            var piece = GameObject.CreatePrimitive(type);
            var collider = piece.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            piece.name = name;
            piece.layer = parent.gameObject.layer;
            piece.transform.SetParent(parent, false);
            piece.transform.localPosition = position;
            piece.transform.localScale = scale;
            var renderer = piece.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return piece.transform;
        }

        static Material Finish(Shader shader, Color color, float smoothness, float glow)
        {
            var material = new Material(shader);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * glow);
            return material;
        }

        void OnDestroy()
        {
            Destroy(sleeve);
            Destroy(cuff);
            Destroy(skin);
        }
    }
}
