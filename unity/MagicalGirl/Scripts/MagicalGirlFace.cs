// MagicalGirl: one place for the expressions. Other scripts set them by name, 0..1, and need not care what else is on the face:
// a vowel takes the mouth over from a smile, a blink takes the lids over from a wide or a narrowed eye, two mouths share one mouth.
// It also copies the blend shapes to the faces of the lower levels of detail, because clips and most lip-sync tools only write to the nearest one.
using System.Collections.Generic;
using UnityEngine;

namespace MagicalGirl
{
    /// <summary>How the sliders of the .blend turn into weights of the blend shapes (the drivers of the rig, mg_head.mixing). Plain numbers, no engine types.</summary>
    public static class FaceMix
    {
        /// <summary>The sliders. Every one is also the name of a blend shape.</summary>
        public static readonly string[] Sliders = {
            "blink", "joy", "angry", "wide", "sad", "soft", "mouth_smile", "mouth_laugh", "mouth_a", "mouth_i", "mouth_u", "mouth_o", "mouth_e", "mouth_shout", "mouth_grin", "mouth_up", "mouth_pout", "mouth_frown", "tongue_out",
            "brow_up", "brow_down", "brow_worry", "iris_small", "blink_L", "blink_R", "wink_L", "wink_R" };
        /// <summary>Blend shapes without a slider: corrections of the lids for closed eyes with a sad or an angry brow, and the tongue itself, which waits until the lips are out of its way.</summary>
        public static readonly string[] Extra = { "blink_sad", "blink_angry", "tongue_out_inner" };
        const int Blink = 0, Joy = 1, Angry = 2, Wide = 3, Sad = 4, Soft = 5, Smile = 6, Laugh = 7, A = 8, I = 9, U = 10, O = 11, E = 12, Shout = 13, Grin = 14, Up = 15, Pout = 16, Frown = 17, Tongue = 18, BlinkL = 23, BlinkR = 24, WinkL = 25, WinkR = 26;

        /// <summary>s: the sliders, 0..1. w: the weights, 0..1, first those of Sliders, then those of Extra.</summary>
        public static void Mix(float[] s, float[] w)
        {
            for (int i = 0; i < Sliders.Length; i++) w[i] = s[i];
            float vowels = s[A] + s[I] + s[U] + s[E] + s[O], moods = s[Smile] + s[Laugh] + s[Shout] + s[Grin] + s[Tongue] + s[Frown] + s[Pout], shareV = 1f / Mathf.Max(1f, vowels), shareM = 1f / Mathf.Max(1f, moods);
            foreach (int k in Vowels) w[k] = s[k] * shareV;
            foreach (int k in Open) w[k] = s[k] * Rest(.9f * vowels) * shareM;
            w[Smile] = s[Smile] * Rest(.75f * (s[A] + s[I] + s[E]) + .9f * (s[U] + s[O])) * shareM;
            float tight = Rest(.75f * (s[A] + s[E]) + .85f * (s[I] + s[U] + s[O])) * shareM; w[Frown] = s[Frown] * tight; w[Pout] = s[Pout] * tight;
            w[Up] = s[Up] * Rest(.45f * vowels + .85f * (s[Smile] + s[Laugh] + s[Grin]) + s[Shout] + s[Tongue] + s[Frown] + s[Pout]);
            float open = 1f - s[Blink], still = open * (1f - s[Joy]), both = still * Rest(s[BlinkL] + s[BlinkR] + s[WinkL] + s[WinkR]);
            w[Joy] = s[Joy] * open; w[Soft] = s[Soft] * both; w[Wide] = s[Wide] * both; w[WinkL] = s[WinkL] * still; w[WinkR] = s[WinkR] * still;
            w[BlinkL] = s[BlinkL] * still * (1f - s[WinkL]); w[BlinkR] = s[BlinkR] * still * (1f - s[WinkR]);
            int n = Sliders.Length; float shut = Mathf.Min(1f, s[Blink] + s[Joy]), t = Mathf.Clamp01((s[Tongue] - .72f) / .28f);
            w[n] = s[Sad] * shut; w[n + 1] = s[Angry] * shut; w[n + 2] = t * t * (3f - 2f * t) * Rest(vowels + moods - s[Tongue] - s[Grin]);
        }
        static readonly int[] Vowels = { A, I, U, O, E }, Open = { Laugh, Shout, Grin, Tongue };
        static float Rest(float taken) { return 1f - Mathf.Min(1f, taken); }
    }

