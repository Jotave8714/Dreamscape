using System.Collections.Generic;
using UnityEngine;

namespace Dreamscape.Cutscenes
{
    /// <summary>
    /// Poses de cutscene aplicadas por cima da animação (Idle): giros de ossos no espaço do personagem
    /// (x = inclinar para frente/trás em torno do eixo "direita", y = virar, z = rolar), mais quanto o quadril desce.
    /// Ex.: coxa x = -90 aponta para a frente; canela x = +90 dobra o joelho; coluna x negativo deita para trás.
    /// </summary>
    public static class HumanPoses
    {
        public sealed class Pose
        {
            public readonly Dictionary<HumanBodyBones, Vector3> Bones = new Dictionary<HumanBodyBones, Vector3>();
            public float HipDrop;
        }

        // ordem: da raiz para as pontas, para que o giro do pai venha antes do filho
        public static readonly HumanBodyBones[] Order =
        {
            HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.Neck, HumanBodyBones.Head,
            HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot,
            HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot,
            HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
            HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
        };

        static readonly Dictionary<string, Pose> library = new Dictionary<string, Pose>();

        static Pose Def(string name, float drop, params (HumanBodyBones bone, Vector3 euler)[] bones)
        {
            var p = new Pose { HipDrop = drop };
            foreach (var (b, e) in bones) p.Bones[b] = e;
            library[name] = p;
            return p;
        }

        static (HumanBodyBones, Vector3)[] With((HumanBodyBones, Vector3)[] a, params (HumanBodyBones, Vector3)[] b)
        {
            var d = new Dictionary<HumanBodyBones, Vector3>();
            foreach (var (k, v) in a) d[k] = v;
            foreach (var (k, v) in b) d[k] = v;
            var list = new List<(HumanBodyBones, Vector3)>();
            foreach (var kv in d) list.Add((kv.Key, kv.Value));
            return list.ToArray();
        }

        static (HumanBodyBones, Vector3) B(HumanBodyBones b, float x, float y = 0f, float z = 0f) => (b, new Vector3(x, y, z));

        public const float SitDrop = 0.5f;

        static HumanPoses()
        {
            Def("EmPe", 0f);
            var sit = new[]
            {
                B(HumanBodyBones.LeftUpperLeg, -84f, -8f), B(HumanBodyBones.RightUpperLeg, -84f, 8f),
                B(HumanBodyBones.LeftLowerLeg, 80f), B(HumanBodyBones.RightLowerLeg, 80f),
                B(HumanBodyBones.LeftUpperArm, -18f, 0f, 38f), B(HumanBodyBones.RightUpperArm, -18f, 0f, -38f),
                B(HumanBodyBones.LeftLowerArm, -35f), B(HumanBodyBones.RightLowerArm, -35f),
                B(HumanBodyBones.Spine, 4f),
            };
            Def("Sentado", SitDrop, sit);
            Def("Bocejo", SitDrop, With(sit, B(HumanBodyBones.LeftUpperArm, -165f, 0f, 12f), B(HumanBodyBones.RightUpperArm, -165f, 0f, -12f),
                B(HumanBodyBones.LeftLowerArm, -25f), B(HumanBodyBones.RightLowerArm, -25f),
                B(HumanBodyBones.Spine, -10f), B(HumanBodyBones.Head, -22f)));
            Def("Cochilando", SitDrop, With(sit, B(HumanBodyBones.Spine, 14f), B(HumanBodyBones.Chest, 8f),
                B(HumanBodyBones.Neck, 18f), B(HumanBodyBones.Head, 26f, 0f, 12f),
                B(HumanBodyBones.LeftUpperArm, -8f, 0f, 36f), B(HumanBodyBones.RightUpperArm, -8f, 0f, -36f),
                B(HumanBodyBones.LeftLowerArm, -20f), B(HumanBodyBones.RightLowerArm, -20f)));
            Def("Deitado", SitDrop + 0.08f, With(sit, B(HumanBodyBones.Spine, -48f), B(HumanBodyBones.Chest, -12f),
                B(HumanBodyBones.Head, 20f, 0f, 16f), B(HumanBodyBones.LeftUpperLeg, -66f, -10f), B(HumanBodyBones.RightUpperLeg, -60f, 12f),
                B(HumanBodyBones.LeftLowerLeg, 58f), B(HumanBodyBones.RightLowerLeg, 66f),
                B(HumanBodyBones.LeftUpperArm, 4f, 0f, 24f), B(HumanBodyBones.RightUpperArm, -40f, 0f, -10f),
                B(HumanBodyBones.LeftLowerArm, -10f), B(HumanBodyBones.RightLowerArm, -60f)));
            Def("Acordando", SitDrop, With(sit, B(HumanBodyBones.Spine, -10f), B(HumanBodyBones.Head, 8f),
                B(HumanBodyBones.RightUpperArm, -125f, 0f, -20f), B(HumanBodyBones.RightLowerArm, -95f)));
            Def("OlharEsquerda", SitDrop, With(sit, B(HumanBodyBones.Neck, 0f, -20f), B(HumanBodyBones.Head, 0f, -38f),
                B(HumanBodyBones.Chest, 0f, -10f)));
            Def("OlharDireita", SitDrop, With(sit, B(HumanBodyBones.Neck, 0f, 20f), B(HumanBodyBones.Head, 0f, 38f),
                B(HumanBodyBones.Chest, 0f, 10f)));
            Def("Susto", SitDrop, With(sit, B(HumanBodyBones.Spine, -18f), B(HumanBodyBones.Head, -8f),
                B(HumanBodyBones.LeftUpperArm, -62f, 0f, 22f), B(HumanBodyBones.RightUpperArm, -62f, 0f, -22f),
                B(HumanBodyBones.LeftLowerArm, -55f), B(HumanBodyBones.RightLowerArm, -55f)));
            Def("Sorriso", SitDrop, With(sit, B(HumanBodyBones.Head, 4f, 0f, -12f)));
        }

        public static Pose Get(string name) => name != null && library.TryGetValue(name, out var p) ? p : library["EmPe"];

        /// <summary>Aplica a mistura de duas poses nos ossos (depois da animação do frame).</summary>
        public static void Apply(Animator animator, Pose from, Pose to, float blend)
        {
            Transform root = animator.transform;
            Transform hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            if (hips == null) return;
            float drop = Mathf.Lerp(from.HipDrop, to.HipDrop, blend);
            hips.position -= root.up * drop;
            foreach (var bone in Order)
            {
                from.Bones.TryGetValue(bone, out Vector3 a);
                to.Bones.TryGetValue(bone, out Vector3 b);
                Vector3 e = Vector3.Lerp(a, b, blend);
                if (e == Vector3.zero) continue;
                Transform t = animator.GetBoneTransform(bone);
                if (t == null) continue;
                Quaternion delta = Quaternion.AngleAxis(e.y, root.up) * Quaternion.AngleAxis(e.x, root.right) *
                                   Quaternion.AngleAxis(e.z, root.forward);
                t.rotation = delta * t.rotation;
            }
        }
    }
}
