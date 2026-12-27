// MagicalGirl: swing for twin tails, side locks, ahoge, back ribbons and skirt. Optional; any other spring-bone or
// cloth package can take its place. It runs after MagicalGirlRig and swings around the pose that the clip and the
// helper-bone solver have set, so the clips keep their own hair and skirt motion and gain inertia on top.
using System.Collections.Generic;
using UnityEngine;

namespace MagicalGirl
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(200)]
    [RequireComponent(typeof(MagicalGirlRig))]
    [AddComponentMenu("Magical Girl/Swing")]
    public sealed class MagicalGirlSpring : MonoBehaviour
    {
        [System.Serializable]
        public sealed class Group
        {
            public string label;
            [Tooltip("First bone of every chain; the chain runs down through the only child bone.")]
            public string[] roots;
            [Tooltip("How fast a piece returns to its pose, per second.")]
            public float stiffness;
            [Range(0f, 1f), Tooltip("Speed lost per 1/60 s.")]
            public float drag;
            [Tooltip("Metres per second squared. The pose already hangs, so a little goes a long way.")]
            public float gravity;
            [Tooltip("Distance kept from the body, in metres.")]
            public float radius;
            [Tooltip("Collision bodies: 0-3 legs, 4 trunk, 5-8 arms, 9 hips.")]
            public int[] bodies;
            public Group() { }
            public Group(string label, float stiffness, float drag, float gravity, float radius, int[] bodies, params string[] roots) { this.label = label; this.stiffness = stiffness; this.drag = drag; this.gravity = gravity; this.radius = radius; this.bodies = bodies; this.roots = roots; }
        }

        [Range(0f, 1f), Tooltip("0: only the pose. 1: full swing.")]
        public float amount = 1f;
        public Vector3 wind;
        public Group[] groups = Defaults();

        public static Group[] Defaults()
        {
            string[] skirt = new string[RigData.Chains]; for (int i = 0; i < skirt.Length; i++) skirt[i] = "skirt_" + i + "_1";
            return new Group[]
            {
                new Group("Twin tails", 7f, .10f, .6f, .023f, new int[] { 4, 5, 6, 7, 8 }, "tail1.L", "tail1.R"),
                new Group("Side locks", 14f, .16f, .3f, 0f, new int[0], "sidelock.L", "sidelock.R"),
                new Group("Ahoge", 22f, .14f, 0f, 0f, new int[0], "ahoge1"),
                new Group("Back ribbons", 7f, .12f, .6f, .019f, new int[] { 0, 1, 2, 3 }, "bowtail1.L", "bowtail1.R"),
                new Group("Skirt", 16f, .20f, .2f, .012f, new int[] { 0, 1, 2, 3 }, skirt)
            };
        }

        sealed class Joint { public Transform bone; public Vector3 tail; public float length; public Quaternion pose; public Vector3 now, before; public float[] margin; }
        sealed class Chain { public Group group; public Joint[] joints; }
        readonly List<Chain> chains = new List<Chain>();
        MagicalGirlRig rig;
        float lastStep;
        Vector3 lastPosition;

        void OnEnable() { chains.Clear(); }
        void OnDisable() { Rest(); }

        void Update()
        {
            Rest();                                                  // the clip writes over this; bones it does not touch start from their pose again
            if (rig != null) rig.ResetCloth();
        }

        void LateUpdate() { Step(Time.deltaTime); }

        /// <summary>Forget all momentum, for example after a teleport.</summary>
        public void Settle() { chains.Clear(); }

        void Rest()
        {
            foreach (Chain c in chains) foreach (Joint j in c.joints) j.bone.localRotation = j.pose;
        }

        bool Build()
        {
            rig = GetComponent<MagicalGirlRig>(); if (rig == null || !rig.Ready && !rig.Bind()) return false;
            Dictionary<string, Transform> byName = new Dictionary<string, Transform>();
            foreach (Transform t in GetComponentsInChildren<Transform>(true)) if (!byName.ContainsKey(t.name)) byName.Add(t.name, t);
            foreach (Group g in groups)
                foreach (string root in g.roots)
                {
                    Transform t; if (!byName.TryGetValue(root, out t)) { Debug.LogWarning("MagicalGirlSpring: no bone " + root, this); continue; }
                    List<Transform> line = new List<Transform>(); while (t != null) { line.Add(t); t = t.childCount > 0 ? t.GetChild(0) : null; }
                    Chain c = new Chain(); c.group = g; c.joints = new Joint[line.Count]; Vector3 along = Vector3.zero;
                    for (int i = 0; i < line.Count; i++)
                    {
                        Joint j = new Joint(); j.bone = line[i]; j.pose = line[i].localRotation; Vector3 at = line[i].position;
                        if (i + 1 < line.Count) along = line[i + 1].position - at; else if (line.Count == 1) along = transform.up * (-.06f * transform.lossyScale.y);      // the last piece is taken to be as long as the one before
                        j.length = along.magnitude; j.tail = Quaternion.Inverse(line[i].rotation) * along; j.now = j.before = at + along; j.margin = new float[g.bodies.Length];
                        for (int b = 0; b < g.bodies.Length; b++) { Vector3 n; j.margin[b] = Mathf.Min(g.radius, Mathf.Max(0f, rig.Distance(j.now, g.bodies[b], out n))); }      // what lies close in the pose may stay that close
                        c.joints[i] = j;
                    }
                    chains.Add(c);
                }
            lastPosition = transform.position; lastStep = 0f; return chains.Count > 0;
        }

        /// <summary>Advances the swing by dt seconds. LateUpdate calls it; call it yourself for a fixed-rate capture.</summary>
        public void Step(float dt)
        {
            if (chains.Count == 0 && !Build() || dt <= 0f) return;
            foreach (Chain c in chains) foreach (Joint j in c.joints) j.pose = j.bone.localRotation;
            float size = transform.lossyScale.y; if (Vector3.Distance(transform.position, lastPosition) > 2f * size) foreach (Chain c in chains) foreach (Joint j in c.joints) { Vector3 v = transform.position - lastPosition; j.now += v; j.before += v; }
            lastPosition = transform.position; int steps = dt > 1f / 45f ? Mathf.Min(4, (int)(dt * 60f) + 1) : 1; float h = Mathf.Min(dt, .1f) / steps;
            for (int s = 0; s < steps; s++) { foreach (Chain c in chains) Swing(c, h, size); lastStep = h; }
        }

        void Swing(Chain c, float h, float size)
        {
            Group g = c.group; float keep = Mathf.Pow(1f - g.drag, h * 60f) * (lastStep > 0f ? h / lastStep : 0f), pull = 1f - Mathf.Exp(-g.stiffness * h);
            Vector3 push = (Vector3.down * g.gravity + wind) * (h * h * size);
            foreach (Joint j in c.joints)
            {
                Transform up = j.bone.parent; Quaternion q = up.rotation * j.pose; Vector3 at = j.bone.position, aim = q * j.tail;
                Vector3 next = j.now + (j.now - j.before) * keep + push; next += (at + aim - next) * pull;
                next = at + (next - at).normalized * j.length;
                for (int b = 0; b < g.bodies.Length; b++)
                {
                    Vector3 n; float d = rig.Distance(next, g.bodies[b], out n);
                    if (d < j.margin[b]) { next += n * ((j.margin[b] - d) * size); next = at + (next - at).normalized * j.length; }
                }
                j.before = j.now; j.now = next;
                j.bone.rotation = Quaternion.Slerp(q, Quaternion.FromToRotation(aim, next - at) * q, amount);
            }
        }
    }
}
