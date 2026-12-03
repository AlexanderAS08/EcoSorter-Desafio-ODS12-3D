using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
using Object = UnityEngine.Object;
using Random = System.Random;

namespace EcoSorter3D.EditorTools
{
    /// <summary>
    /// Construye EcoSorter 3D con un clic: importa el arte y el audio, crea materiales, datos, prefabs
    /// y la escena Assets/EcoSorter3D/Scenes/Main3D.unity (parque 3D, luces, cinta, tachos, NPC, UI).
    /// Menú: EcoSorter 3D > Construir juego.
    /// </summary>
    public static class EcoSorterBuilder
    {
        // ------------------------------------------------------------------
        // Rutas
        // ------------------------------------------------------------------
        // La carpeta raíz se detecta sola: es la carpeta que contiene "Editor/EcoSorterBuilder.cs".
        // Así el juego funciona aunque muevas la carpeta EcoSorter3D a otro lugar dentro de Assets.
        private static string root;
        private static string Root { get { if (root == null) root = FindRoot(); return root; } }
        private static string SpritesRoot { get { return Root + "/Sprites"; } }
        private static string TexturesRoot { get { return Root + "/Textures"; } }
        private static string AudioRoot { get { return Root + "/Audio"; } }
        private static string FontsRoot { get { return Root + "/Fonts"; } }
        private static string ItemsDataDir { get { return Root + "/Data/Items"; } }
        private static string LevelsDataDir { get { return Root + "/Data/Levels"; } }
        private static string PrefabsDir { get { return Root + "/Prefabs"; } }
        private static string MaterialsDir { get { return Root + "/Materials"; } }
        private static string ScenesDir { get { return Root + "/Scenes"; } }
        private static string ScenePath { get { return Root + "/Scenes/Main3D.unity"; } }

        private static string FindRoot()
        {
            const string suffix = "/Editor/EcoSorterBuilder.cs";
            string fallback = "Assets/EcoSorter3D";
            foreach (string guid in AssetDatabase.FindAssets("EcoSorterBuilder"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid).Replace('\\', '/');
                if (!path.EndsWith(suffix)) continue;
                string candidate = path.Substring(0, path.Length - suffix.Length);
                // Elige la carpeta de la versión 3D (la que tiene Textures y el NPC).
                if (AssetDatabase.IsValidFolder(candidate + "/Textures") && AssetDatabase.IsValidFolder(candidate + "/Sprites")) return candidate;
            }
            return fallback;
        }

        // ------------------------------------------------------------------
        // Escala y distribución del mundo (metros)
        // ------------------------------------------------------------------
        private const int GamePixelsPerUnit = 32;   // un objeto de 32 px mide 1 m
        private const int UiPixelsPerUnit = 25;     // con el Canvas a 100 PPU, cada píxel de UI se ve 4x
        private const float ItemSpriteScale = 1.15f;
        private const float BeltZ = 1.6f;
        private const float BeltTopY = 1.0f;
        private const float ItemY = 1.55f;
        private const float BeltLength = 19f;
        private const int SlatCount = 38;
        private const float SlatSpacing = 0.5f;
        private const float BinZ = -1.2f;
        private static readonly float[] BinX = { -3.3f, -1.1f, 1.1f, 3.3f };
        private const float NpcZ = 3.8f;
        private const int IgnoreRaycastLayer = 2;
        private const int UiLayer = 5;

        // ------------------------------------------------------------------
        // Colores de la interfaz
        // ------------------------------------------------------------------
        private static readonly Color DarkText = new Color32(78, 52, 38, 255);
        private static readonly Color TitleGreen = new Color32(52, 110, 60, 255);
        private static readonly Color TitleRed = new Color32(176, 52, 52, 255);
        private static readonly Color Gold = new Color32(250, 230, 140, 255);
        private static readonly Color Orange = new Color32(244, 162, 74, 255);
        private static readonly Color DimColor = new Color(0.08f, 0.06f, 0.1f, 1f);

        // ------------------------------------------------------------------
        // Catálogo de residuos
        // ------------------------------------------------------------------
        private struct ItemDef
        {
            public string file;
            public string displayName;
            public TrashType type;
            public bool inLevel1;
            public bool canBeFast;

            public ItemDef(string file, string displayName, TrashType type, bool inLevel1, bool canBeFast)
            {
                this.file = file;
                this.displayName = displayName;
                this.type = type;
                this.inLevel1 = inLevel1;
                this.canBeFast = canBeFast;
            }
        }

        private static readonly ItemDef[] Catalog =
        {
            new ItemDef("item_plastico_botella_pet", "Botella PET", TrashType.Plastico, true, true),
            new ItemDef("item_plastico_vaso", "Vaso de plástico", TrashType.Plastico, true, false),
            new ItemDef("item_plastico_bolsa", "Bolsa plástica", TrashType.Plastico, false, true),
            new ItemDef("item_plastico_tapa", "Tapa plástica", TrashType.Plastico, false, false),
            new ItemDef("item_organico_cascara_platano", "Cáscara de plátano", TrashType.Organico, true, true),
            new ItemDef("item_organico_manzana", "Resto de manzana", TrashType.Organico, true, false),
            new ItemDef("item_organico_hueso_pollo", "Hueso de pollo", TrashType.Organico, false, true),
            new ItemDef("item_organico_hojas", "Hojas secas", TrashType.Organico, false, false),
            new ItemDef("item_metal_lata_atun", "Lata de atún", TrashType.Metales, true, true),
            new ItemDef("item_metal_lata_gaseosa", "Lata de gaseosa", TrashType.Metales, true, false),
            new ItemDef("item_metal_tornillo", "Tornillo", TrashType.Metales, false, true),
            new ItemDef("item_metal_tapa_metalica", "Tapa metálica", TrashType.Metales, false, false),
            new ItemDef("item_noaprov_panal", "Pañal usado", TrashType.NoAprovechable, true, true),
            new ItemDef("item_noaprov_colilla", "Colilla", TrashType.NoAprovechable, true, false),
            new ItemDef("item_noaprov_envoltorio_sucio", "Envoltorio sucio", TrashType.NoAprovechable, false, true),
            new ItemDef("item_noaprov_espejo_roto", "Espejo roto", TrashType.NoAprovechable, false, false),
        };

        private static readonly Dictionary<string, Vector4> SpriteBorders = new Dictionary<string, Vector4>
        {
            { "ui_panel", new Vector4(8, 8, 8, 8) },
            { "ui_button_green", new Vector4(5, 5, 5, 5) },
            { "ui_button_orange", new Vector4(5, 5, 5, 5) },
            { "ui_button_blue", new Vector4(5, 5, 5, 5) },
            { "ui_button_red", new Vector4(5, 5, 5, 5) },
            { "ui_button_square", new Vector4(5, 5, 5, 5) },
            { "ui_bar_bg", new Vector4(3, 3, 3, 3) },
            { "ui_bar_fill", new Vector4(3, 3, 3, 3) },
            { "ui_hud_bar", new Vector4(2, 3, 2, 2) },
        };

        // Estado temporal durante la construcción
        private static Shader litShader;
        private static Material spriteMaterial;
        private static TMP_FontAsset regularFont;
        private static TMP_FontAsset boldFont;
        private static Material boldOutlineMaterial;
        private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

        // ==================================================================
        // MENÚ
        // ==================================================================

