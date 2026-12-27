// MagicalGirl: import settings for the files of this folder, and one menu entry that turns them into a finished prefab.
//   Tools > Magical Girl > Build prefab
// Safe to run again: materials that already exist keep their settings, the prefab is written anew.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace MagicalGirl.EditorTools
{
    /// <summary>Import settings. They only touch files below a folder named "MagicalGirl", and only when a file comes in for the first time: changes made later in the inspector stay.</summary>
    public sealed class MagicalGirlImport : AssetPostprocessor
    {
        bool Mine { get { return assetPath.Replace('\\', '/').Contains("/MagicalGirl/") && assetImporter.importSettingsMissing; } }

        void OnPreprocessTexture() { if (Mine && assetPath.Contains("/Textures/")) Texture((TextureImporter)assetImporter); }
        void OnPreprocessModel() { if (Mine) Model((ModelImporter)assetImporter); }
        void OnPreprocessAnimation() { if (Mine && assetPath.Contains("@")) Clip((ModelImporter)assetImporter); }

        public static void Texture(TextureImporter t)
        {
            string n = Path.GetFileNameWithoutExtension(t.assetPath);
            if (n.EndsWith("_N")) t.textureType = TextureImporterType.NormalMap;          // OpenGL, green up: what Unity expects
            else { t.textureType = TextureImporterType.Default; t.sRGBTexture = !(n.EndsWith("_P") || n.EndsWith("_CT") || n.EndsWith("_SH")); }
            t.alphaSource = TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = false; t.mipmapEnabled = true; t.anisoLevel = 4; t.maxTextureSize = 4096;
            t.textureCompression = TextureImporterCompression.CompressedHQ; t.wrapMode = TextureWrapMode.Clamp;
        }

        public static void Model(ModelImporter m)
        {
            string file = Path.GetFileName(m.assetPath); bool clip = file.Contains("@"), prop = !file.StartsWith("MagicalGirl");
            m.importCameras = false; m.importLights = false; m.isReadable = false; m.meshCompression = ModelImporterMeshCompression.Off;
            m.importNormals = ModelImporterNormals.Import;                                  // the face carries hand-smoothed normals
            m.importTangents = ModelImporterTangents.CalculateMikk; m.importBlendShapes = true;
            m.importBlendShapeNormals = ModelImporterNormals.Calculate; m.normalSmoothingAngle = 180f;
            m.animationType = prop ? ModelImporterAnimationType.None : ModelImporterAnimationType.Generic; m.optimizeGameObjects = false; m.importAnimation = clip;
            m.materialImportMode = clip ? ModelImporterMaterialImportMode.None : ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            if (clip) { m.animationCompression = ModelImporterAnimationCompression.Optimal; m.animationRotationError = .1f; m.animationPositionError = .1f; m.animationScaleError = .1f; }
        }

        public static void Clip(ModelImporter m)
        {
            ModelImporterClipAnimation[] c = m.defaultClipAnimations; if (c.Length == 0) return;
            string n = Path.GetFileNameWithoutExtension(m.assetPath); n = n.Substring(n.IndexOf('@') + 1);
            c[0].name = n; c[0].loopTime = n != "Hero"; m.clipAnimations = new ModelImporterClipAnimation[] { c[0] };
        }

        /// <summary>For the case that the files came in before this script was compiled: sets everything the script would have set.</summary>
        public static void CatchUp(string root)
        {
            TextureImporter probe = AssetImporter.GetAtPath(root + "/Textures/T_Body_N.png") as TextureImporter; if (probe == null || probe.textureType == TextureImporterType.NormalMap) return;
            foreach (string p in Directory.GetFiles(root + "/Textures", "*.png")) { TextureImporter t = AssetImporter.GetAtPath(p.Replace('\\', '/')) as TextureImporter; if (t != null) { Texture(t); t.SaveAndReimport(); } }
            foreach (string folder in new string[] { "/Models", "/Animations" })
                foreach (string p in Directory.GetFiles(root + folder, "*.fbx"))
                {
                    ModelImporter m = AssetImporter.GetAtPath(p.Replace('\\', '/')) as ModelImporter; if (m == null) continue;
                    Model(m); m.SaveAndReimport(); if (p.Contains("@")) { Clip(m); m.SaveAndReimport(); }
                }
        }
    }

    public static class MagicalGirlSetup
    {
        const string Title = "Magical Girl";

        [MenuItem("Tools/Magical Girl/Build prefab")]
        public static void Build()
        {
            string root = Folder(); if (root == null) { EditorUtility.DisplayDialog(Title, "MagicalGirl.fbx was not found. Copy the whole MagicalGirl folder into Assets.", "OK"); return; }
            Shader toon = Shader.Find("Magical Girl/Toon"), shadow = Shader.Find("Magical Girl/Hair Shadow"), brow = Shader.Find("Magical Girl/Brow Over Hair");
            if (toon == null || shadow == null || brow == null || GraphicsSettings.currentRenderPipeline == null)
            {
                EditorUtility.DisplayDialog(Title, "The shaders need the Universal Render Pipeline. Install the package 'Universal RP' and set a URP asset under Project Settings > Graphics, then run this again.", "OK"); return;
            }
            MagicalGirlImport.CatchUp(root);
            Directory.CreateDirectory(root + "/Materials"); AssetDatabase.Refresh();
            Dictionary<string, Material> mats = new Dictionary<string, Material>();
            foreach (string n in new string[] { "Body", "Face", "Wand", "Tiara" }) mats["M_MG_" + n] = Toon(root, n, toon);
            mats["MG_HairShadow"] = Plain(root, "MG_HairShadow", shadow, "T_HairShadow_BC"); mats["MG_BrowOver"] = Plain(root, "MG_BrowOver", brow, "T_Face_BC");
            foreach (string f in new string[] { "MagicalGirl", "Wand", "Tiara" }) Remap(root + "/Models/" + f + ".fbx", mats);
            AssetDatabase.SaveAssets();

            // The model sits inside an empty object: scripts can move the outer one, the clips own the inner one.
            GameObject outer = new GameObject("MagicalGirl"), model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(root + "/Models/MagicalGirl.fbx"));
            model.name = "Model"; model.transform.SetParent(outer.transform, false);
            string warn = Props(root, model);
            Levels(model, .30f, .10f, .015f);
            foreach (SkinnedMeshRenderer r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { Bounds b = r.localBounds; b.Expand(.8f * Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)) * .5f); r.localBounds = b; }      // hair and skirt swing out of the rest box
            Animator a = model.GetComponent<Animator>(); if (a == null) a = model.AddComponent<Animator>(); a.runtimeAnimatorController = Controller(root); a.applyRootMotion = false;
            MagicalGirlRig rig = Component<MagicalGirlRig>(model); Component<MagicalGirlFace>(model); Component<MagicalGirlSpring>(model);
            bool ok = rig.Bind();
            PrefabUtility.SaveAsPrefabAsset(outer, root + "/MagicalGirl.prefab"); Object.DestroyImmediate(outer);
            Object saved = AssetDatabase.LoadAssetAtPath<GameObject>(root + "/MagicalGirl.prefab"); Selection.activeObject = saved; EditorGUIUtility.PingObject(saved);
            EditorUtility.DisplayDialog(Title, (ok ? "MagicalGirl.prefab is ready. Drag it into a scene and press Play." : "The prefab was written, but the helper bones could not be bound. See the console.") + warn, "OK");
        }

        /// <summary>The folder that holds Models, Textures and so on, wherever it was copied to.</summary>
        static string Folder()
        {
            foreach (string id in AssetDatabase.FindAssets("MagicalGirl t:Model"))
            {
                string p = AssetDatabase.GUIDToAssetPath(id); if (p.EndsWith("/Models/MagicalGirl.fbx")) return p.Substring(0, p.Length - "/Models/MagicalGirl.fbx".Length);
            }
            return null;
        }

        static Texture2D Picture(string root, string name)
        {
            Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>(root + "/Textures/" + name + ".png"); if (t == null) Debug.LogWarning("Magical Girl: texture " + name + " is missing."); return t;
        }

        static Material Plain(string root, string name, Shader shader, string picture)
        {
            string p = root + "/Materials/" + name + ".mat"; Material m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, p); }
            m.SetTexture("_BaseMap", Picture(root, picture)); EditorUtility.SetDirty(m); return m;
        }

        static Material Toon(string root, string part, Shader shader)
        {
            string p = root + "/Materials/M_MG_" + part + ".mat"; bool fresh = AssetDatabase.LoadAssetAtPath<Material>(p) == null;
            Material m = Plain(root, "M_MG_" + part, shader, "T_" + part + "_BC");
            m.SetTexture("_ShadeMap", Picture(root, "T_" + part + "_SC")); m.SetTexture("_ControlMap", Picture(root, "T_" + part + "_CT")); m.SetTexture("_PackMap", Picture(root, "T_" + part + "_P")); m.SetTexture("_PaintMap", Picture(root, "T_" + part + "_SH")); m.SetTexture("_BumpMap", Picture(root, "T_" + part + "_N"));
            if (fresh && part == "Face") m.SetFloat("_FoldShade", .35f);
            EditorUtility.SetDirty(m); return m;
        }

        /// <summary>Hands our materials to the slots of the FBX, for every place where the model is used.</summary>
        static void Remap(string path, Dictionary<string, Material> mats)
        {
            ModelImporter m = AssetImporter.GetAtPath(path) as ModelImporter; if (m == null) return;
            string file = Path.GetFileNameWithoutExtension(path); bool body = file == "MagicalGirl";
            foreach (KeyValuePair<string, Material> q in mats) if (body != (q.Key == "M_MG_Wand" || q.Key == "M_MG_Tiara") && (body || q.Key == "M_MG_" + file)) m.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), q.Key), q.Value);
            m.SaveAndReimport();
        }

        static void Levels(GameObject model, params float[] heights)
        {
            List<LOD> levels = new List<LOD>();
            for (int i = 0; i < heights.Length; i++)
            {
                List<Renderer> r = new List<Renderer>(); foreach (Renderer q in model.GetComponentsInChildren<Renderer>(true)) if (q.name.EndsWith("_LOD" + i) && q is SkinnedMeshRenderer) r.Add(q);
                if (r.Count > 0) levels.Add(new LOD(heights[i], r.ToArray()));
            }
            LODGroup g = Component<LODGroup>(model); g.SetLODs(levels.ToArray()); g.RecalculateBounds();
        }

        /// <summary>Wand in the right hand and tiara on the head, switched off. Their places were measured in the .blend file.</summary>
        static string Props(string root, GameObject model)
        {
            string warn = "";
            for (int i = 0; i < RigData.PropBones.Length; i++)
            {
                GameObject file = AssetDatabase.LoadAssetAtPath<GameObject>(root + "/Models/" + RigData.PropNames[i] + ".fbx"); Transform bone = null;
                foreach (Transform t in model.GetComponentsInChildren<Transform>(true)) if (t.name == RigData.PropBones[i]) bone = t;
                if (file == null || bone == null) { warn += "\n" + RigData.PropNames[i] + " was left out."; continue; }
                GameObject o = (GameObject)PrefabUtility.InstantiatePrefab(file); o.name = RigData.PropNames[i]; int k = i * 7; float[] d = RigData.PropPlace;
                o.transform.rotation = model.transform.rotation * MagicalGirlRig.ToUnity(new Quaternion(d[k + 3], d[k + 4], d[k + 5], d[k + 6])) * o.transform.rotation;
                o.transform.position = model.transform.TransformPoint(MagicalGirlRig.ToUnity(new Vector3(d[k], d[k + 1], d[k + 2]))); o.transform.localScale *= RigData.PropScale[i]; o.transform.SetParent(bone, true); o.SetActive(false);
            }
            return warn;
        }

        static RuntimeAnimatorController Controller(string root)
        {
            string p = root + "/MagicalGirl.controller"; AnimatorController c = AssetDatabase.LoadAssetAtPath<AnimatorController>(p); if (c != null) return c;
            c = AnimatorController.CreateAnimatorControllerAtPath(p);
            foreach (string n in new string[] { "Idle", "Twirl", "Hero" })
                foreach (Object q in AssetDatabase.LoadAllAssetsAtPath(root + "/Animations/MagicalGirl@" + n + ".fbx"))
                {
                    AnimationClip clip = q as AnimationClip; if (clip != null && !clip.name.StartsWith("__preview__")) c.AddMotion(clip);
                }
            return c;
        }

        static T Component<T>(GameObject o) where T : Component { T c = o.GetComponent<T>(); return c != null ? c : o.AddComponent<T>(); }
    }
}
