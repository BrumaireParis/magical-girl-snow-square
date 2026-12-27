// MagicalGirl: drives the helper bones that Blender drives with constraints. Without it the elbow loses more than a
// third of its thickness in a deep bend, the forearm wrings like a cloth and raised thighs go through the skirt.
// Put it on the model root (the object with the Animator). It runs after animation and IK, in LateUpdate.
using System.Collections.Generic;
using UnityEngine;

namespace MagicalGirl
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)]
    [AddComponentMenu("Magical Girl/Helper Bones")]
    public sealed class MagicalGirlRig : MonoBehaviour
    {
        public enum SkirtMode
        {
            /// <summary>Solve the skirt, unless the playing clip moves the skirt bones itself (the two supplied clips do).</summary>
            Auto,
            Always,
            Never
        }

        [Tooltip("Auto: the skirt follows the legs, unless the clip that is playing already moves the skirt bones.")]
        public SkirtMode skirt = SkirtMode.Auto;
        [Tooltip("Keep skirt and back ribbons outside the legs.")]
        public bool collide = true;
        [Tooltip("Folds in the side of the bodice when an arm is raised (blend shapes pull_L and pull_R).")]
        public bool bodiceFolds = true;
        [Tooltip("Gaze: where the eyes look, towards her left (+) or right (-). Both at 0 leaves the eyes to the clip."), Range(-1f, 1f)]
        public float lookX;
        [Tooltip("Gaze: up (+) or down (-)."), Range(-1f, 1f)]
        public float lookY;

        MagicalGirlSolver solver;
        Transform[] bones;                 // same order as RigData.Bones
        Quaternion[] bindRotation;         // rest rotation of every bone, seen from this transform
        Quaternion[] restLocal;            // rest rotation relative to the parent transform, for the skirt reset
        Vector3[] restLocalPosition;
        int[] skirtAndRibbon;
        bool looked;
        float scale = 1f;                  // model units per metre of the .blend
        Quaternion stand = Quaternion.identity;   // from this transform to the upright character, whatever axes the importer chose
        Vector3 feet;
        struct Fold { public SkinnedMeshRenderer mesh; public int left, right; }
        readonly List<Fold> folds = new List<Fold>();

        /// <summary>True when all bones were found and the helper bones are being driven.</summary>
        public bool Ready { get { return solver != null; } }
        /// <summary>The solver, for other scripts that want its collision bodies.</summary>
        public MagicalGirlSolver Solver { get { return solver; } }
        /// <summary>True when the skirt was solved in this frame, false when it was left to the clip.</summary>
        public bool SkirtSolved { get; private set; }

        void OnEnable() { if (solver == null) Bind(); }

        void Update()
        {
            // Back to rest before the Animator writes: whatever still differs from rest in LateUpdate came from the clip.
            ResetCloth();
        }

        /// <summary>Puts skirt and back ribbons back into their rest pose, so that Auto can tell whether the clip moves them.</summary>
        public void ResetCloth() { if (solver != null && skirt != SkirtMode.Never) ResetSkirt(); }

        void LateUpdate() { if (solver != null) Solve(); }

        /// <summary>Finds the bones and reads their rest pose from the skin. Call again after swapping the model.</summary>
        public bool Bind()
        {
            solver = null; folds.Clear();
            Dictionary<string, Transform> byName = new Dictionary<string, Transform>();
            foreach (Transform t in GetComponentsInChildren<Transform>(true)) if (!byName.ContainsKey(t.name)) byName.Add(t.name, t);
            MagicalGirlSolver s = new MagicalGirlSolver(); Transform[] found = new Transform[s.Count]; List<string> missing = new List<string>();
            for (int i = 0; i < s.Count; i++) if (!byName.TryGetValue(RigData.Bones[i], out found[i])) missing.Add(RigData.Bones[i]);
            if (missing.Count > 0) { Debug.LogError("MagicalGirlRig: bones not found: " + string.Join(", ", missing.ToArray()) + ". Put the component on the model root and leave 'Optimize Game Objects' off.", this); return false; }

            // The bind pose of the skin is the only reliable rest pose: the transforms may already be animated.
            Dictionary<Transform, Matrix4x4> bind = new Dictionary<Transform, Matrix4x4>(); Matrix4x4 toRoot = transform.worldToLocalMatrix;
            foreach (SkinnedMeshRenderer r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Mesh m = r.sharedMesh; if (m == null) continue;
                Transform[] b = r.bones; Matrix4x4[] poses = m.bindposes; Matrix4x4 skin = toRoot * r.transform.localToWorldMatrix;
                for (int i = 0; i < b.Length && i < poses.Length; i++) if (b[i] != null && !bind.ContainsKey(b[i])) bind.Add(b[i], skin * poses[i].inverse);
                Fold f = new Fold(); f.mesh = r; f.left = m.GetBlendShapeIndex("pull_L"); f.right = m.GetBlendShapeIndex("pull_R"); if (f.left >= 0 || f.right >= 0) folds.Add(f);
            }
            bindRotation = new Quaternion[s.Count]; Vector3[] at = new Vector3[s.Count];
            for (int i = 0; i < s.Count; i++)
            {
                Matrix4x4 m; if (!bind.TryGetValue(found[i], out m)) m = toRoot * found[i].localToWorldMatrix;
                bindRotation[i] = Quaternion.LookRotation(m.GetColumn(2), m.GetColumn(1)); at[i] = m.GetColumn(3);
            }
            // Size, turn and place of the character inside this transform, from three bones, and a check that this is the character the numbers belong to.
            int p = RigData.Elbow[1], q = RigData.Elbow[9], h = RigData.PullBones[0];          // shoulders and hips
            Vector3 a = ToUnity(s.Rest[p].t), b0 = ToUnity(s.Rest[q].t), c = ToUnity(s.Rest[h].t);
            scale = Vector3.Distance(at[p], at[q]) / Vector3.Distance(a, b0);
            stand = Quaternion.LookRotation(Vector3.Cross(b0 - a, c - a), a - c) * Quaternion.Inverse(Quaternion.LookRotation(Vector3.Cross(at[q] - at[p], at[h] - at[p]), at[p] - at[h]));
            feet = a - stand * at[p] / scale;
            float worst = 0f; int which = 0;
            for (int i = 0; i < s.Count; i++) { float d = Vector3.Distance(ToBlender(stand * at[i] / scale + feet), s.Rest[i].t); if (d > worst) { worst = d; which = i; } }
            if (!(worst < .01f)) { Debug.LogError("MagicalGirlRig: the rest pose does not match the rig data (" + RigData.Bones[which] + " is " + (worst * 1000f).ToString("0") + " mm off). Is this the MagicalGirl skeleton?", this); return false; }

            List<int> cloth = new List<int>(RigData.Skirt); cloth.AddRange(RigData.Ribbon); skirtAndRibbon = cloth.ToArray();
            restLocal = new Quaternion[s.Count]; restLocalPosition = new Vector3[s.Count];
            foreach (int i in skirtAndRibbon)
            {
                int up = RigData.Parents[i]; Quaternion inv = Quaternion.Inverse(bindRotation[up]); restLocal[i] = inv * bindRotation[i];
                Vector3 size = found[up].lossyScale; Vector3 root = transform.lossyScale; Vector3 v = inv * (at[i] - at[up]);
                restLocalPosition[i] = new Vector3(v.x * root.x / size.x, v.y * root.y / size.y, v.z * root.z / size.z);
            }
            bones = found; solver = s; return true;
        }

        /// <summary>Solves the helper bones for the pose the skeleton has right now.</summary>
        [ContextMenu("Solve now")]
        public void Solve()
        {
            if (solver == null && !Bind()) return;
            bool cloth = skirt == SkirtMode.Always || skirt == SkirtMode.Auto && !ClothMovedByClip(); SkirtSolved = cloth;
            if (cloth) ResetSkirt();
            Quaternion toRoot = Quaternion.Inverse(transform.rotation);
            for (int i = 0; i < solver.Count; i++)
            {
                Quaternion turn = stand * (toRoot * bones[i].rotation * Quaternion.Inverse(bindRotation[i])) * Quaternion.Inverse(stand);
                solver.Pose[i] = new BonePose(Inside(bones[i].position), ToBlender(turn) * solver.Rest[i].r);
            }
            solver.SolveLimbs(); Write(RigData.Limb);
            if (cloth) { solver.SolveSkirt(collide); Write(RigData.Skirt); Write(RigData.Ribbon); }
            bool look = lookX != 0f || lookY != 0f;
            if (look || looked) { solver.SolveEyes(lookX, lookY); foreach (int i in RigData.Eyes) bones[i].position = Outside(solver.Pose[i].t); looked = look; }      // one more time after the last look, to put them back
            if (bodiceFolds)
                foreach (Fold f in folds)
                {
                    if (f.left >= 0) f.mesh.SetBlendShapeWeight(f.left, solver.PullL * 100f);
                    if (f.right >= 0) f.mesh.SetBlendShapeWeight(f.right, solver.PullR * 100f);
                }
        }

        /// <summary>Distance in metres from a world position to one of the collision bodies, negative inside, and the way out in world space.</summary>
        public float Distance(Vector3 world, int body, out Vector3 normal)
        {
            Vector3 n; float d = solver.Distance(Inside(world), body, out n);
            normal = transform.rotation * (Quaternion.Inverse(stand) * ToUnity(n)); return d;
        }

        Vector3 Outside(Vector3 blender) { return transform.TransformPoint(Quaternion.Inverse(stand) * (ToUnity(blender) - feet) * scale); }
        Vector3 Inside(Vector3 world) { return ToBlender(stand * transform.InverseTransformPoint(world) / scale + feet); }

        void Write(int[] which)
        {
            foreach (int i in which)
            {
                BonePose p = solver.Pose[i];
                Quaternion back = Quaternion.Inverse(stand);
                bones[i].rotation = transform.rotation * (back * ToUnity(p.r * Quaternion.Inverse(solver.Rest[i].r)) * stand) * bindRotation[i];
                bones[i].position = Outside(p.t);
            }
        }

        bool ClothMovedByClip()
        {
            foreach (int i in RigData.Skirt)
                if (Quaternion.Angle(bones[i].localRotation, restLocal[i]) > .05f) return true;
            return false;
        }

        void ResetSkirt()
        {
            foreach (int i in skirtAndRibbon) { bones[i].localRotation = restLocal[i]; bones[i].localPosition = restLocalPosition[i]; }
        }

        // The .blend is right-handed with z up and looks along -y; the model in Unity is left-handed with y up and looks along +z.
        public static Vector3 ToBlender(Vector3 v) { return new Vector3(-v.x, -v.z, v.y); }
        public static Vector3 ToUnity(Vector3 v) { return new Vector3(-v.x, v.z, -v.y); }
        public static Quaternion ToBlender(Quaternion q) { return new Quaternion(q.x, q.z, -q.y, q.w); }
        public static Quaternion ToUnity(Quaternion q) { return new Quaternion(q.x, -q.z, q.y, q.w); }
    }
}
