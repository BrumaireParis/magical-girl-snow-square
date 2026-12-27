// MagicalGirl: the helper bones of the Blender rig, solved in the engine.
// Everything here works in the rest space of the Blender armature (right-handed, z up, metres), so it does not
// care how the importer turned the bone axes. MagicalGirlRig.cs translates to and from Unity transforms.
using UnityEngine;

namespace MagicalGirl
{
    /// <summary>Position and rotation of one bone in armature space.</summary>
    public struct BonePose
    {
        public Vector3 t;
        public Quaternion r;
        public BonePose(Vector3 position, Quaternion rotation) { t = position; r = rotation; }
        public static BonePose operator *(BonePose a, BonePose b) { return new BonePose(a.t + a.r * b.t, a.r * b.r); }
        public Vector3 Apply(Vector3 p) { return t + r * p; }
        public BonePose Inverse() { Quaternion q = Quaternion.Inverse(r); return new BonePose(q * (-t), q); }
    }

    /// <summary>
    /// Elbow, crook, ankle, twist, skirt and back-ribbon bones from the poses of the ordinary body bones.
    /// The steps and their order are those of the constraints and drivers in the .blend file.
    /// </summary>
    public sealed class MagicalGirlSolver
    {
        public readonly int Count = RigData.Bones.Length;
        /// <summary>In: poses of the body bones. Out: poses of the driven bones as well.</summary>
        public readonly BonePose[] Pose;
        public readonly BonePose[] Rest;
        /// <summary>0..1 for the fold blend shapes of the bodice, left and right.</summary>
        public float PullL, PullR;
        readonly BonePose[] fromParent;     // rest pose relative to the rest pose of the parent
        readonly bool[] driven;
        readonly int[] yields;              // place of a bone in RigData.Yield, -1 for all others

        public MagicalGirlSolver()
        {
            Pose = new BonePose[Count]; Rest = new BonePose[Count]; fromParent = new BonePose[Count]; driven = new bool[Count]; yields = new int[Count];
            for (int i = 0; i < Count; i++)
            {
                int k = i * 7; float[] d = RigData.Rest;
                Rest[i] = new BonePose(new Vector3(d[k], d[k + 1], d[k + 2]), new Quaternion(d[k + 3], d[k + 4], d[k + 5], d[k + 6]));
                Pose[i] = Rest[i]; yields[i] = System.Array.IndexOf(RigData.Yield, i);
            }
            for (int i = 0; i < Count; i++)
                fromParent[i] = RigData.Parents[i] < 0 ? Rest[i] : Rest[RigData.Parents[i]].Inverse() * Rest[i];
            foreach (int i in RigData.Limb) driven[i] = true;
            foreach (int i in RigData.Skirt) driven[i] = true;
            foreach (int i in RigData.Ribbon) driven[i] = true;
            foreach (int i in RigData.Eyes) driven[i] = true;
        }

        public bool IsDriven(int bone) { return driven[bone]; }

        /// <summary>Elbows, crooks, ankles, twist bones and the fold weights.</summary>
        public void SolveLimbs()
        {
            for (int i = 0; i < RigData.Elbow.Length; i += 4) Elbow(RigData.Elbow[i], RigData.Elbow[i + 1], RigData.Elbow[i + 2], RigData.Elbow[i + 3], i / 4);
            for (int i = 0; i < RigData.Ankle.Length; i += 2) Half(RigData.Ankle[i], RigData.Ankle[i + 1], Vector3.zero);
            for (int i = 0; i < RigData.Twist.Length; i += 3) Twist(RigData.Twist[i], RigData.Twist[i + 1], RigData.Twist[i + 2]);
            PullL = Pull(RigData.PullBones[0], RigData.PullBones[1]); PullR = Pull(RigData.PullBones[0], RigData.PullBones[2]);
        }