    [DisallowMultipleComponent]
    [DefaultExecutionOrder(150)]
    [AddComponentMenu("Magical Girl/Face")]
    public sealed class MagicalGirlFace : MonoBehaviour
    {
        [Tooltip("SK_MG_Face_LOD0. Found by itself when left empty.")]
        public SkinnedMeshRenderer master;
        [Tooltip("Off: the mixing rules only apply while expressions are set through this component; the clips of this package are mixed already.\nOn: they also apply to what other components write to the face mesh. Switch on for lip-sync tools.")]
        public bool mixEverything;

        sealed class Copy { public SkinnedMeshRenderer mesh; public int[] from; }
        readonly List<Copy> copies = new List<Copy>();
        readonly float[] set = new float[FaceMix.Sliders.Length], now = new float[FaceMix.Sliders.Length], weight = new float[FaceMix.Sliders.Length + FaceMix.Extra.Length];
        int[] shape;                       // blend shape of every entry of 'weight'
        bool written;

        void OnEnable() { Find(); }

        void Update()
        {
            // Back to zero before the Animator writes: what is not zero in LateUpdate came from a clip or another component, not from us.
            if (written) { for (int i = 0; i < shape.Length; i++) if (shape[i] >= 0) master.SetBlendShapeWeight(shape[i], 0f); written = false; }
        }

        void LateUpdate()
        {
            if (master == null || shape == null) return;
            bool any = mixEverything; for (int i = 0; i < set.Length; i++) any |= set[i] > 0f;
            if (any)
            {
                for (int i = 0; i < set.Length; i++) now[i] = Mathf.Max(set[i], shape[i] < 0 ? 0f : Mathf.Clamp01(master.GetBlendShapeWeight(shape[i]) / 100f));
                FaceMix.Mix(now, weight); for (int i = 0; i < shape.Length; i++) if (shape[i] >= 0) master.SetBlendShapeWeight(shape[i], weight[i] * 100f);
                written = true;
            }
            foreach (Copy c in copies)
                if (c.mesh != null) for (int i = 0; i < c.from.Length; i++) if (c.from[i] >= 0) c.mesh.SetBlendShapeWeight(i, master.GetBlendShapeWeight(c.from[i]));
        }

        /// <summary>Looks for the face meshes. Call again after swapping the model.</summary>
        public void Find()
        {
            copies.Clear(); shape = null; written = false; SkinnedMeshRenderer[] all = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (master == null) foreach (SkinnedMeshRenderer r in all) if (r.name == "SK_MG_Face_LOD0") master = r;
            if (master == null) { Debug.LogWarning("MagicalGirlFace: SK_MG_Face_LOD0 not found.", this); return; }
            shape = new int[weight.Length]; for (int i = 0; i < shape.Length; i++) shape[i] = master.sharedMesh.GetBlendShapeIndex(i < set.Length ? FaceMix.Sliders[i] : FaceMix.Extra[i - set.Length]);
            foreach (SkinnedMeshRenderer r in all)
            {
                if (r == master || !r.name.StartsWith("SK_MG_Face_LOD") || r.sharedMesh == null) continue;
                Copy c = new Copy(); c.mesh = r; c.from = new int[r.sharedMesh.blendShapeCount];
                for (int i = 0; i < c.from.Length; i++) c.from[i] = master.sharedMesh.GetBlendShapeIndex(r.sharedMesh.GetBlendShapeName(i));
                copies.Add(c);
            }
        }

        /// <summary>Sets one expression, 0..1. It stays until it is set again. Returns false when there is none of that name.</summary>
        public bool Set(string expression, float value)
        {
            int i = System.Array.IndexOf(FaceMix.Sliders, expression); if (i < 0) return false;
            set[i] = Mathf.Clamp01(value); return shape != null && shape[i] >= 0;
        }

        /// <summary>Takes back everything that was set here.</summary>
        public void Clear() { for (int i = 0; i < set.Length; i++) set[i] = 0f; }
    }
}
