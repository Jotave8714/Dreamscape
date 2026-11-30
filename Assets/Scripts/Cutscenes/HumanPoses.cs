using System.Collections.Generic;
using UnityEngine;

namespace Dreamscape.Cutscenes
{
    /// <summary>
    /// Poses de cutscene como ajustes sobre a animação base (Idle): valores de músculo do avatar humanoide
    /// somados ao que a animação já faz, mais quanto o quadril desce (sentar) e quanto o tronco inclina.
    /// </summary>
    public static class HumanPoses
    {
        public sealed class Pose
        {
            public readonly Dictionary<string, float> Muscles = new Dictionary<string, float>();
            public float HipDrop;      // metros
            public float BodyPitch;    // graus; positivo inclina para trás
        }

        static readonly Dictionary<string, Pose> library = new Dictionary<string, Pose>();

        static Pose Def(string name, float hipDrop, float pitch, params (string muscle, float value)[] values)
        {
            var p = new Pose { HipDrop = hipDrop, BodyPitch = pitch };
            foreach (var (m, v) in values)
            {
                if (m.StartsWith("*"))
                {
                    p.Muscles["Left " + m.Substring(1)] = v;
                    p.Muscles["Right " + m.Substring(1)] = v;
                }
                else p.Muscles[m] = v;
            }
            library[name] = p;
            return p;
        }

        static HumanPoses()
        {
            Def("EmPe", 0f, 0f);
            var sit = new (string, float)[]
            {
                ("*Upper Leg Front-Back", 0.95f), ("*Lower Leg Stretch", -0.95f), ("*Foot Up-Down", 0.15f),
                ("*Upper Leg In-Out", 0.12f), ("*Forearm Stretch", -0.35f), ("*Arm Down-Up", -0.15f),
            };
            Def("Sentado", 0.55f, 4f, sit);
            Def("Bocejo", 0.55f, 10f, Concat(sit, ("*Arm Down-Up", 0.9f), ("*Forearm Stretch", 0.6f),
                ("*Arm Front-Back", 0.15f), ("Head Nod Down-Up", 0.55f), ("Neck Nod Down-Up", 0.3f)));
            Def("Cochilando", 0.6f, 6f, Concat(sit, ("Head Nod Down-Up", -0.75f), ("Neck Nod Down-Up", -0.55f),
                ("Spine Front-Back", 0.25f), ("Chest Front-Back", 0.2f), ("*Arm Down-Up", -0.4f),
                ("Head Tilt Left-Right", 0.25f)));
            Def("Deitado", 0.62f, 62f, Concat(sit, ("*Upper Leg Front-Back", 0.55f), ("*Lower Leg Stretch", -0.45f),
                ("Head Nod Down-Up", 0.1f), ("Head Tilt Left-Right", 0.35f), ("*Arm Down-Up", -0.3f),
                ("*Forearm Stretch", -0.6f), ("*Arm Front-Back", 0.2f)));
            Def("Acordando", 0.57f, 14f, Concat(sit, ("Head Nod Down-Up", 0.15f), ("Right Arm Down-Up", 0.55f),
                ("Right Forearm Stretch", -0.9f), ("Right Arm Front-Back", 0.6f)));
            Def("OlharEsquerda", 0.55f, 4f, Concat(sit, ("Head Turn Left-Right", -0.85f), ("Neck Turn Left-Right", -0.5f),
                ("Spine Twist Left-Right", -0.2f)));
            Def("OlharDireita", 0.55f, 4f, Concat(sit, ("Head Turn Left-Right", 0.85f), ("Neck Turn Left-Right", 0.5f),
                ("Spine Twist Left-Right", 0.2f)));
            Def("Susto", 0.55f, -8f, Concat(sit, ("Spine Front-Back", -0.45f), ("Chest Front-Back", -0.3f),
                ("Head Nod Down-Up", 0.3f), ("*Arm Down-Up", 0.25f), ("*Forearm Stretch", -0.7f),
                ("*Arm Front-Back", 0.55f), ("*Hand In-Out", 0.4f)));
            Def("Sorriso", 0.55f, 2f, Concat(sit, ("Head Tilt Left-Right", -0.3f), ("Head Nod Down-Up", 0.1f)));
        }

        static (string, float)[] Concat((string, float)[] a, params (string, float)[] b)
        {
            var list = new List<(string, float)>(a);
            foreach (var x in b)
            {
                list.RemoveAll(e => e.Item1 == x.Item1); // ordem garante que o ajuste vence a base
                list.Add(x);
            }
            return list.ToArray();
        }

        public static Pose Get(string name) => name != null && library.TryGetValue(name, out var p) ? p : library["EmPe"];

        static Dictionary<string, int> index;

        /// <summary>Índice de cada músculo no array do HumanPose.</summary>
        public static int MuscleIndex(string muscle)
        {
            if (index == null)
            {
                index = new Dictionary<string, int>();
                for (int i = 0; i < HumanTrait.MuscleCount; i++) index[HumanTrait.MuscleName[i]] = i;
            }
            return index.TryGetValue(muscle, out int k) ? k : -1;
        }
    }
}