        /// <summary>Twelve skirt chains, then the ribbons and the bow that ride on them.</summary>
        public void SolveSkirt(bool collide)
        {
            int[] L = RigData.Legs;                                  // thigh L, shin L, thigh R, shin R
            float eL = 1f - (Pose[L[0]].t.z - Pose[L[1]].t.z) / RigData.ThighDrop, eR = 1f - (Pose[L[2]].t.z - Pose[L[3]].t.z) / RigData.ThighDrop;
            Quaternion tL = LocalInArmature(L[0]), tR = LocalInArmature(L[2]);
            for (int c = 0; c < RigData.Chains; c++)
            {
                int k = c * RigData.ChainStride; float[] w = RigData.ChainWeights;
                int b = RigData.Skirt[c * 4]; Free(b);
                AddRotation(b, tL, w[k]); AddRotation(b, tR, w[k + 1]);
                AddRotation(b, tL, w[k + 2] * Step(RigData.HighFrom, RigData.HighTo, eL) * (1f - w[k + 4] * Step(RigData.BothFrom, RigData.BothTo, eR)));
                AddRotation(b, tR, w[k + 3] * Step(RigData.HighFrom, RigData.HighTo, eR) * (1f - w[k + 4] * Step(RigData.BothFrom, RigData.BothTo, eL)));
                float up = Mathf.Min(1f, w[k + 5] * Step(RigData.DroopFrom, RigData.DroopTo, eL) + w[k + 6] * Step(RigData.DroopFrom, RigData.DroopTo, eR));
                float lie = 1f - Mathf.Min(RigData.LieMax, w[k + 7] * Step(RigData.LieFrom, RigData.LieTo, eL) + w[k + 8] * Step(RigData.LieFrom, RigData.LieTo, eR));
                for (int j = 1; j < 4; j++)
                {
                    b = RigData.Skirt[c * 4 + j]; Free(b);
                    Aim(b, RigData.Down, RigData.DroopWeight[j - 1] * up * lie);
                    if (collide)
                        for (int m = 0; m < 4; m++)
                            if (w[k + 9 + m] > 0f) Pose[b].t = Outside(Pose[b].t, m, RigData.SkirtDistance);
                }
            }
            for (int i = 0; i < RigData.Ribbon.Length; i++)
            {
                int b = RigData.Ribbon[i]; Free(b);
                int on = RigData.RibbonOn[i]; if (on >= 0) AddRotation(b, LocalInArmature(on), RigData.RibbonWeight[i]);
                int side = RigData.RibbonSide[i];                    // 0 left, 2 right, -1 no collision
                if (collide && side >= 0) { Pose[b].t = Outside(Pose[b].t, side, RigData.RibbonDistance); Pose[b].t = Outside(Pose[b].t, side + 1, RigData.RibbonDistance); }
                if (yields[b] >= 0) GiveWay(b, yields[b]);
            }
        }

        /// <summary>Gaze: slides both irises. x towards her left, y up, each -1..1.</summary>
        public void SolveEyes(float x, float y)
        {
            x = Mathf.Clamp(x, -1f, 1f); y = Mathf.Clamp(y, -1f, 1f); Quaternion turn = Pose[RigData.Head].r * Quaternion.Inverse(Rest[RigData.Head].r);
            for (int i = 0; i < RigData.Eyes.Length; i++) { int b = RigData.Eyes[i]; Free(b); Pose[b].t += turn * (Point(RigData.LookX, i) * x + Point(RigData.LookY, i) * y); }
        }

        // ---- single constraints -------------------------------------------------------------------------------
        void Free(int b) { Pose[b] = Pose[RigData.Parents[b]] * fromParent[b]; }

        /// <summary>Rotation of a bone relative to its parent, as if the parent were at rest, along the armature axes.</summary>
        Quaternion LocalInArmature(int b)
        {
            Quaternion free = Pose[RigData.Parents[b]].r * fromParent[b].r;
            return Rest[b].r * (Quaternion.Inverse(free) * Pose[b].r) * Quaternion.Inverse(Rest[b].r);
        }

        static Vector3 Point(float[] d, int i) { return new Vector3(d[i * 3], d[i * 3 + 1], d[i * 3 + 2]); }

        /// <summary>A loop of the back bow swings back a little when a wrist or the knuckles of either hand come near it.</summary>
        void GiveWay(int b, int n)
        {
            int hips = RigData.PullBones[0]; BonePose moved = Pose[hips] * Rest[hips].Inverse(); Vector3 middle = moved.Apply(Point(RigData.YieldMid, n / 2)); float near = float.MaxValue;
            foreach (int h in RigData.YieldHands) near = Mathf.Min(near, Vector3.Distance(Pose[h].t, middle));
            float w = Step(-RigData.YieldFar, -RigData.YieldNear, -near); if (w <= 0f) return;
            float[] q = RigData.YieldTurn; Pose[b].r = Quaternion.Slerp(Pose[b].r, moved.r * new Quaternion(q[n * 4], q[n * 4 + 1], q[n * 4 + 2], q[n * 4 + 3]), w);
        }

        void Half(int b, int target, Vector3 offset)
        {
            Free(b); Quaternion q = Quaternion.Inverse(Rest[b].r) * LocalInArmature(target) * Rest[b].r;
            Pose[b].t += Pose[b].r * offset; Pose[b].r = Quaternion.Slerp(Pose[b].r, Pose[b].r * q, .5f);
        }