        [MenuItem("EcoSorter 3D/Construir juego", false, 0)]
        public static void BuildGame()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("EcoSorter 3D", "Primero detén el juego (botón Play) y luego vuelve a usar Construir juego.", "Entendido");
                return;
            }
            if (!EnsureTmpEssentials()) return;
            root = null; // vuelve a detectar la carpeta raíz
            if (!AssetDatabase.IsValidFolder(SpritesRoot) || !AssetDatabase.IsValidFolder(TexturesRoot) || !AssetDatabase.IsValidFolder(AudioRoot))
            {
                string msg = "No encuentro las carpetas Sprites, Textures y Audio junto a la carpeta Editor.\n\n" +
                             "Deben estar todas dentro de una misma carpeta, por ejemplo:\nAssets/EcoSorter3D/Audio, Editor, Fonts, Scripts, Sprites, Textures";
                Debug.LogError("[EcoSorter3D] " + msg);
                EditorUtility.DisplayDialog("EcoSorter 3D: faltan carpetas", msg, "Entendido");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            try
            {
                Progress("Configurando sprites, texturas y audio...", 0.05f);
                ConfigureSpriteImporters();
                ConfigureTextureImporters();
                ConfigureAudioImporters();

                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                int missingSprites = CountMissingSprites();
                if (missingSprites > 0)
                {
                    string msg = missingSprites + " imágenes no se pudieron cargar desde " + SpritesRoot + ".\n\nRevisa que la carpeta Sprites esté completa (Items, UI, FX, Icons, Bins) y vuelve a intentarlo.";
                    Debug.LogError("[EcoSorter3D] " + msg);
                    EditorUtility.DisplayDialog("EcoSorter 3D: faltan imágenes", msg, "Entendido");
                    return;
                }
                Debug.Log("[EcoSorter3D] Carpeta del juego: " + Root);

                Progress("Creando materiales y fuentes...", 0.2f);
                EnsureFolder(MaterialsDir);
                materials.Clear();
                CreateBaseMaterials();
                CreateFonts();

                Progress("Creando datos de residuos y niveles...", 0.35f);
                Dictionary<string, TrashData> items = CreateTrashData();
                TrashData bomb = CreateBombData();
                LevelConfig[] levels = CreateLevels(items, bomb);
                AssetDatabase.SaveAssets();

                Progress("Creando escena...", 0.45f);
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                Progress("Creando prefabs...", 0.5f);
                EnsureFolder(PrefabsDir);
                TrashItem itemPrefab = CreateItemPrefab(items.Values.First().sprite);
                PooledParticle confettiPrefab = CreateConfettiPrefab();
                PooledParticle explosionPrefab = CreateExplosionPrefab();
                FloatingText floatingPrefab = CreateFloatingTextPrefab();

                Progress("Armando el parque 3D...", 0.65f);
                BuildWorld(levels, itemPrefab, confettiPrefab, explosionPrefab, floatingPrefab);

                // Verificación final: todos los materiales con el shader del pipeline del proyecto.
                PipelineMaterialFixer.FixScene(scene, UsesUrp());
                foreach (Material mat in materials.Values) EditorUtility.SetDirty(mat);

                Progress("Guardando...", 0.95f);
                EnsureFolder(ScenesDir);
                EditorSceneManager.SaveScene(scene, ScenePath);
                AddSceneToBuildSettings();
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                Debug.Log("[EcoSorter3D] ¡Listo! Escena creada en " + ScenePath + ". Presiona Play para jugar.");
                EditorUtility.DisplayDialog("EcoSorter 3D", "¡Juego construido!\n\nLa escena " + ScenePath + " ya está abierta y es la primera en Build Settings.\nPresiona Play para jugar.", "¡Vamos!");
            }
            catch (Exception e)
            {
                Debug.LogError("[EcoSorter3D] Error al construir el juego: " + e);
                EditorUtility.DisplayDialog("EcoSorter 3D", "Ocurrió un error al construir el juego. Revisa la consola.", "OK");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        [MenuItem("EcoSorter 3D/Borrar récord y preferencias", false, 20)]
        public static void ClearPrefs()
        {
            PlayerPrefs.DeleteKey("EcoSorter3D_Record");
            PlayerPrefs.DeleteKey("EcoSorter_Mute");
            PlayerPrefs.Save();
            Debug.Log("[EcoSorter3D] Récord y preferencia de sonido borrados.");
        }

        private static int CountMissingSprites()
        {
            int missing = 0;
            foreach (ItemDef def in Catalog)
                if (AssetDatabase.LoadAssetAtPath<Sprite>(SpritesRoot + "/Items/" + def.file + ".png") == null) missing++;
            foreach (string ui in new[] { "UI/ui_panel", "UI/heart_full", "UI/ui_button_green" })
                if (AssetDatabase.LoadAssetAtPath<Sprite>(SpritesRoot + "/" + ui + ".png") == null) missing++;
            return missing;
        }

        private static void Progress(string msg, float p)
        {
            EditorUtility.DisplayProgressBar("EcoSorter 3D: Desafío ODS 12", msg, p);
        }

        // ==================================================================
        // 0. TextMeshPro Essentials
        // ==================================================================

        private static bool EnsureTmpEssentials()
        {
            if (Resources.Load<TMP_Settings>("TMP Settings") != null && Shader.Find("TextMeshPro/Distance Field") != null) return true;
            bool started = false;
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t = asm.GetType("TMPro.TMP_PackageResourceImporter");
                if (t == null) continue;
                MethodInfo m = t.GetMethod("ImportResources", BindingFlags.Public | BindingFlags.Static);
                if (m != null && m.GetParameters().Length == 3)
                {
                    m.Invoke(null, new object[] { true, false, false });
                    started = true;
                }
                break;
            }
            if (!started) started = EditorApplication.ExecuteMenuItem("Window/TextMeshPro/Import TMP Essential Resources");
            string msg = started
                ? "Se están importando los 'TMP Essential Resources'.\n\nCuando termine, vuelve a usar el menú EcoSorter 3D > Construir juego."
                : "Falta importar TextMeshPro Essentials.\n\nVe a Window > TextMeshPro > Import TMP Essential Resources y luego vuelve a usar EcoSorter 3D > Construir juego.";
            Debug.LogWarning("[EcoSorter3D] " + msg);
            EditorUtility.DisplayDialog("EcoSorter 3D: falta TextMeshPro", msg, "Entendido");
            return false;
        }

        // ==================================================================
        // 1. Importación
        // ==================================================================

        private static void ConfigureSpriteImporters()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { SpritesRoot });
            {
                foreach (string guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (ti == null) continue;
                    string p = path.Replace('\\', '/');
                    bool isUi = p.Contains("/UI/") || p.Contains("/Bins/");
                    string fileName = Path.GetFileNameWithoutExtension(path);

                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.spritePixelsPerUnit = isUi ? UiPixelsPerUnit : GamePixelsPerUnit;
                    ti.filterMode = fileName.StartsWith("particle_soft") ? FilterMode.Bilinear : FilterMode.Point;
                    ti.mipmapEnabled = false;
                    ti.alphaIsTransparency = true;
                    ti.wrapMode = TextureWrapMode.Clamp;
                    ti.npotScale = TextureImporterNPOTScale.None;
                    ti.textureCompression = TextureImporterCompression.Uncompressed;

                    TextureImporterSettings settings = new TextureImporterSettings();
                    ti.ReadTextureSettings(settings);
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    settings.spriteAlignment = (int)SpriteAlignment.Center;
                    ti.SetTextureSettings(settings);

                    Vector4 border;
                    ti.spriteBorder = SpriteBorders.TryGetValue(fileName, out border) ? border : Vector4.zero;
                    ti.SaveAndReimport();
                }
            }
        }

        private static void ConfigureTextureImporters()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { TexturesRoot });
            {
                foreach (string guid in guids)
                {
                    TextureImporter ti = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as TextureImporter;
                    if (ti == null) continue;
                    ti.textureType = TextureImporterType.Default;
                    ti.filterMode = FilterMode.Point;
                    ti.wrapMode = TextureWrapMode.Repeat;
                    ti.mipmapEnabled = true;
                    ti.textureCompression = TextureImporterCompression.Uncompressed;
                    ti.SaveAndReimport();
                }
            }
        }

        private static void ConfigureAudioImporters()
        {
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { AudioRoot });
            {
                foreach (string guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    AudioImporter ai = AssetImporter.GetAtPath(path) as AudioImporter;
                    if (ai == null) continue;
                    bool isMusic = path.Replace('\\', '/').Contains("/Music/");
                    AudioImporterSampleSettings s = ai.defaultSampleSettings;
                    s.loadType = isMusic ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                    s.compressionFormat = AudioCompressionFormat.Vorbis;
                    s.quality = isMusic ? 0.6f : 0.8f;
                    ai.defaultSampleSettings = s;
                    ai.forceToMono = true;
                    ai.SaveAndReimport();
                }
            }
        }

        // ==================================================================
        // 2. Materiales (funcionan con el pipeline integrado o con URP)
        // ==================================================================

        private static void CreateBaseMaterials()
        {
            bool urp = UsesUrp();
            litShader = urp ? Shader.Find("Universal Render Pipeline/Lit") : null;
            if (litShader == null) litShader = Shader.Find("Standard");
            Debug.Log("[EcoSorter3D] Render pipeline: " + (urp ? "URP" : "Built-in") + " · shader de materiales: " + (litShader != null ? litShader.name : "ninguno"));

            // Sprites y partículas: shader transparente sin luz que funciona en ambos pipelines.
            Shader spriteShader = Shader.Find("Sprites/Default");
            spriteMaterial = GetOrCreateMaterial("M_Sprite", spriteShader);

            Texture2D grass = LoadTexture("tex_grass");
            Texture2D dirt = LoadTexture("tex_dirt");
            Texture2D wood = LoadTexture("tex_wood");
            Lit("M_Cesped", new Color(0.36f, 0.6f, 0.28f), 0f, 0.1f, grass, new Vector2(50f, 40f));
            Lit("M_Camino", new Color(0.7f, 0.56f, 0.4f), 0f, 0.1f, dirt, new Vector2(22f, 5f));
            Lit("M_CaminoAtras", new Color(0.7f, 0.56f, 0.4f), 0f, 0.1f, dirt, new Vector2(22f, 2.5f));
            Lit("M_Madera", new Color(0.55f, 0.36f, 0.22f), 0f, 0.25f, wood, new Vector2(2f, 1f));
            Lit("M_Metal", new Color(0.55f, 0.58f, 0.62f), 0.7f, 0.55f);
            Lit("M_MetalOscuro", new Color(0.22f, 0.23f, 0.26f), 0.5f, 0.4f);
            Lit("M_Caucho", new Color(0.16f, 0.16f, 0.18f), 0f, 0.3f);
            Lit("M_Caucho2", new Color(0.24f, 0.24f, 0.27f), 0f, 0.3f);
            Lit("M_Baranda", new Color(0.98f, 0.78f, 0.18f), 0.2f, 0.5f);
            Lit("M_Tronco", new Color(0.45f, 0.3f, 0.2f), 0f, 0.15f);
            Lit("M_Hojas1", new Color(0.27f, 0.55f, 0.27f), 0f, 0.15f);
            Lit("M_Hojas2", new Color(0.38f, 0.66f, 0.3f), 0f, 0.15f);
            Lit("M_Hojas3", new Color(0.2f, 0.42f, 0.25f), 0f, 0.15f);
            Lit("M_Colinas", new Color(0.45f, 0.62f, 0.45f), 0f, 0.05f);
            Lit("M_Edificio1", new Color(0.62f, 0.66f, 0.74f), 0f, 0.3f);
            Lit("M_Edificio2", new Color(0.72f, 0.64f, 0.6f), 0f, 0.3f);
            Lit("M_Edificio3", new Color(0.5f, 0.55f, 0.64f), 0f, 0.3f);
            Lit("M_FocoApagado", new Color(0.85f, 0.85f, 0.8f), 0f, 0.6f);
            Lit("M_FocoEncendido", new Color(1f, 0.9f, 0.6f), 0f, 0.6f, null, null, new Color(2.2f, 1.7f, 0.9f));
            Lit("M_Camisa", new Color(0.25f, 0.5f, 0.85f), 0f, 0.2f);
            Lit("M_Pantalon", new Color(0.22f, 0.22f, 0.3f), 0f, 0.2f);
            Lit("M_Piel", new Color(0.85f, 0.64f, 0.48f), 0f, 0.3f);
            Lit("M_Gorra", new Color(0.85f, 0.25f, 0.22f), 0f, 0.3f);
            Lit("M_Ojos", new Color(0.08f, 0.08f, 0.1f), 0f, 0.8f);
            Lit("M_TachoBlanco", new Color(0.82f, 0.84f, 0.84f), 0f, 0.45f);
            Lit("M_TachoMarron", new Color(0.55f, 0.35f, 0.21f), 0f, 0.35f);
            Lit("M_TachoAmarillo", new Color(0.98f, 0.79f, 0.18f), 0f, 0.45f);
            Lit("M_TachoNegro", new Color(0.17f, 0.17f, 0.2f), 0f, 0.45f);
            Lit("M_Basura1", new Color(0.95f, 0.95f, 0.95f), 0f, 0.5f);
            Lit("M_Basura2", new Color(0.86f, 0.3f, 0.27f), 0.3f, 0.5f);
            Lit("M_Basura3", new Color(0.4f, 0.62f, 0.85f), 0f, 0.6f);
            Lit("M_Basura4", new Color(0.95f, 0.78f, 0.3f), 0f, 0.4f);
            Lit("M_Basura5", new Color(0.55f, 0.4f, 0.28f), 0f, 0.2f);

            Material sky = GetOrCreateMaterial("M_Cielo", Shader.Find("Skybox/Procedural"));
            SetIfHas(sky, "_SunSize", 0.05f);
            SetIfHas(sky, "_AtmosphereThickness", 0.85f);
            SetIfHas(sky, "_Exposure", 1.0f);
            if (sky.HasProperty("_SkyTint")) sky.SetColor("_SkyTint", new Color(0.45f, 0.6f, 0.8f));
            if (sky.HasProperty("_GroundColor")) sky.SetColor("_GroundColor", new Color(0.4f, 0.45f, 0.38f));
        }

        /// <summary>¿El proyecto usa URP? Revisa los ajustes gráficos y de calidad, y si existe el shader de URP.</summary>
        private static bool UsesUrp()
        {
            if (PipelineMaterialFixer.IsUrpActive()) return true;
            // Último recurso: si el paquete URP está instalado, el proyecto casi siempre lo usa.
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            return urpLit != null && urpLit.isSupported;
        }

        private static Material Lit(string name, Color color, float metallic, float smoothness,
                                    Texture2D texture = null, Vector2? tiling = null, Color? emission = null)
        {
            Material m = GetOrCreateMaterial(name, litShader);
            if (texture != null) color = new Color(0.85f, 0.85f, 0.85f); // con textura: tinte neutro (el color lo da la textura)
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            SetIfHas(m, "_Metallic", metallic);
            SetIfHas(m, "_Glossiness", smoothness);
            SetIfHas(m, "_Smoothness", smoothness);
            if (texture != null)
            {
                Vector2 t = tiling.HasValue ? tiling.Value : Vector2.one;
                foreach (string prop in new[] { "_BaseMap", "_MainTex" })
                {
                    if (!m.HasProperty(prop)) continue;
                    m.SetTexture(prop, texture);
                    m.SetTextureScale(prop, t);
                }
            }
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(m);
            materials[name] = m;
            return m;
        }

        private static Material GetOrCreateMaterial(string name, Shader shader)
        {
            if (shader == null) shader = Shader.Find("Sprites/Default"); // respaldo si el shader no existe en este pipeline
            string path = MaterialsDir + "/" + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            else if (shader != null)
            {
                m.shader = shader;
            }
            materials[name] = m;
            return m;
        }

        private static Material Mat(string name)
        {
            Material m;
            return materials.TryGetValue(name, out m) ? m : spriteMaterial;
        }

        private static void SetIfHas(Material m, string prop, float value)
        {
            if (m != null && m.HasProperty(prop)) m.SetFloat(prop, value);
        }

        private static Material ParticleMaterial(string name, string spriteFile)
        {
            Material m = GetOrCreateMaterial(name, Shader.Find("Sprites/Default"));
            Sprite s = LoadSprite("FX/" + spriteFile);
            if (s != null && m.HasProperty("_MainTex")) m.SetTexture("_MainTex", s.texture);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ==================================================================
        // 3. Fuentes
        // ==================================================================

        private static void CreateFonts()
        {
            regularFont = GetOrCreateFontAsset(FontsRoot + "/PixelifySans-Regular.ttf", FontsRoot + "/PixelifySans-Regular SDF.asset");
            boldFont = GetOrCreateFontAsset(FontsRoot + "/PixelifySans-Bold.ttf", FontsRoot + "/PixelifySans-Bold SDF.asset");
            if (regularFont == null) regularFont = TMP_Settings.defaultFontAsset;
            if (boldFont == null) boldFont = regularFont;

            boldOutlineMaterial = null;
            if (boldFont != null && boldFont.material != null)
            {
                try
                {
                    Material m = new Material(boldFont.material);
                    m.name = "PixelifySans-Bold Outline";
                    m.EnableKeyword("OUTLINE_ON");
                    m.SetFloat("_OutlineWidth", 0.22f);
                    m.SetColor("_OutlineColor", new Color32(34, 28, 36, 255));
                    m.SetFloat("_FaceDilate", 0.12f);
                    AssetDatabase.CreateAsset(m, FontsRoot + "/PixelifySans-Bold Outline.mat");
                    boldOutlineMaterial = m;
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[EcoSorter3D] No se pudo crear el material con contorno: " + e.Message);
                }
            }
        }

        private static TMP_FontAsset GetOrCreateFontAsset(string ttfPath, string assetPath)
        {
            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null) return existing;
            Font font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (font == null) return null;
            try
            {
                TMP_FontAsset fa = TMP_FontAsset.CreateFontAsset(font);
                if (fa == null) return null;
                fa.name = Path.GetFileNameWithoutExtension(assetPath);
                AssetDatabase.CreateAsset(fa, assetPath);
                if (fa.atlasTextures != null && fa.atlasTextures.Length > 0 && fa.atlasTextures[0] != null)
                {
                    fa.atlasTextures[0].name = fa.name + " Atlas";
                    AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
                }
                if (fa.material != null)
                {
                    fa.material.name = fa.name + " Material";
                    AssetDatabase.AddObjectToAsset(fa.material, fa);
                }
                string missing;
                fa.TryAddCharacters(" ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyzÁÉÍÓÚÑÜáéíóúñü0123456789¡!¿?.,:;·%+-/()'\"", out missing);
                EditorUtility.SetDirty(fa);
                AssetDatabase.SaveAssets();
                return fa;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[EcoSorter3D] No se pudo crear la fuente " + ttfPath + ": " + e.Message);
                return null;
            }
        }

        // ==================================================================
        // 4. Datos
        // ==================================================================

        private static Dictionary<string, TrashData> CreateTrashData()
        {
            EnsureFolder(ItemsDataDir);
            var result = new Dictionary<string, TrashData>();
            foreach (ItemDef def in Catalog)
            {
                TrashData td = LoadOrCreate<TrashData>(ItemsDataDir + "/" + def.file.Replace("item_", "") + ".asset");
                td.itemName = def.displayName;
                td.type = def.type;
                td.sprite = LoadSprite("Items/" + def.file);
                td.altSprite = null;
                td.points = 10;
                td.isBomb = false;
                EditorUtility.SetDirty(td);
                result[def.file] = td;
            }
            return result;
        }

        private static TrashData CreateBombData()
        {
            TrashData bomb = LoadOrCreate<TrashData>(ItemsDataDir + "/bomba.asset");
            bomb.itemName = "Bomba";
            bomb.type = TrashType.NoAprovechable;
            bomb.sprite = LoadSprite("Items/bomb_0");
            bomb.altSprite = LoadSprite("Items/bomb_1");
            bomb.points = 0;
            bomb.isBomb = true;
            EditorUtility.SetDirty(bomb);
            return bomb;
        }

        private static LevelConfig[] CreateLevels(Dictionary<string, TrashData> items, TrashData bomb)
        {
            EnsureFolder(LevelsDataDir);
            TrashData[] level1Items = Catalog.Where(d => d.inLevel1).Select(d => items[d.file]).ToArray();
            TrashData[] allItems = Catalog.Select(d => items[d.file]).ToArray();
            TrashData[] fastItems = Catalog.Where(d => d.canBeFast).Select(d => items[d.file]).ToArray();

            bool created1;
            LevelConfig l1 = LoadOrCreate<LevelConfig>(LevelsDataDir + "/Nivel1_DiaEnElParque.asset", out created1);
            if (created1 || true) // siempre aplica los valores de diseño
            {
                l1.levelName = "Día en el parque";
                l1.pointsToComplete = 100;
                l1.initialSpeed = 1.2f;
                l1.speedIncreasePerSecond = 0.012f;
                l1.maxSpeed = 1.7f;
                l1.spawnInterval = 2.6f;
                l1.minSpawnInterval = 1.6f;
                l1.bombChance = 0f;
                l1.fastItemChance = 0f;
                l1.npcThrowsTrash = true;
                l1.npcThrowIntervalMin = 10f;
                l1.npcThrowIntervalMax = 15f;
                l1.sunColor = new Color(1f, 0.96f, 0.86f);
                l1.sunIntensity = 1.0f;
                l1.sunRotation = new Vector3(50f, -30f, 0f);
                l1.ambientSky = new Color(0.45f, 0.53f, 0.66f);
                l1.ambientEquator = new Color(0.38f, 0.43f, 0.38f);
                l1.ambientGround = new Color(0.22f, 0.2f, 0.17f);
                l1.fogColor = new Color(0.72f, 0.84f, 0.92f);
                l1.lampsOn = false;
            }
            if (true) l1.normalItems = level1Items;
            if (l1.bombItems == null) l1.bombItems = new TrashData[0];
            if (l1.fastItems == null) l1.fastItems = new TrashData[0];
            EditorUtility.SetDirty(l1);

            bool created2;
            LevelConfig l2 = LoadOrCreate<LevelConfig>(LevelsDataDir + "/Nivel2_Atardecer.asset", out created2);
            if (created2 || true)
            {
                l2.levelName = "Atardecer: ¡modo difícil!";
                l2.pointsToComplete = 200;
                l2.initialSpeed = 1.6f;
                l2.speedIncreasePerSecond = 0.02f;
                l2.maxSpeed = 2.4f;
                l2.spawnInterval = 2.0f;
                l2.minSpawnInterval = 1.2f;
                l2.bombChance = 0.15f;
                l2.fastItemChance = 0.12f;
                l2.fastSpeedMultiplier = 2.2f;
                l2.fastItemPoints = 30;
                l2.fastItemsPenalizeOnMiss = false;
                l2.npcThrowsTrash = true;
                l2.npcThrowIntervalMin = 6f;
                l2.npcThrowIntervalMax = 10f;
                l2.sunColor = new Color(1f, 0.62f, 0.38f);
                l2.sunIntensity = 0.8f;
                l2.sunRotation = new Vector3(16f, -55f, 0f);
                l2.ambientSky = new Color(0.45f, 0.38f, 0.55f);
                l2.ambientEquator = new Color(0.58f, 0.44f, 0.4f);
                l2.ambientGround = new Color(0.2f, 0.16f, 0.14f);
                l2.fogColor = new Color(0.85f, 0.58f, 0.48f);
                l2.lampsOn = true;
            }
            if (true) l2.normalItems = allItems;
            l2.bombItems = new[] { bomb };
            l2.fastItems = fastItems;
            EditorUtility.SetDirty(l2);

            return new[] { l1, l2 };
        }

        // ==================================================================
        // 5. Prefabs
        // ==================================================================

        private static TrashItem CreateItemPrefab(Sprite defaultSprite)
        {
            GameObject go = new GameObject("TrashItem");
            Rigidbody rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.4f;
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            BoxCollider col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.9f, 0.95f, 0.4f);

            GameObject spriteGo = new GameObject("Sprite");
            spriteGo.transform.SetParent(go.transform, false);
            spriteGo.transform.localScale = Vector3.one * ItemSpriteScale;
            SpriteRenderer sr = AddSprite(spriteGo, defaultSprite, 10);
            spriteGo.AddComponent<Billboard>();

            GameObject glowGo = new GameObject("Brillo");
            glowGo.transform.SetParent(go.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 0.2f, -0.3f);
            Light glow = glowGo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.range = 2.4f;
            glow.intensity = 1.2f;
            glow.shadows = LightShadows.None;
            glow.enabled = false;

            GameObject sparkGo = new GameObject("Destellos");
            sparkGo.transform.SetParent(go.transform, false);
            ParticleSystem spark = NewParticles(sparkGo, ParticleMaterial("M_Particula_Estrella", "particle_star"));
            ParticleSystem.MainModule main = spark.main;
            main.loop = true;
            main.playOnAwake = false;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.22f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.92f, 0.5f), new Color(1f, 0.75f, 0.2f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 40;
            ParticleSystem.EmissionModule em = spark.emission;
            em.rateOverTime = 16f;
            ParticleSystem.ShapeModule shape = spark.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.3f;
            FadeOut(spark, Color.white);

            TrashItem item = go.AddComponent<TrashItem>();
            item.body = rb;
            item.itemCollider = col;
            item.spriteRenderer = sr;
            item.glowLight = glow;
            item.sparkle = spark;
            go.AddComponent<DragAndDropItem>();
            return SavePrefab(go, PrefabsDir + "/TrashItem.prefab").GetComponent<TrashItem>();
        }

        private static PooledParticle CreateConfettiPrefab()
        {
            GameObject go = new GameObject("Confeti");
            ParticleSystem ps = NewParticles(go, ParticleMaterial("M_Particula_Confeti", "particle_square"));
            ParticleSystem.MainModule main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 1.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.useUnscaledTime = true;
            main.maxParticles = 60;
            main.stopAction = ParticleSystemStopAction.Callback;
            Gradient colors = new Gradient();
            colors.SetKeys(
                new[] { new GradientColorKey(new Color(0.91f, 0.38f, 0.32f), 0f), new GradientColorKey(new Color(0.99f, 0.9f, 0.45f), 0.33f),
                        new GradientColorKey(new Color(0.36f, 0.63f, 0.82f), 0.66f), new GradientColorKey(new Color(0.7f, 0.85f, 0.38f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            ParticleSystem.MinMaxGradient start = new ParticleSystem.MinMaxGradient(colors);
            start.mode = ParticleSystemGradientMode.RandomColor;
            main.startColor = start;
            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)40) });
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 35f;
            shape.radius = 0.2f;
            shape.rotation = new Vector3(-90f, 0f, 0f); // apunta hacia arriba
            ParticleSystem.RotationOverLifetimeModule rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
            FadeOut(ps, Color.white);
            go.AddComponent<PooledParticle>();
            return SavePrefab(go, PrefabsDir + "/Confeti.prefab").GetComponent<PooledParticle>();
        }

        private static PooledParticle CreateExplosionPrefab()
        {
            GameObject go = new GameObject("Explosion");
            ParticleSystem ps = NewParticles(go, ParticleMaterial("M_Particula_Suave", "particle_soft"));
            ParticleSystem.MainModule main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            main.gravityModifier = -0.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.useUnscaledTime = true;
            main.maxParticles = 80;
            main.stopAction = ParticleSystemStopAction.Callback;
            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)45) });
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.3f;
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.97f, 0.8f), 0f), new GradientColorKey(new Color(1f, 0.75f, 0.25f), 0.2f),
                        new GradientColorKey(new Color(0.9f, 0.35f, 0.15f), 0.45f), new GradientColorKey(new Color(0.3f, 0.3f, 0.32f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);

            GameObject flip = new GameObject("PixelArt");
            flip.transform.SetParent(go.transform, false);
            flip.transform.localScale = Vector3.one * 2.2f;
            AddSprite(flip, LoadSprite("FX/explosion_0"), 60);
            SpriteFrameAnimator anim = flip.AddComponent<SpriteFrameAnimator>();
            var frames = new List<Sprite>();
            for (int i = 0; i < 8; i++)
            {
                Sprite s = LoadSprite("FX/explosion_" + i);
                if (s != null) frames.Add(s);
            }
            anim.frames = frames.ToArray();
            anim.framesPerSecond = 16f;
            flip.AddComponent<Billboard>();

            GameObject lightGo = new GameObject("Destello");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.5f, -0.5f);
            Light l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.6f, 0.25f);
            l.range = 7f;
            l.shadows = LightShadows.None;
            LightFlash flash = lightGo.AddComponent<LightFlash>();
            flash.peakIntensity = 8f;
            flash.duration = 0.5f;

            go.AddComponent<PooledParticle>();
            return SavePrefab(go, PrefabsDir + "/Explosion.prefab").GetComponent<PooledParticle>();
        }

        private static FloatingText CreateFloatingTextPrefab()
        {
            GameObject go = new GameObject("FloatingText");
            TextMeshPro tmp = go.AddComponent<TextMeshPro>();
            ApplyFont(tmp, true, true);
            tmp.text = "+10";
            tmp.fontSize = 5f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.sortingOrder = 70;
            tmp.rectTransform.sizeDelta = new Vector2(6f, 1.5f);
            go.AddComponent<Billboard>();
            FloatingText ft = go.AddComponent<FloatingText>();
            ft.label = tmp;
            return SavePrefab(go, PrefabsDir + "/FloatingText.prefab").GetComponent<FloatingText>();
        }

        private static ParticleSystem NewParticles(GameObject go, Material mat)
        {
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            return ps;
        }

        private static void FadeOut(ParticleSystem ps, Color color)
        {
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
        }

        private static GameObject SavePrefab(GameObject go, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        // ==================================================================
        // 6. Mundo 3D
        // ==================================================================

        private static void BuildWorld(LevelConfig[] levels, TrashItem itemPrefab, PooledParticle confettiPrefab,
                                       PooledParticle explosionPrefab, FloatingText floatingPrefab)
        {
            LevelConfig day = levels[0];

            // ---------- Corrector de materiales (evita el morado si el pipeline no coincide) ----------
            new GameObject("PipelineMaterialFixer").AddComponent<PipelineMaterialFixer>();

            // ---------- Cámara ----------
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 7.0f, -8.0f);
            camGo.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 0.6f, 1.0f) - camGo.transform.position);
            Camera cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 42f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 150f;
            cam.clearFlags = CameraClearFlags.Skybox;
            camGo.AddComponent<AudioListener>();
            PhysicsRaycaster raycaster = camGo.AddComponent<PhysicsRaycaster>();
            raycaster.eventMask = ~(1 << IgnoreRaycastLayer); // solo los residuos se pueden tocar
            CameraFit fit = camGo.AddComponent<CameraFit>();
            fit.baseVerticalFov = 42f;
            CameraShake shake = camGo.AddComponent<CameraShake>();

            // ---------- Sol, cielo, luz ambiental y niebla ----------
            GameObject sunGo = new GameObject("Sol");
            sunGo.transform.rotation = Quaternion.Euler(day.sunRotation);
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = day.sunColor;
            sun.intensity = day.sunIntensity;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;

            RenderSettings.skybox = Mat("M_Cielo");
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = day.ambientSky;
            RenderSettings.ambientEquatorColor = day.ambientEquator;
            RenderSettings.ambientGroundColor = day.ambientGround;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 35f;
            RenderSettings.fogEndDistance = 95f;
            RenderSettings.fogColor = day.fogColor;

            // ---------- Parque ----------
            Transform park = new GameObject("Parque").transform;
            Prim(PrimitiveType.Plane, "Cesped", park, new Vector3(0f, 0f, 10f), new Vector3(10f, 1f, 8f), Mat("M_Cesped"), false, false);
            Prim(PrimitiveType.Plane, "CaminoTachos", park, new Vector3(0f, 0.01f, -1.4f), new Vector3(2.2f, 1f, 0.5f), Mat("M_Camino"), false, false);
            Prim(PrimitiveType.Plane, "CaminoVecino", park, new Vector3(0f, 0.01f, NpcZ), new Vector3(2.2f, 1f, 0.25f), Mat("M_CaminoAtras"), false, false);

            Random rng = new Random(12);
            float[,] trees = { { -9f, 6.5f }, { -6f, 8.5f }, { -2.5f, 10f }, { 1.5f, 8.8f }, { 5f, 10.5f }, { 8.5f, 7f }, { -11f, 12f },
                               { 11f, 11f }, { -4f, 14f }, { 3.5f, 15f }, { 9f, 16f }, { -8f, 17f }, { -12f, 4f }, { 12f, 3.5f }, { 0f, 18f } };
            for (int i = 0; i < trees.GetLength(0); i++)
                CreateTree(park, new Vector3(trees[i, 0], 0f, trees[i, 1]), 0.85f + (float)rng.NextDouble() * 0.5f, i);
            for (float x = -11f; x <= 11f; x += 2.6f)
            {
                float s = 0.8f + (float)rng.NextDouble() * 0.5f;
                Prim(PrimitiveType.Sphere, "Arbusto", park, new Vector3(x + (float)rng.NextDouble(), 0.35f, 6.4f + (float)rng.NextDouble()),
                     new Vector3(1.6f * s, 0.9f * s, 1.1f * s), Mat(i2m(rng.Next(3))), false, true);
            }
            CreateBench(park, new Vector3(-3.2f, 0f, 5.4f));
            CreateBench(park, new Vector3(3.6f, 0f, 5.4f));

            // Faroles (se encienden en el atardecer)
            var lampLights = new List<Light>();
            var bulbs = new List<Renderer>();
            foreach (float x in new[] { -7f, -0.6f, 6.4f })
            {
                Transform lamp = new GameObject("Farol").transform;
                lamp.SetParent(park, false);
                lamp.localPosition = new Vector3(x, 0f, 5.2f);
                Prim(PrimitiveType.Cylinder, "Poste", lamp, new Vector3(0f, 1.6f, 0f), new Vector3(0.12f, 1.6f, 0.12f), Mat("M_MetalOscuro"));
                GameObject bulb = Prim(PrimitiveType.Sphere, "Foco", lamp, new Vector3(0f, 3.35f, 0f), Vector3.one * 0.45f, Mat("M_FocoApagado"));
                bulbs.Add(bulb.GetComponent<Renderer>());
                GameObject lightGo = new GameObject("Luz");
                lightGo.transform.SetParent(lamp, false);
                lightGo.transform.localPosition = new Vector3(0f, 3.1f, -0.2f);
                Light l = lightGo.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1f, 0.8f, 0.5f);
                l.range = 8f;
                l.intensity = 0f;
                l.shadows = LightShadows.None;
                l.enabled = false;
                lampLights.Add(l);
            }

            // Fondo: colinas y ciudad
            Prim(PrimitiveType.Sphere, "Colina", park, new Vector3(-22f, -3f, 48f), new Vector3(46f, 14f, 24f), Mat("M_Colinas"), false, false);
            Prim(PrimitiveType.Sphere, "Colina", park, new Vector3(24f, -4f, 52f), new Vector3(52f, 16f, 26f), Mat("M_Colinas"), false, false);
            for (int i = 0; i < 14; i++)
            {
                float w = 4f + (float)rng.NextDouble() * 3f;
                float h = 6f + (float)rng.NextDouble() * 12f;
                float x = -34f + i * 5.2f + (float)rng.NextDouble();
                Prim(PrimitiveType.Cube, "Edificio", park, new Vector3(x, h * 0.5f, 34f + (float)rng.NextDouble() * 6f),
                     new Vector3(w, h, 4f), Mat("M_Edificio" + (1 + i % 3)), false, false);
            }

            // Basura decorativa del parque (desaparece al avanzar)
            Transform props = new GameObject("BasuraDelParque").transform;
            int placed = 0;
            while (placed < 32)
            {
                float x = -11f + (float)rng.NextDouble() * 22f;
                float z = -3.5f + (float)rng.NextDouble() * 14f;
                bool nearBelt = z > 0.4f && z < 2.9f;
                bool nearBins = Mathf.Abs(x) < 4.6f && z > -2.4f && z < 0f;
                bool onPath = z > 3.3f && z < 4.4f;
                if (nearBelt || nearBins || onPath) continue;
                PrimitiveType type = placed % 3 == 0 ? PrimitiveType.Cylinder : placed % 3 == 1 ? PrimitiveType.Cube : PrimitiveType.Sphere;
                float s = 0.15f + (float)rng.NextDouble() * 0.18f;
                GameObject t = Prim(type, "Basura", props, new Vector3(x, s * 0.5f, z), new Vector3(s, s * (type == PrimitiveType.Cylinder ? 1.2f : 0.7f), s),
                                    Mat("M_Basura" + (1 + placed % 5)));
                t.transform.rotation = Quaternion.Euler(type == PrimitiveType.Cylinder ? 90f : 0f, (float)rng.NextDouble() * 360f, 0f);
                placed++;
            }
            props.gameObject.AddComponent<ParkCleanliness>();

            // ---------- Cinta transportadora ----------
            GameObject beltGo = new GameObject("CintaTransportadora");
            beltGo.transform.position = new Vector3(0f, 0f, BeltZ);
            GameObject baseGo = Prim(PrimitiveType.Cube, "Base", beltGo.transform, new Vector3(0f, BeltTopY - 0.15f, 0f),
                                     new Vector3(BeltLength, 0.3f, 1.5f), Mat("M_MetalOscuro"), true);
            baseGo.layer = IgnoreRaycastLayer;
            Prim(PrimitiveType.Cube, "BarandaFrente", beltGo.transform, new Vector3(0f, BeltTopY + 0.06f, -0.78f), new Vector3(BeltLength, 0.12f, 0.08f), Mat("M_Baranda"));
            Prim(PrimitiveType.Cube, "BarandaFondo", beltGo.transform, new Vector3(0f, BeltTopY + 0.06f, 0.78f), new Vector3(BeltLength, 0.12f, 0.08f), Mat("M_Baranda"));
            Transform slatsRoot = new GameObject("Tablillas").transform;
            slatsRoot.SetParent(beltGo.transform, false);
            slatsRoot.localPosition = new Vector3(0f, BeltTopY + 0.02f, 0f);
            var slats = new Transform[SlatCount];
            for (int i = 0; i < SlatCount; i++)
            {
                slats[i] = Prim(PrimitiveType.Cube, "Tablilla_" + i, slatsRoot, new Vector3((i - (SlatCount - 1) * 0.5f) * SlatSpacing, 0f, 0f),
                                new Vector3(SlatSpacing * 0.82f, 0.04f, 1.32f), Mat(i % 2 == 0 ? "M_Caucho" : "M_Caucho2"), false, false).transform;
            }
            for (float x = -8f; x <= 8.01f; x += 4f)
            {
                Prim(PrimitiveType.Cube, "Pata", beltGo.transform, new Vector3(x, (BeltTopY - 0.3f) * 0.5f, -0.6f), new Vector3(0.14f, BeltTopY - 0.3f, 0.14f), Mat("M_Metal"));
                Prim(PrimitiveType.Cube, "Pata", beltGo.transform, new Vector3(x, (BeltTopY - 0.3f) * 0.5f, 0.6f), new Vector3(0.14f, BeltTopY - 0.3f, 0.14f), Mat("M_Metal"));
            }
            var rollers = new List<Transform>();
            foreach (float x in new[] { -BeltLength * 0.5f, BeltLength * 0.5f })
            {
                GameObject r = Prim(PrimitiveType.Cylinder, "Rodillo", beltGo.transform, new Vector3(x, BeltTopY - 0.15f, 0f), new Vector3(0.5f, 0.76f, 0.5f), Mat("M_Metal"));
                r.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                rollers.Add(r.transform);
            }
            ConveyorBelt belt = beltGo.AddComponent<ConveyorBelt>();
            belt.itemY = ItemY;
            belt.beltZ = BeltZ;
            belt.spawnX = -8.6f;
            belt.despawnX = 8.6f;
            belt.slats = slats;
            belt.slatSpacing = SlatSpacing;
            belt.rollers = rollers.ToArray();
            belt.rollerRadius = 0.25f;

            // ---------- Tachos ----------
            Transform binsRoot = new GameObject("Tachos").transform;
            CreateBin(binsRoot, 0, TrashType.Plastico, "M_TachoBlanco", "icon_plastico", "PLÁSTICO", new Color(1f, 0.95f, 0.85f));
            CreateBin(binsRoot, 1, TrashType.Organico, "M_TachoMarron", "icon_organico", "ORGÁNICOS", new Color(1f, 0.65f, 0.35f));
            CreateBin(binsRoot, 2, TrashType.Metales, "M_TachoAmarillo", "icon_metales", "METALES", new Color(1f, 0.88f, 0.35f));
            CreateBin(binsRoot, 3, TrashType.NoAprovechable, "M_TachoNegro", "icon_noaprovechable", "NO APROVECHABLES", new Color(0.75f, 0.65f, 1f));

            // ---------- Spawner + aviso del objeto dorado ----------
            GameObject spawnerGo = new GameObject("Spawner");
            TrashSpawner spawner = spawnerGo.AddComponent<TrashSpawner>();
            spawner.itemPrefab = itemPrefab;
            GameObject warn = new GameObject("AvisoDorado");
            warn.transform.SetParent(spawnerGo.transform, false);
            warn.transform.position = new Vector3(-5.8f, ItemY + 1.1f, BeltZ);
            warn.transform.localScale = Vector3.one * 1.8f;
            AddSprite(warn, LoadSprite("FX/warning_icon"), 80);
            warn.AddComponent<Billboard>();
            Light warnLight = new GameObject("Luz").AddComponent<Light>();
            warnLight.transform.SetParent(warn.transform, false);
            warnLight.transform.localPosition = new Vector3(0f, 0f, -0.4f);
            warnLight.type = LightType.Point;
            warnLight.color = new Color(1f, 0.85f, 0.3f);
            warnLight.range = 3f;
            warnLight.intensity = 3f;
            warnLight.shadows = LightShadows.None;
            spawner.warningIndicator = warn;
            warn.SetActive(false);

            // ---------- NPC ----------
            CreateNpc(spawner);

            // ---------- Managers ----------
            GameObject audioGo = new GameObject("AudioManager");
            AudioManager audio = audioGo.AddComponent<AudioManager>();
            audio.musicSource = audioGo.AddComponent<AudioSource>();
            audio.musicSource.playOnAwake = false;
            audio.musicSource.loop = true;
            audio.sfxSource = audioGo.AddComponent<AudioSource>();
            audio.sfxSource.playOnAwake = false;
            audio.music = LoadClip("Music/music_loop");
            audio.correctClip = LoadClip("SFX/sfx_correct");
            audio.wrongClip = LoadClip("SFX/sfx_wrong");
            audio.explosionClip = LoadClip("SFX/sfx_explosion");
            audio.warningClip = LoadClip("SFX/sfx_warning");
            audio.levelCompleteClip = LoadClip("SFX/sfx_level_complete");
            audio.victoryClip = LoadClip("SFX/sfx_victory");
            audio.gameOverClip = LoadClip("SFX/sfx_game_over");
            audio.clickClip = LoadClip("SFX/sfx_click");
            audio.pickupClip = LoadClip("SFX/sfx_pickup");
            audio.dropClip = LoadClip("SFX/sfx_drop");
            audio.throwClip = LoadClip("SFX/sfx_throw");

            GameObject fxGo = new GameObject("EffectsManager");
            EffectsManager fx = fxGo.AddComponent<EffectsManager>();
            fx.floatingTextPrefab = floatingPrefab;
            fx.confettiPrefab = confettiPrefab;
            fx.explosionPrefab = explosionPrefab;

            GameObject lightingGo = new GameObject("LightingController");
            LightingController lighting = lightingGo.AddComponent<LightingController>();
            lighting.sun = sun;
            lighting.lampLights = lampLights.ToArray();
            lighting.lampBulbs = bulbs.ToArray();
            lighting.bulbOnMaterial = Mat("M_FocoEncendido");
            lighting.bulbOffMaterial = Mat("M_FocoApagado");
            lighting.menuLighting = day;

            GameObject gmGo = new GameObject("GameManager");
            GameManager gm = gmGo.AddComponent<GameManager>();
            UIManager ui = BuildCanvas(gm);
            gm.levels = levels;
            gm.ui = ui;
            gm.spawner = spawner;
            gm.cameraShake = shake;

            // ---------- EventSystem ----------
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            InputSystemUIInputModule module = es.AddComponent<InputSystemUIInputModule>();
            MethodInfo reset = typeof(InputSystemUIInputModule).GetMethod("Reset", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
            if (reset != null)
            {
                try { reset.Invoke(module, null); }
                catch (Exception e) { Debug.LogWarning("[EcoSorter3D] Las acciones de UI se asignarán al iniciar: " + e.Message); }
            }
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        private static string i2m(int i)
        {
            return i == 0 ? "M_Hojas1" : i == 1 ? "M_Hojas2" : "M_Hojas3";
        }

        private static void CreateTree(Transform parent, Vector3 position, float scale, int seed)
        {
            Transform tree = new GameObject("Arbol").transform;
            tree.SetParent(parent, false);
            tree.localPosition = position;
            tree.localScale = Vector3.one * scale;
            Prim(PrimitiveType.Cylinder, "Tronco", tree, new Vector3(0f, 1.2f, 0f), new Vector3(0.35f, 1.2f, 0.35f), Mat("M_Tronco"));
            Prim(PrimitiveType.Sphere, "Copa", tree, new Vector3(0f, 3.0f, 0f), Vector3.one * 2.4f, Mat(i2m(seed % 3)));
            Prim(PrimitiveType.Sphere, "Copa", tree, new Vector3(0.6f, 3.6f, 0.2f), Vector3.one * 1.8f, Mat(i2m((seed + 1) % 3)));
            Prim(PrimitiveType.Sphere, "Copa", tree, new Vector3(-0.55f, 3.4f, -0.3f), Vector3.one * 1.7f, Mat(i2m((seed + 2) % 3)));
        }

        private static void CreateBench(Transform parent, Vector3 position)
        {
            Transform bench = new GameObject("Banca").transform;
            bench.SetParent(parent, false);
            bench.localPosition = position;
            Prim(PrimitiveType.Cube, "Asiento", bench, new Vector3(0f, 0.5f, 0f), new Vector3(1.8f, 0.08f, 0.5f), Mat("M_Madera"));
            Prim(PrimitiveType.Cube, "Respaldo", bench, new Vector3(0f, 0.85f, 0.24f), new Vector3(1.8f, 0.45f, 0.07f), Mat("M_Madera"));
            foreach (float x in new[] { -0.8f, 0.8f })
            {
                Prim(PrimitiveType.Cube, "Pata", bench, new Vector3(x, 0.25f, -0.18f), new Vector3(0.08f, 0.5f, 0.08f), Mat("M_MetalOscuro"));
                Prim(PrimitiveType.Cube, "Pata", bench, new Vector3(x, 0.45f, 0.2f), new Vector3(0.08f, 0.9f, 0.08f), Mat("M_MetalOscuro"));
            }
        }

        private static void CreateBin(Transform parent, int index, TrashType type, string material, string icon, string label, Color lightColor)
        {
            GameObject bin = new GameObject("Tacho_" + type);
            bin.transform.SetParent(parent, false);
            bin.transform.position = new Vector3(BinX[index], 0f, BinZ);

            // Trigger interior: detecta los residuos que caen adentro.
            BoxCollider trigger = bin.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.5f, 0f);
            trigger.size = new Vector3(1.2f, 0.85f, 1.0f);

            Transform model = new GameObject("Modelo").transform;
            model.SetParent(bin.transform, false);
            Material m = Mat(material);
            Prim(PrimitiveType.Cube, "Fondo", model, new Vector3(0f, 0.04f, 0f), new Vector3(1.4f, 0.08f, 1.2f), m, true);
            Prim(PrimitiveType.Cube, "ParedFrente", model, new Vector3(0f, 0.6f, -0.56f), new Vector3(1.4f, 1.2f, 0.08f), m, true);
            Prim(PrimitiveType.Cube, "ParedFondo", model, new Vector3(0f, 0.6f, 0.56f), new Vector3(1.4f, 1.2f, 0.08f), m, true);
            Prim(PrimitiveType.Cube, "ParedIzq", model, new Vector3(-0.66f, 0.6f, 0f), new Vector3(0.08f, 1.2f, 1.2f), m, true);
            Prim(PrimitiveType.Cube, "ParedDer", model, new Vector3(0.66f, 0.6f, 0f), new Vector3(0.08f, 1.2f, 1.2f), m, true);
            GameObject lid = Prim(PrimitiveType.Cube, "Tapa", model, new Vector3(0f, 1.62f, 0.78f), new Vector3(1.5f, 0.06f, 1.2f), m);
            lid.transform.localRotation = Quaternion.Euler(-70f, 0f, 0f); // tapa abierta hacia atrás

            GameObject iconGo = new GameObject("Icono");
            iconGo.transform.SetParent(model, false);
            iconGo.transform.localPosition = new Vector3(0f, 0.62f, -0.61f);
            iconGo.transform.localScale = Vector3.one * 1.15f;
            AddSprite(iconGo, LoadSprite("Icons/" + icon), 5);

            GameObject labelGo = new GameObject("Etiqueta");
            labelGo.transform.SetParent(bin.transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 1.5f, -0.7f);
            TextMeshPro tmp = labelGo.AddComponent<TextMeshPro>();
            ApplyFont(tmp, true, true);
            tmp.text = label;
            tmp.fontSize = label.Length > 10 ? 2.1f : 2.8f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.sortingOrder = 6;
            tmp.rectTransform.sizeDelta = new Vector2(2.2f, 0.6f);
            if (boldOutlineMaterial == null) tmp.color = new Color(0.12f, 0.1f, 0.12f); // sin contorno: texto oscuro
            labelGo.AddComponent<Billboard>();

            GameObject lightGo = new GameObject("Luz");
            lightGo.transform.SetParent(bin.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 2.3f, -0.5f);
            Light l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = lightColor;
            l.range = 3.5f;
            l.intensity = 0.7f;
            l.shadows = LightShadows.None;

            SetLayerRecursive(bin, IgnoreRaycastLayer); // el toque solo detecta residuos

            RecycleBin rb = bin.AddComponent<RecycleBin>();
            rb.acceptedType = type;
            rb.model = model;
            rb.binLight = l;
            rb.openingHalfSize = new Vector2(0.62f, 0.52f);
            rb.mouthHeight = 1.25f;
        }

        private static void CreateNpc(TrashSpawner spawner)
        {
            GameObject npc = new GameObject("VecinoDescuidado (NPC)");
            npc.transform.position = new Vector3(-3f, 0f, NpcZ);
            npc.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            Transform model = new GameObject("Modelo").transform;
            model.SetParent(npc.transform, false);

            Transform legL = Pivot("PiernaIzq", model, new Vector3(-0.13f, 0.78f, 0f));
            Prim(PrimitiveType.Cube, "Pierna", legL, new Vector3(0f, -0.39f, 0f), new Vector3(0.18f, 0.78f, 0.2f), Mat("M_Pantalon"));
            Transform legR = Pivot("PiernaDer", model, new Vector3(0.13f, 0.78f, 0f));
            Prim(PrimitiveType.Cube, "Pierna", legR, new Vector3(0f, -0.39f, 0f), new Vector3(0.18f, 0.78f, 0.2f), Mat("M_Pantalon"));
            Prim(PrimitiveType.Capsule, "Torso", model, new Vector3(0f, 1.12f, 0f), new Vector3(0.56f, 0.4f, 0.36f), Mat("M_Camisa"));
            Prim(PrimitiveType.Sphere, "Cabeza", model, new Vector3(0f, 1.78f, 0f), Vector3.one * 0.42f, Mat("M_Piel"));
            Prim(PrimitiveType.Sphere, "OjoIzq", model, new Vector3(-0.08f, 1.82f, 0.19f), Vector3.one * 0.06f, Mat("M_Ojos"));
            Prim(PrimitiveType.Sphere, "OjoDer", model, new Vector3(0.08f, 1.82f, 0.19f), Vector3.one * 0.06f, Mat("M_Ojos"));
            Prim(PrimitiveType.Cylinder, "Gorra", model, new Vector3(0f, 1.96f, 0f), new Vector3(0.44f, 0.05f, 0.44f), Mat("M_Gorra"));
            Prim(PrimitiveType.Cube, "Visera", model, new Vector3(0f, 1.95f, 0.26f), new Vector3(0.3f, 0.03f, 0.2f), Mat("M_Gorra"));

            Transform armL = Pivot("BrazoIzq", model, new Vector3(-0.37f, 1.45f, 0f));
            Prim(PrimitiveType.Cube, "Brazo", armL, new Vector3(0f, -0.3f, 0f), new Vector3(0.14f, 0.6f, 0.14f), Mat("M_Camisa"));
            Prim(PrimitiveType.Sphere, "ManoIzq", armL, new Vector3(0f, -0.64f, 0f), Vector3.one * 0.15f, Mat("M_Piel"));
            Transform armR = Pivot("BrazoDer", model, new Vector3(0.37f, 1.45f, 0f));
            Prim(PrimitiveType.Cube, "Brazo", armR, new Vector3(0f, -0.3f, 0f), new Vector3(0.14f, 0.6f, 0.14f), Mat("M_Camisa"));
            GameObject hand = Prim(PrimitiveType.Sphere, "ManoDer", armR, new Vector3(0f, -0.64f, 0f), Vector3.one * 0.15f, Mat("M_Piel"));

            NpcController ai = npc.AddComponent<NpcController>();
            ai.spawner = spawner;
            ai.model = model;
            ai.leftLeg = legL;
            ai.rightLeg = legR;
            ai.leftArm = armL;
            ai.rightArm = armR;
            ai.hand = hand.transform;
        }

        private static Transform Pivot(string name, Transform parent, Vector3 localPos)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
        }

        // ==================================================================
        // 6. Canvas e interfaz
        // ==================================================================

        private static UIManager BuildCanvas(GameManager gm)
        {
            GameObject canvasGo = new GameObject("Canvas", typeof(RectTransform));
            canvasGo.layer = UiLayer;
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100f;
            canvasGo.AddComponent<GraphicRaycaster>();
            UIManager ui = canvasGo.AddComponent<UIManager>();
            Transform root = canvasGo.transform;

            Sprite panelSprite = LoadSprite("UI/ui_panel");
            Sprite green = LoadSprite("UI/ui_button_green");
            Sprite orange = LoadSprite("UI/ui_button_orange");
            Sprite blue = LoadSprite("UI/ui_button_blue");
            Sprite square = LoadSprite("UI/ui_button_square");

            // ---------------- HUD ----------------
            RectTransform hud = Stretch(NewUI("HUD", root));
            RectTransform bar = NewUI("BarraSuperior", hud);
            bar.anchorMin = new Vector2(0f, 1f);
            bar.anchorMax = new Vector2(1f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.anchoredPosition = Vector2.zero;
            bar.sizeDelta = new Vector2(0f, 124f);
            AddImage(bar, LoadSprite("UI/ui_hud_bar"), new Color(1f, 1f, 1f, 0.85f), true, false);

            RectTransform hearts = NewUI("Corazones", hud);
            hearts.anchorMin = hearts.anchorMax = new Vector2(0f, 1f);
            hearts.pivot = new Vector2(0f, 1f);
            hearts.anchoredPosition = new Vector2(32f, -22f);
            hearts.sizeDelta = new Vector2(320f, 76f);
            HorizontalLayoutGroup hlg = hearts.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            RectTransform heartTpl = NewUI("CorazonPlantilla", hearts);
            heartTpl.sizeDelta = new Vector2(76f, 76f);
            Image heartImg = AddImage(heartTpl, LoadSprite("UI/heart_full"), Color.white, false, false);

            TMP_Text levelText = AddText(Place(NewUI("Nivel", hud), new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(1000f, 52f)),
                "Nivel 1 · Introducción", 38f, Color.white, true, true);

            RectTransform progBg = Place(NewUI("BarraProgreso", hud), new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(580f, 38f));
            AddImage(progBg, LoadSprite("UI/ui_bar_bg"), Color.white, true, false);
            RectTransform fillArea = Stretch(NewUI("AreaRelleno", progBg), 6f);
            RectTransform fill = Stretch(NewUI("Relleno", fillArea));
            AddImage(fill, LoadSprite("UI/ui_bar_fill"), Color.white, true, false);
            TMP_Text progText = AddText(Stretch(NewUI("TextoProgreso", progBg)), "0 / 100", 26f, Color.white, true, true);

            RectTransform scoreRt = NewUI("Puntaje", hud);
            scoreRt.anchorMin = scoreRt.anchorMax = new Vector2(1f, 1f);
            scoreRt.pivot = new Vector2(1f, 0.5f);
            scoreRt.anchoredPosition = new Vector2(-235f, -62f);
            scoreRt.sizeDelta = new Vector2(440f, 64f);
            TMP_Text scoreText = AddText(scoreRt, "Puntos: 0", 46f, Gold, true, true, TextAlignmentOptions.Right);

            Button pauseBtn = CreateIconButton(hud, "BotonPausa", square, LoadSprite("UI/icon_pause"), new Vector2(1f, 1f), new Vector2(-170f, -62f), gm.PauseGame);

            // ---------------- Banner de nivel ----------------
            RectTransform banner = Place(NewUI("BannerNivel", root), new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(1400f, 360f));
            CanvasGroup bannerGroup = banner.gameObject.AddComponent<CanvasGroup>();
            bannerGroup.blocksRaycasts = false;
            bannerGroup.interactable = false;
            TMP_Text bannerTitle = AddText(Place(NewUI("Titulo", banner), new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(1400f, 200f)),
                "Nivel 1", 160f, Gold, true, true);
            TMP_Text bannerSub = AddText(Place(NewUI("Subtitulo", banner), new Vector2(0.5f, 0.5f), new Vector2(0f, -100f), new Vector2(1400f, 90f)),
                "Introducción", 62f, Color.white, true, true);

            // ---------------- Destello rojo ----------------
            RectTransform flashRt = Stretch(NewUI("DestelloDanio", root));
            Image flash = AddImage(flashRt, null, new Color(0.9f, 0.1f, 0.1f, 0f), false, false);

            // ---------------- Menú principal ----------------
            RectTransform menu = CreateOverlay(root, "PanelMenu", 0.25f);
            RectTransform titleGroup = Place(NewUI("Titulo", menu), new Vector2(0.5f, 0.5f), new Vector2(0f, 250f), new Vector2(1400f, 300f));
            titleGroup.gameObject.AddComponent<AnimatedTitle>();
            AddImage(Place(NewUI("Logo", titleGroup), new Vector2(0.5f, 0.5f), new Vector2(-500f, 20f), new Vector2(210f, 210f)),
                LoadSprite("UI/logo_tierra"), Color.white, false, false);
            AddText(Place(NewUI("Nombre", titleGroup), new Vector2(0.5f, 0.5f), new Vector2(110f, 45f), new Vector2(1100f, 190f)),
                "EcoSorter", 180f, Gold, true, true);
            AddText(Place(NewUI("Subtitulo", titleGroup), new Vector2(0.5f, 0.5f), new Vector2(110f, -85f), new Vector2(1100f, 90f)),
                "Desafío ODS 12", 66f, Color.white, true, true);
            AddText(Place(NewUI("Lema", menu), new Vector2(0.5f, 0.5f), new Vector2(0f, 45f), new Vector2(1400f, 60f)),
                "¡Clasifica la basura y salva el parque!", 42f, Color.white, true, true);
            CreateButton(menu, "BotonJugar", "JUGAR", green, new Vector2(0f, -90f), new Vector2(500f, 124f), gm.PlayGame, 56f);
            CreateButton(menu, "BotonComoJugar", "CÓMO JUGAR", blue, new Vector2(0f, -235f), new Vector2(500f, 112f), gm.ShowHowToPlay, 46f);
            TMP_Text menuRecord = AddText(Place(NewUI("Record", menu), new Vector2(0.5f, 0.5f), new Vector2(0f, -355f), new Vector2(800f, 60f)),
                "Récord: 0", 42f, Gold, true, true);
            AddText(Place(NewUI("Creditos", menu), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(1600f, 50f)),
                "ODS 12 · Producción y consumo responsables · Versión 3D", 28f, Color.white, true, true);

            // ---------------- Cómo jugar ----------------
            RectTransform howTo = CreateOverlay(root, "PanelComoJugar", 0.6f);
            RectTransform howWin = CreateWindow(howTo, new Vector2(1500f, 920f));
            AddText(Place(NewUI("Titulo", howWin), new Vector2(0.5f, 0.5f), new Vector2(0f, 375f), new Vector2(1200f, 100f)),
                "Cómo jugar", 76f, TitleGreen, true, false);
            CreateHowToRow(howWin, 255f, "Items/item_plastico_botella_pet",
                "1. Arrastra cada residuo de la cinta y suéltalo sobre el tacho de su color: caerá adentro.");
            CreateHowToRow(howWin, 125f, "UI/heart_full",
                "2. Si te equivocas o dejas escapar un residuo, pierdes una vida. ¡Cuidado con el vecino que bota basura!");
            CreateHowToRow(howWin, -5f, "Items/bomb_0",
                "3. Nivel 2 (atardecer): ¡no toques las bombas! Los objetos dorados son rápidos y valen +30.");
            string[] binSprites = { "bin_blanco", "bin_marron", "bin_amarillo", "bin_negro" };
            string[] binNames = { "Blanco\nPlástico", "Marrón\nOrgánicos", "Amarillo\nMetales", "Negro\nNo aprovechables" };
            for (int i = 0; i < 4; i++)
            {
                float x = -480f + i * 320f;
                AddImage(Place(NewUI("Tacho_" + i, howWin), new Vector2(0.5f, 0.5f), new Vector2(x, -160f), new Vector2(120f, 140f)),
                    LoadSprite("Bins/" + binSprites[i]), Color.white, false, false);
                AddText(Place(NewUI("NombreTacho_" + i, howWin), new Vector2(0.5f, 0.5f), new Vector2(x, -275f), new Vector2(300f, 80f)),
                    binNames[i], 28f, DarkText, true, false);
            }
            CreateButton(howWin, "BotonEntendido", "¡ENTENDIDO!", green, new Vector2(0f, -380f), new Vector2(460f, 104f), gm.CloseHowToPlay, 44f);

            // ---------------- Pausa ----------------
            RectTransform pause = CreateOverlay(root, "PanelPausa", 0.55f);
            RectTransform pauseWin = CreateWindow(pause, new Vector2(780f, 740f));
            AddText(Place(NewUI("Titulo", pauseWin), new Vector2(0.5f, 0.5f), new Vector2(0f, 255f), new Vector2(700f, 110f)),
                "Pausa", 84f, TitleGreen, true, false);
            CreateButton(pauseWin, "BotonContinuar", "CONTINUAR", green, new Vector2(0f, 95f), new Vector2(480f, 112f), gm.ResumeGame, 46f);
            CreateButton(pauseWin, "BotonReintentar", "REINTENTAR", orange, new Vector2(0f, -45f), new Vector2(480f, 112f), gm.RetryGame, 46f);
            CreateButton(pauseWin, "BotonMenu", "MENÚ PRINCIPAL", blue, new Vector2(0f, -185f), new Vector2(480f, 112f), gm.GoToMainMenu, 42f);

            // ---------------- Nivel completado ----------------
            RectTransform lc = CreateOverlay(root, "PanelNivelCompletado", 0.55f);
            RectTransform lcWin = CreateWindow(lc, new Vector2(1150f, 800f));
            TMP_Text lcTitle = AddText(Place(NewUI("Titulo", lcWin), new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(1050f, 110f)),
                "¡Nivel completado!", 74f, TitleGreen, true, false);
            TMP_Text lcScore = AddText(Place(NewUI("Puntaje", lcWin), new Vector2(0.5f, 0.5f), new Vector2(0f, 190f), new Vector2(1000f, 70f)),
                "Puntaje: 0", 54f, DarkText, true, false);
            TMP_Text lcLife = AddText(Place(NewUI("Vida", lcWin), new Vector2(0.5f, 0.5f), new Vector2(0f, 115f), new Vector2(1000f, 56f)),
                "Recuperas 1 vida", 34f, TitleRed, true, false);
            TMP_Text lcFact = AddText(Place(NewUI("Dato", lcWin), new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(940f, 200f)),
                "Dato ODS 12", 34f, DarkText, false, false);
            CreateButton(lcWin, "BotonSiguiente", "SIGUIENTE NIVEL", green, new Vector2(0f, -275f), new Vector2(560f, 120f), gm.NextLevel, 48f);

            // ---------------- Victoria ----------------
            RectTransform vic = CreateOverlay(root, "PanelVictoria", 0.55f);
            RectTransform vicWin = CreateWindow(vic, new Vector2(1150f, 880f));
            AddText(Place(NewUI("Titulo", vicWin), new Vector2(0.5f, 0.5f), new Vector2(0f, 340f), new Vector2(1050f, 120f)),
                "¡Victoria!", 96f, TitleGreen, true, false);
            AddText(Place(NewUI("Subtitulo", vicWin), new Vector2(0.5f, 0.5f), new Vector2(0f, 250f), new Vector2(1050f, 60f)),
                "¡Salvaste el parque!", 44f, DarkText, true, false);
            TMP_Text vicScore = AddText(Place(NewUI("Puntaje", vicWin), new Vector2(0.5f, 0.5f), new Vector2(0f, 168f), new Vector2(1000f, 70f)),
                "Puntaje: 0", 54f, DarkText, true, false);
            TMP_Text vicRecord = AddText(Place(NewUI("Record", vicWin), new Vector2(0.5f, 0.5f), new Vector2(0f, 102f), new Vector2(1000f, 56f)),
                "Récord: 0", 40f, DarkText, true, false);
            TMP_Text vicNew = AddText(Place(NewUI("NuevoRecord", vicWin), new Vector2(0.5f, 0.5f), new Vector2(0f, 45f), new Vector2(1000f, 56f)),
                "¡Nuevo récord!", 42f, Orange, true, true);
            vicNew.gameObject.AddComponent<UIPopIn>();
            TMP_Text vicFact = AddText(Place(NewUI("Dato", vicWin), new Vector2(0.5f, 0.5f), new Vector2(0f, -100f), new Vector2(960f, 190f)),
                "Dato ODS 12", 32f, DarkText, false, false);
            CreateButton(vicWin, "BotonJugarDeNuevo", "JUGAR DE NUEVO", green, new Vector2(-260f, -320f), new Vector2(470f, 112f), gm.RetryGame, 40f);
            CreateButton(vicWin, "BotonMenu", "MENÚ PRINCIPAL", blue, new Vector2(260f, -320f), new Vector2(470f, 112f), gm.GoToMainMenu, 40f);

            // ---------------- Game Over ----------------
            RectTransform go = CreateOverlay(root, "PanelGameOver", 0.6f);
            RectTransform goWin = CreateWindow(go, new Vector2(1150f, 880f));
            AddText(Place(NewUI("Titulo", goWin), new Vector2(0.5f, 0.5f), new Vector2(0f, 340f), new Vector2(1050f, 120f)),
                "Fin del juego", 90f, TitleRed, true, false);
            AddText(Place(NewUI("Subtitulo", goWin), new Vector2(0.5f, 0.5f), new Vector2(0f, 250f), new Vector2(1050f, 60f)),
                "¡El parque todavía te necesita!", 42f, DarkText, true, false);
            TMP_Text goScore = AddText(Place(NewUI("Puntaje", goWin), new Vector2(0.5f, 0.5f), new Vector2(0f, 168f), new Vector2(1000f, 70f)),
                "Puntaje: 0", 54f, DarkText, true, false);
            TMP_Text goRecord = AddText(Place(NewUI("Record", goWin), new Vector2(0.5f, 0.5f), new Vector2(0f, 102f), new Vector2(1000f, 56f)),
                "Récord: 0", 40f, DarkText, true, false);
            TMP_Text goNew = AddText(Place(NewUI("NuevoRecord", goWin), new Vector2(0.5f, 0.5f), new Vector2(0f, 45f), new Vector2(1000f, 56f)),
                "¡Nuevo récord!", 42f, Orange, true, true);
            goNew.gameObject.AddComponent<UIPopIn>();
            TMP_Text goFact = AddText(Place(NewUI("Dato", goWin), new Vector2(0.5f, 0.5f), new Vector2(0f, -100f), new Vector2(960f, 190f)),
                "Dato ODS 12", 32f, DarkText, false, false);
            CreateButton(goWin, "BotonReintentar", "REINTENTAR", orange, new Vector2(-260f, -320f), new Vector2(470f, 112f), gm.RetryGame, 42f);
            CreateButton(goWin, "BotonMenu", "MENÚ PRINCIPAL", blue, new Vector2(260f, -320f), new Vector2(470f, 112f), gm.GoToMainMenu, 40f);

            // ---------------- Botón de sonido (siempre visible, encima de todo) ----------------
            Button muteBtn = CreateIconButton(root, "BotonSonido", square, LoadSprite("UI/icon_sound_on"), new Vector2(1f, 1f), new Vector2(-62f, -62f), gm.ToggleMute);

            // ---------------- Referencias del UIManager ----------------
            ui.mainMenuPanel = menu.gameObject;
            ui.howToPlayPanel = howTo.gameObject;
            ui.hudPanel = hud.gameObject;
            ui.pausePanel = pause.gameObject;
            ui.levelCompletePanel = lc.gameObject;
            ui.victoryPanel = vic.gameObject;
            ui.gameOverPanel = go.gameObject;

            ui.scoreText = scoreText;
            ui.levelText = levelText;
            ui.progressText = progText;
            ui.progressFill = fill;
            ui.heartsContainer = hearts;
            ui.heartTemplate = heartImg;
            ui.heartFullSprite = LoadSprite("UI/heart_full");
            ui.heartEmptySprite = LoadSprite("UI/heart_empty");
            ui.pauseButton = pauseBtn.gameObject;

            ui.muteIcon = muteBtn.transform.Find("Icono").GetComponent<Image>();
            ui.soundOnSprite = LoadSprite("UI/icon_sound_on");
            ui.soundOffSprite = LoadSprite("UI/icon_sound_off");

            ui.menuRecordText = menuRecord;
            ui.bannerGroup = bannerGroup;
            ui.bannerTitle = bannerTitle;
            ui.bannerSubtitle = bannerSub;

            ui.levelCompleteTitle = lcTitle;
            ui.levelCompleteScoreText = lcScore;
            ui.levelCompleteLifeText = lcLife;
            ui.levelCompleteFactText = lcFact;

            ui.victoryScoreText = vicScore;
            ui.victoryRecordText = vicRecord;
            ui.victoryNewRecord = vicNew.gameObject;
            ui.victoryFactText = vicFact;

            ui.gameOverScoreText = goScore;
            ui.gameOverRecordText = goRecord;
            ui.gameOverNewRecord = goNew.gameObject;
            ui.gameOverFactText = goFact;

            ui.damageFlash = flash;

            // Estado inicial en el editor: solo el menú visible.
            hud.gameObject.SetActive(false);
            banner.gameObject.SetActive(false);
            howTo.gameObject.SetActive(false);
            pause.gameObject.SetActive(false);
            lc.gameObject.SetActive(false);
            vic.gameObject.SetActive(false);
            go.gameObject.SetActive(false);
            return ui;
        }

        private static void CreateHowToRow(RectTransform win, float y, string iconSprite, string text)
        {
            AddImage(Place(NewUI("Icono", win), new Vector2(0.5f, 0.5f), new Vector2(-610f, y), new Vector2(104f, 104f)),
                LoadSprite(iconSprite), Color.white, false, false);
            AddText(Place(NewUI("Texto", win), new Vector2(0.5f, 0.5f), new Vector2(70f, y), new Vector2(1200f, 120f)),
                text, 36f, DarkText, false, false, TextAlignmentOptions.Left);
        }

        // ==================================================================
        // Ayudantes de UI
        // ==================================================================

        private static RectTransform NewUI(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.layer = UiLayer;
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static RectTransform Stretch(RectTransform rt, float padding = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);
            return rt;
        }

        private static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        private static Image AddImage(RectTransform rt, Sprite sprite, Color color, bool sliced, bool raycastTarget)
        {
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycastTarget;
            if (sliced && sprite != null) img.type = Image.Type.Sliced;
            else if (sprite != null) img.preserveAspect = true;
            return img;
        }

        private static TMP_Text AddText(RectTransform rt, string text, float size, Color color, bool bold, bool outline,
                                        TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = bold ? boldFont : regularFont;
            if (outline && bold && boldOutlineMaterial != null) t.fontSharedMaterial = boldOutlineMaterial;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = alignment;
            t.raycastTarget = false;
            return t;
        }

        private static void ApplyFont(TextMeshPro tmp, bool bold, bool outline)
        {
            tmp.font = bold ? boldFont : regularFont;
            if (outline && bold && boldOutlineMaterial != null) tmp.fontSharedMaterial = boldOutlineMaterial;
        }

        private static RectTransform CreateOverlay(Transform parent, string name, float dim)
        {
            RectTransform rt = Stretch(NewUI(name, parent));
            Color c = DimColor;
            c.a = dim;
            AddImage(rt, null, c, false, true); // bloquea clics hacia el juego
            return rt;
        }

        private static RectTransform CreateWindow(RectTransform parent, Vector2 size)
        {
            RectTransform rt = Place(NewUI("Ventana", parent), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            AddImage(rt, LoadSprite("UI/ui_panel"), Color.white, true, true);
            rt.gameObject.AddComponent<UIPopIn>();
            return rt;
        }

        private static Button CreateButton(RectTransform parent, string name, string label, Sprite sprite, Vector2 position, Vector2 size,
                                           UnityAction action, float fontSize)
        {
            RectTransform rt = Place(NewUI(name, parent), new Vector2(0.5f, 0.5f), position, size);
            Image img = AddImage(rt, sprite, Color.white, true, true);
            Button b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            ColorBlock colors = b.colors;
            colors.highlightedColor = new Color(1f, 1f, 0.82f);
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f);
            colors.selectedColor = Color.white;
            b.colors = colors;
            RectTransform labelRt = Stretch(NewUI("Texto", rt));
            labelRt.offsetMin = new Vector2(10f, 14f); // compensa el borde inferior 3D del botón
            labelRt.offsetMax = new Vector2(-10f, -4f);
            AddText(labelRt, label, fontSize, Color.white, true, true);
            UnityEventTools.AddPersistentListener(b.onClick, action);
            return b;
        }

        private static Button CreateIconButton(Transform parent, string name, Sprite background, Sprite icon, Vector2 anchor, Vector2 position, UnityAction action)
        {
            RectTransform rt = Place(NewUI(name, parent), anchor, position, new Vector2(92f, 92f));
            Image img = AddImage(rt, background, Color.white, true, true);
            Button b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            RectTransform iconRt = Place(NewUI("Icono", rt), new Vector2(0.5f, 0.5f), new Vector2(0f, 5f), new Vector2(60f, 60f));
            AddImage(iconRt, icon, Color.white, false, false);
            UnityEventTools.AddPersistentListener(b.onClick, action);
            return b;
        }


        // ==================================================================
        // Ayudantes generales
        // ==================================================================

        private static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localScale,
                                       Material mat, bool keepCollider = false, bool castShadows = true)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            MeshRenderer r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (!keepCollider)
            {
                Collider c = go.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
            }
            return go;
        }

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform) SetLayerRecursive(child.gameObject, layer);
        }

        private static SpriteRenderer AddSprite(GameObject go, Sprite sprite, int order)
        {
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = spriteMaterial;
            sr.sortingOrder = order;
            return sr;
        }

        private static Sprite LoadSprite(string relativePath)
        {
            string path = SpritesRoot + "/" + relativePath + ".png";
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null) Debug.LogWarning("[EcoSorter3D] No se encontró el sprite " + path);
            return s;
        }

        private static Texture2D LoadTexture(string name)
        {
            string path = TexturesRoot + "/" + name + ".png";
            Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (t == null) Debug.LogWarning("[EcoSorter3D] No se encontró la textura " + path);
            return t;
        }

        private static AudioClip LoadClip(string relativePath)
        {
            string path = AudioRoot + "/" + relativePath + ".wav";
            AudioClip c = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (c == null) Debug.LogWarning("[EcoSorter3D] No se encontró el audio " + path);
            return c;
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            bool created;
            return LoadOrCreate<T>(path, out created);
        }

        private static T LoadOrCreate<T>(string path, out bool created) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            created = asset == null;
            if (created)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            string folder = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder);
        }

        private static void AddSceneToBuildSettings()
        {
            List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
