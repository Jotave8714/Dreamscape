using System.Collections.Generic;
using UnityEngine;

namespace Dreamscape.Cutscenes
{
    /// <summary>
    /// Ajustes expressivos somados por cima da animação de captura de movimento (bocejo, cochilo, olhar):
    /// giros de ossos no espaço do personagem (x = inclinar frente/trás em torno do eixo "direita", y = virar, z = rolar).
    /// A animação faz o corpo (sentar, andar, levantar); os ajustes só dão a intenção da cena.
    /// </summary>
    public static class HumanPoses
    {
        public sealed class Pose
        {
            public readonly Dictionary<HumanBodyBones, Vector3> Bones = new Dictionary<HumanBodyBones, Vector3>();
        }

        public static readonly HumanBodyBones[] Order =
        {
            HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest, HumanBodyBones.Neck, HumanBodyBones.Head,
            HumanBodyBones.LeftShoulder, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
            HumanBodyBones.RightShoulder, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
        };

        static readonly Dictionary<string, Pose> library = new Dictionary<string, Pose>();

        static void Def(string name, params (HumanBodyBones b, float x, float y, float z)[] bones)
        {
            var p = new Pose();
            foreach (var (b, x, y, z) in bones) p.Bones[b] = new Vector3(x, y, z);
            library[name] = p;
        }

        const HumanBodyBones Spine = HumanBodyBones.Spine, Chest = HumanBodyBones.Chest, Neck = HumanBodyBones.Neck,
            Head = HumanBodyBones.Head, LUA = HumanBodyBones.LeftUpperArm, RUA = HumanBodyBones.RightUpperArm,
            LLA = HumanBodyBones.LeftLowerArm, RLA = HumanBodyBones.RightLowerArm;

        static HumanPoses()
        {
            Def("Nenhum");
            // espreguiçar/bocejar: braços para cima, cabeça para trás, peito aberto
            Def("Bocejo", (Spine, -6, 0, 0), (Chest, -8, 0, 0), (Neck, -10, 0, 0), (Head, -22, 0, 0));
            // pescando de sono: cabeça cai, ombros caem
            Def("Cochilo", (Spine, 10, 0, 0), (Chest, 6, 0, 0), (Neck, 16, 0, 0), (Head, 24, 0, 10));
            // apagado: tronco cai para trás no pufe, cabeça tomba de lado
            Def("Apagado", (Spine, -26, 0, 0), (Chest, -10, 0, 0), (Neck, 6, 0, 0), (Head, 16, 0, 22));
            Def("OlharEsquerda", (Chest, 0, -10, 0), (Neck, 0, -18, 0), (Head, 0, -34, 0));
            Def("OlharDireita", (Chest, 0, 10, 0), (Neck, 0, 18, 0), (Head, 0, 34, 0));
            Def("CabecaBaixa", (Neck, 10, 0, 0), (Head, 18, 0, 0));
            Def("Inclina", (Head, 4, 0, -14));
        }

        public static Pose Get(string name) => name != null && library.TryGetValue(name, out var p) ? p : library["Nenhum"];

        /// <summary>Soma a mistura de dois ajustes aos ossos já animados neste quadro.</summary>
        public static void Apply(Animator animator, Pose from, Pose to, float blend)
        {
            Transform root = animator.transform;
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
