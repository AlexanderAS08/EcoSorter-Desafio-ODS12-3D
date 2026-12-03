using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace EcoSorter3D
{
    /// <summary>
    /// Evita los materiales morados (shader incompatible). Al iniciar revisa qué render pipeline
    /// está usando el proyecto (URP o integrado) y cambia el shader de los materiales que no le correspondan,
    /// copiando su color, textura, brillo y emisión.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class PipelineMaterialFixer : MonoBehaviour
    {
        private const string UrpLit = "Universal Render Pipeline/Lit";
        private const string BuiltInLit = "Standard";

        private void Awake()
        {
            FixScene(SceneManager.GetActiveScene());
        }

        /// <summary>Revisa todos los renderers de la escena (sin FindObjectsOfType).</summary>
        public static void FixScene(Scene scene)
        {
            FixScene(scene, IsUrpActive());
        }

        /// <summary>¿Está activo URP? Revisa los ajustes gráficos y los de calidad.</summary>
        public static bool IsUrpActive()
        {
            return GraphicsSettings.currentRenderPipeline != null || GraphicsSettings.defaultRenderPipeline != null || QualitySettings.renderPipeline != null;
        }

        public static void FixScene(Scene scene, bool urp)
        {
            Shader target = Shader.Find(urp ? UrpLit : BuiltInLit);
            if (target == null) return;
            foreach (GameObject rootObject in scene.GetRootGameObjects())
            {
                foreach (Renderer r in rootObject.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (Material m in r.sharedMaterials) FixMaterial(m, target, urp);
                }
            }
        }

        public static void FixMaterial(Material m, Shader target, bool urp)
        {
            if (m == null || m.shader == null || m.shader == target) return;
            string name = m.shader.name;
            bool wrong = urp ? (name == BuiltInLit || name == "Hidden/InternalErrorShader") : name.StartsWith("Universal Render Pipeline/Lit");
            if (!wrong) return;

            // Guarda los valores antes de cambiar de shader.
            Color color = ReadColor(m, "_BaseColor", "_Color", Color.white);
            Texture tex = ReadTexture(m, "_BaseMap", "_MainTex");
            Vector2 scale = ReadScale(m, "_BaseMap", "_MainTex");
            float metallic = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : 0f;
            float smooth = m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness") : (m.HasProperty("_Glossiness") ? m.GetFloat("_Glossiness") : 0.3f);
            bool emissive = m.IsKeywordEnabled("_EMISSION");
            Color emission = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;

            m.shader = target;
            foreach (string p in new[] { "_BaseColor", "_Color" }) if (m.HasProperty(p)) m.SetColor(p, color);
            foreach (string p in new[] { "_BaseMap", "_MainTex" })
            {
                if (!m.HasProperty(p)) continue;
                m.SetTexture(p, tex);
                m.SetTextureScale(p, scale);
            }
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (emissive)
            {
                m.EnableKeyword("_EMISSION");
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", emission);
            }
        }

        private static Color ReadColor(Material m, string a, string b, Color fallback)
        {
            if (m.HasProperty(a)) return m.GetColor(a);
            if (m.HasProperty(b)) return m.GetColor(b);
            return fallback;
        }

        private static Texture ReadTexture(Material m, string a, string b)
        {
            if (m.HasProperty(a) && m.GetTexture(a) != null) return m.GetTexture(a);
            if (m.HasProperty(b)) return m.GetTexture(b);
            return null;
        }

        private static Vector2 ReadScale(Material m, string a, string b)
        {
            if (m.HasProperty(a)) return m.GetTextureScale(a);
            if (m.HasProperty(b)) return m.GetTextureScale(b);
            return Vector2.one;
        }
    }
}