        void Elbow(int b, int upper, int lower, int hand, int n)
        {
            float a = Vector3.Distance(Rest[upper].t, Rest[lower].t), f = Vector3.Distance(Rest[lower].t, Rest[hand].t), d = Vector3.Distance(Rest[upper].t, Rest[hand].t);
            float p = (a - f) * (a - f), q4 = 4f * a * f, c = Vector3.Distance(Pose[upper].t, Pose[hand].t);
            float q = Mathf.Max(.05f, (c * c - p) / q4), h = Mathf.Sqrt(q), h0 = Mathf.Sqrt((d * d - p) / q4);
            float g = RigData.ElbowSize[n * 4] * Mathf.Clamp(h0 / h - (1f + RigData.ElbowSize[n * 4 + 1]), 0f, RigData.ElbowSize[n * 4 + 2]);
            Half(b, lower, new Vector3(0f, g * h, RigData.ElbowSize[n * 4 + 3] * g * Mathf.Sqrt(Mathf.Max(0f, 1f - q))));
        }

        void Twist(int b, int target, int sign)
        {
            Free(b); Quaternion free = Pose[RigData.Parents[target]].r * fromParent[target].r, q = Quaternion.Inverse(free) * Pose[target].r;
            // Turn about the long axis: the y of the Y-X-Z Euler angles, from the solution with the smaller angles (a thigh lifted past 90 degrees flips the other one).
            float r01 = 2f * (q.x * q.y - q.w * q.z), r11 = 1f - 2f * (q.x * q.x + q.z * q.z), r20 = 2f * (q.x * q.z - q.w * q.y), r21 = 2f * (q.y * q.z + q.w * q.x), r22 = 1f - 2f * (q.x * q.x + q.y * q.y);
            float cx = Mathf.Sqrt(r20 * r20 + r22 * r22), y = Mathf.Atan2(-r20, r22);
            if (Mathf.Abs(Mathf.Atan2(r21, cx)) + Mathf.Abs(y) + Mathf.Abs(Mathf.Atan2(-r01, r11)) > Mathf.Abs(Mathf.Atan2(r21, -cx)) + Mathf.Abs(Mathf.Atan2(r20, -r22)) + Mathf.Abs(Mathf.Atan2(r01, -r11))) y = Mathf.Atan2(r20, -r22);
            y *= RigData.TwistWeight * sign;
            Pose[b].r = Pose[b].r * new Quaternion(0f, Mathf.Sin(y * .5f), 0f, Mathf.Cos(y * .5f));
        }

        float Pull(int hips, int elbow)
        {
            int s = elbow == RigData.PullBones[1] ? 0 : 2;
            return Mathf.Clamp01((Vector3.Distance(Pose[hips].t, Pose[elbow].t) - RigData.PullRange[s]) / RigData.PullRange[s + 1]);
        }

        /// <summary>Copy Rotation, mix mode Add: Euler angles of target and bone are added, then blended in by the weight.</summary>
        void AddRotation(int b, Quaternion targetInArmature, float w)
        {
            if (w <= 0f) return;
            Quaternion free = Pose[RigData.Parents[b]].r * fromParent[b].r, own = Quaternion.Inverse(free) * Pose[b].r;
            Vector3 e0 = Euler(own, Vector3.zero), e1 = Euler(Quaternion.Inverse(Rest[b].r) * targetInArmature * Rest[b].r, e0);
            Pose[b].r = free * Quaternion.Slerp(own, FromEuler(e0 + e1), w);
        }

        /// <summary>Damped Track of the bone's long axis (y) towards a point.</summary>
        void Aim(int b, Vector3 point, float w)
        {
            if (w <= 0f) return;
            Vector3 from = Pose[b].r * new Vector3(0f, 1f, 0f), to = (point - Pose[b].t).normalized, axis = Vector3.Cross(from, to);
            float sin = axis.magnitude, cos = Vector3.Dot(from, to); if (sin < 1e-7f) return;
            float half = Mathf.Atan2(sin, cos) * .5f; axis = axis * (Mathf.Sin(half) / sin);
            Pose[b].r = Quaternion.Slerp(Pose[b].r, new Quaternion(axis.x, axis.y, axis.z, Mathf.Cos(half)) * Pose[b].r, w);
        }

        /// <summary>Keeps a point at least this far outside one of the leg bodies (a chain of tapered pieces with round ends).</summary>
        public Vector3 Outside(Vector3 p, int body, float distance)
        {
            Vector3 n; float s = Distance(p, body, out n); return s < distance ? p + n * (distance - s) : p;
        }

