using Dreamscape.Characters;
using Dreamscape.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dreamscape.CameraSystem
{
    internal sealed class SprintArms : MonoBehaviour
    {
        sealed class Arm
        {
            public Transform root, upper, forearm, wrist;
        }

        CharacterMotor motor;
        Camera view;
        Arm left, right;
        Material sleeve, leather, trim;
        float blend;
        float phase;

        internal void Initialize(CharacterMotor owner, Camera camera)
        {
            motor = owner;
            view = camera;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                return;

            sleeve = Finish(shader, new Color(0.22f, 0.29f, 0.43f), 0.17f);
            leather = Finish(shader, new Color(0.29f, 0.18f, 0.14f), 0.32f);
            trim = Finish(shader, new Color(0.60f, 0.39f, 0.22f), 0.45f);
            left = BuildArm("Braço esquerdo", -1f);
            right = BuildArm("Braço direito", 1f);
            Hide();
        }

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
            if (!view.enabled || GamePause.IsPaused || GameFlow.IsCrossingGate)
            {
                Hide();
                return;
            }

            bool running = motor.IsSprinting && motor.HorizontalSpeed > motor.WalkSpeed * 0.55f;
            float delta = Time.deltaTime;
            blend = Mathf.MoveTowards(blend, running ? 1f : 0f, delta * (running ? 7f : 8f));
            if (blend <= 0f)
            {
                Hide();
                phase = 0f;
                return;
            }

            float pace = motor.HorizontalSpeed / Mathf.Max(0.1f, motor.SprintSpeed);
            float frequency = Mathf.Lerp(1.15f, 2.05f, Mathf.Clamp01((pace - 0.65f) / 1.1f));
            phase = Mathf.Repeat(phase + delta * (motor.IsGrounded ? frequency : frequency * 0.63f), 1f);
            float reach = motor.IsGrounded ? 1f : 0.68f;
            Pose(left, -1f, phase * 2f * Mathf.PI, reach);
            Pose(right, 1f, phase * 2f * Mathf.PI + Mathf.PI, reach);
        }

        void Pose(Arm arm, float side, float angle, float reach)
        {
            arm.root.gameObject.SetActive(true);
            float swing = Mathf.Sin(angle) * reach;
            float roll = Mathf.Cos(angle);
            float drop = Mathf.Lerp(0.28f, 0f, Mathf.SmoothStep(0f, 1f, blend));
            var shoulder = new Vector3(side * 0.30f, -0.34f - drop, 0.34f);
            var elbow = new Vector3(side * (0.245f + 0.018f * roll), -0.265f + swing * 0.04f - drop,
                0.36f + swing * 0.095f);
            var hand = new Vector3(side * (0.169f - swing * 0.025f), -0.151f + swing * 0.081f - drop,
                0.47f + swing * 0.103f);
            Segment(arm.upper, shoulder, elbow, 0.104f, 0.111f);
            Segment(arm.forearm, elbow, hand, 0.090f, 0.086f);
            arm.wrist.localPosition = hand;
            arm.wrist.localRotation = Quaternion.LookRotation(hand - elbow, Vector3.up) *
                Quaternion.Euler(0f, 0f, side * (12f + 10f * roll));
        }

        Arm BuildArm(string name, float side)
        {
            var arm = new Arm { root = Child(transform, name) };
            arm.upper = Shape(arm.root, "Manga superior", Vector3.zero, Vector3.one, sleeve);
            arm.forearm = Shape(arm.root, "Manga do antebraço", Vector3.zero, Vector3.one, sleeve);
            arm.wrist = Child(arm.root, "Pulso");
            Shape(arm.wrist, "Punho de tecido", new Vector3(0f, 0f, -0.023f),
                new Vector3(0.086f, 0.079f, 0.055f), sleeve);
            Shape(arm.wrist, "Friso do punho", new Vector3(0f, 0f, -0.009f),
                new Vector3(0.084f, 0.077f, 0.029f), trim);
            Shape(arm.wrist, "Palma da luva", new Vector3(0f, 0f, 0.030f),
                new Vector3(0.078f, 0.064f, 0.098f), leather);
            Shape(arm.wrist, "Polegar", new Vector3(-side * 0.031f, 0.003f, 0.033f),
                new Vector3(0.028f, 0.036f, 0.056f), leather).localRotation =
                Quaternion.Euler(-16f, side * 25f, 0f);
            for (int i = 0; i < 4; i++)
                Shape(arm.wrist, "Dedo da luva", new Vector3((i - 1.5f) * 0.016f, -0.012f, 0.058f - i * 0.003f),
                    new Vector3(0.024f, 0.038f, 0.041f), leather);
            return arm;
        }

        static void Segment(Transform mesh, Vector3 start, Vector3 end, float width, float depth)
        {
            Vector3 axis = end - start;
            mesh.localPosition = (start + end) * 0.5f;
            mesh.localRotation = Quaternion.FromToRotation(Vector3.up, axis);
            mesh.localScale = new Vector3(width, axis.magnitude + 0.075f, depth);
        }

        static Transform Child(Transform parent, string name)
        {
            var node = new GameObject(name) { layer = parent.gameObject.layer };
            node.transform.SetParent(parent, false);
            return node.transform;
        }

        static Transform Shape(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            var piece = GameObject.CreatePrimitive(PrimitiveType.Sphere);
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

        static Material Finish(Shader shader, Color color, float smoothness)
        {
            var material = new Material(shader);
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 0.30f);
            return material;
        }

        void OnDestroy()
        {
            Destroy(sleeve);
            Destroy(leather);
            Destroy(trim);
        }
    }
}
