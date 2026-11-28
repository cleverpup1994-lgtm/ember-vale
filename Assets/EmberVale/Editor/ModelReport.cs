using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>Measures imported models (bounds, renderers, materials, clips) so scenes can be laid out precisely.</summary>
public static class ModelReport
{
    [MenuItem("EmberVale/Report Models")]
    public static void Run()
    {
        var sb = new StringBuilder();
        string[] folders = { "Assets/EmberVale/Art/Characters", "Assets/EmberVale/Art/Monsters", "Assets/EmberVale/Art/Town", "Assets/EmberVale/Art/Nature" };
        foreach (var guid in AssetDatabase.FindAssets("t:Model", folders))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab) continue;
            var go = Object.Instantiate(prefab);
            go.transform.position = Vector3.zero;
            var rends = go.GetComponentsInChildren<Renderer>();
            Bounds b = new Bounds(Vector3.zero, Vector3.zero);
            bool init = false;
            foreach (var r in rends) { if (!init) { b = r.bounds; init = true; } else b.Encapsulate(r.bounds); }
            sb.AppendLine("MODEL " + path);
            sb.AppendLine("  bounds center=" + b.center.ToString("F2") + " size=" + b.size.ToString("F2"));
            bool detail = path.Contains("/Characters/") || path.Contains("/Monsters/") || path.Contains("wall-wood") || path.Contains("roof-gable") || path.EndsWith("/wall.fbx");
            if (detail)
            {
                foreach (var r in rends)
                {
                    var mats = string.Join(",", r.sharedMaterials.Select(m => m == null ? "null" : m.name + "(" + m.shader.name + " tex=" + (m.mainTexture ? m.mainTexture.name : "none") + ")"));
                    sb.AppendLine("  renderer " + r.name + " [" + r.GetType().Name + "] mats=" + mats);
                }
                var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")).Select(c => c.name + "(" + c.length.ToString("F2") + "s)");
                sb.AppendLine("  clips: " + string.Join(", ", clips));
                var anim = go.GetComponentInChildren<Animator>();
                sb.AppendLine("  animator: " + (anim ? anim.name : "none"));
            }
            Object.DestroyImmediate(go);
        }
        File.WriteAllText("Assets/EmberVale/model_report.txt", sb.ToString());
        Debug.Log("EmberVale: model report written.");
    }
}