        /// <summary>Signed distance to collision body number 'body' and the direction out of it.</summary>
        public float Distance(Vector3 world, int body, out Vector3 normal)
        {
            int bone = RigData.BodyBone[body], first = RigData.BodyFirst[body], last = RigData.BodyFirst[body + 1] - 1; float[] d = RigData.BodyPoints;
            BonePose m = Pose[bone] * Rest[bone].Inverse(); Vector3 p = m.Inverse().Apply(world); float best = float.MaxValue; normal = new Vector3(0f, 0f, 1f);
            for (int i = first; i < last; i++)
            {
                Vector3 a = new Vector3(d[i * 4], d[i * 4 + 1], d[i * 4 + 2]), b = new Vector3(d[i * 4 + 4], d[i * 4 + 5], d[i * 4 + 6]); float ra = d[i * 4 + 3], rb = d[i * 4 + 7];
                float len = Vector3.Distance(a, b); Vector3 ax = (b - a) / len; float s = Vector3.Dot(p - a, ax); Vector3 side = p - a - ax * s; float rho = side.magnitude; side = rho > 1e-6f ? side / rho : Vector3.Cross(ax, new Vector3(0f, 1f, 0f)).normalized;
                Vector3 n; float dist;
                if (s < 0f && i == first) { Vector3 q = p - a; float l = q.magnitude; n = l > 1e-6f ? q / l : ax * -1f; dist = l - ra; }
                else if (s > len && i == last - 1) { Vector3 q = p - b; float l = q.magnitude; n = l > 1e-6f ? q / l : ax; dist = l - rb; }
                else
                {
                    float dr = rb - ra, u = Mathf.Clamp01((s * len + (rho - ra) * dr) / (len * len + dr * dr)), qs = s - u * len, qr = rho - (ra + u * dr), l = Mathf.Sqrt(qs * qs + qr * qr), inv = 1f / Mathf.Sqrt(len * len + dr * dr);
                    bool inside = (rho - ra) * len - s * dr < 0f;
                    if (l < 1e-6f || inside && (u <= 0f || u >= 1f)) { n = side * (len * inv) - ax * (dr * inv); dist = inside ? -l : l; }
                    else { float g = inside ? -1f : 1f; n = (ax * qs + side * qr) * (g / l); dist = g * l; }
                }
                if (Mathf.Abs(dist) < Mathf.Abs(best)) { best = dist; normal = n; }
            }
            normal = m.r * normal; return best;
        }

        // ---- angles, in the convention of the authoring tool ---------------------------------------------------
        static float Step(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3f - 2f * x); }
        static Quaternion FromEuler(Vector3 e)
        {
            float x = e.x * .5f, y = e.y * .5f, z = e.z * .5f;
            return new Quaternion(0f, 0f, Mathf.Sin(z), Mathf.Cos(z)) * new Quaternion(0f, Mathf.Sin(y), 0f, Mathf.Cos(y)) * new Quaternion(Mathf.Sin(x), 0f, 0f, Mathf.Cos(x));
        }
        /// <summary>X-Y-Z Euler angles in radians; of the two solutions the one nearer to 'old'.</summary>
        static Vector3 Euler(Quaternion q, Vector3 old)
        {
            float m00 = 1f - 2f * (q.y * q.y + q.z * q.z), m10 = 2f * (q.x * q.y + q.w * q.z), m20 = 2f * (q.x * q.z - q.w * q.y), m21 = 2f * (q.y * q.z + q.w * q.x), m22 = 1f - 2f * (q.x * q.x + q.y * q.y);
            float cy = Mathf.Sqrt(m00 * m00 + m10 * m10);
            if (cy < 2e-6f) { float m12 = 2f * (q.y * q.z - q.w * q.x), m11 = 1f - 2f * (q.x * q.x + q.z * q.z); return new Vector3(Mathf.Atan2(-m12, m11), Mathf.Atan2(-m20, cy), 0f); }
            Vector3 a = Near(new Vector3(Mathf.Atan2(m21, m22), Mathf.Atan2(-m20, cy), Mathf.Atan2(m10, m00)), old), b = Near(new Vector3(Mathf.Atan2(-m21, -m22), Mathf.Atan2(-m20, -cy), Mathf.Atan2(-m10, -m00)), old);
            return Away(a, old) > Away(b, old) ? b : a;
        }
        static float Away(Vector3 a, Vector3 b) { return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y) + Mathf.Abs(a.z - b.z); }
        static Vector3 Near(Vector3 e, Vector3 old) { return new Vector3(Wrap(e.x, old.x), Wrap(e.y, old.y), Wrap(e.z, old.z)); }
        static float Wrap(float a, float old) { const float turn = 6.28318531f; return a - turn * Mathf.Floor((a - old) / turn + .5f); }
    }
}
