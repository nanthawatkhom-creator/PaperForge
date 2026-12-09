#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using PaperForge.Core;
using PaperForge.UI;
using PaperForge.Visuals;

namespace PaperForge.EditorTools
{
    /// <summary>
    /// 1-Click Unity 6 Setup Script!
    /// Menu: PAPERFORGE -> Build &amp; Setup Complete Game (1-Click)
    /// Automatically slices all 8 4-frame Animation Sprite Sheets (256x256), configures all static/UI sprites,
    /// sets itch.io-friendly WebGL PlayerSettings, builds the complete PaperForgeMain scene, and wires every reference!
    /// </summary>
    [InitializeOnLoad]
    public static class PaperForgeAutoSetup
    {
        private const string SetupVersionKey = "PaperForge_AutoSetup_v8_AuditPolish";

        static PaperForgeAutoSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if ((!File.Exists("Assets/Scenes/PaperForgeMain.unity") || !SessionState.GetBool(SetupVersionKey, false))
                    && !EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    SessionState.SetBool(SetupVersionKey, true);
                    BuildCompleteGame(showPopup: false);
                }
            };
        }

        [MenuItem("PAPERFORGE/Build & Setup Complete Game (1-Click)")]
        public static void BuildCompleteGameMenu() => BuildCompleteGame(showPopup: true);

        [MenuItem("PAPERFORGE/Build WebGL for itch.io")]
        public static void BuildWebGLForItch()
        {
            BuildCompleteGame(showPopup: false);

            string outputDir = "D:/PaperForge/WebGLBuild";
            if (Directory.Exists(outputDir))
                Directory.Delete(outputDir, true);
            Directory.CreateDirectory(outputDir);

            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            PlayerSettings.runInBackground = true;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/PaperForgeMain.unity" },
                locationPathName = outputDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            Debug.Log("[PAPERFORGE] Starting WebGL build to: " + outputDir);
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log("[PAPERFORGE] WebGL Build Result: " + report.summary.result + " | Errors: " + report.summary.totalErrors + " | Size: " + report.summary.totalSize + " bytes");

            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                throw new System.Exception("WebGL Build failed with " + report.summary.totalErrors + " error(s).");
            }
        }

        public static void BuildCompleteGame(bool showPopup = true)
        {
            Debug.Log("[PAPERFORGE] Starting 1-Click Complete Setup...");

            // 1. Import & Slice all 8 Animation Sheets (1024x256 -> 4 frames of 256x256)
            string[] animFiles = Directory.GetFiles("Assets/Art/Animations", "*.png", SearchOption.TopDirectoryOnly);
            foreach (string file in animFiles)
            {
                ConfigureAnimatedSheet(file.Replace("\\", "/"), 4, 256, 256);
            }

            // 2. Import all Static Objects, Environment, VFX & UI images as crisp uncompressed HD Sprites
            ConfigureFolderAsSingleSprites("Assets/Art/StaticObjects", 128f);
            ConfigureFolderAsSingleSprites("Assets/Art/VFX", 100f);
            ConfigureFolderAsSingleSprites("Assets/Art/UI", 100f);
            ConfigureFolderAsSingleSprites("Assets/Art/Environment", 100f);

            AssetDatabase.Refresh();

            // 3. Configure WebGL Settings for itch.io (zero decompression errors!)
            PlayerSettings.companyName = "PaperForgeStudio";
            PlayerSettings.productName = "PAPERFORGE";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            PlayerSettings.runInBackground = true;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;

            // 4. Create & Populate Main Playable Scene
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Main Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6.2f;
            cam.backgroundColor = new Color(0.95f, 0.92f, 0.85f, 1f);
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();
            camGo.AddComponent<CameraController2D>();

            // Global 2D Light (parked off-screen at Y=500 so Editor Gizmo never clutters center view!)
            var lightGo = new GameObject("Global Light 2D");
            lightGo.transform.position = new Vector3(0f, 500f, 0f);
            var globalLight = lightGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 1.0f;
            globalLight.color = Color.white;

            // Watercolor Sketchbook Arena Floor
            var bgGo = new GameObject("SketchbookArenaFloor");
            var bgSr = bgGo.AddComponent<SpriteRenderer>();
            bgSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Environment/bg_sketchbook_paper.jpg");
            bgSr.sortingOrder = -20;
            if (bgSr.sprite != null)
            {
                // Make the sketchbook paper large enough to always fill the entire 16:9 camera view
                float targetW = 35.0f;
                float scale = targetW / Mathf.Max(0.1f, bgSr.sprite.bounds.size.x);
                bgGo.transform.localScale = new Vector3(scale, scale, 1f);
            }

            // EventSystem with Unity 6 New Input System UI Module (parked off-screen so Gizmo stays hidden)
            var evGo = new GameObject("EventSystem");
            evGo.transform.position = new Vector3(0f, 500f, 0f);
            evGo.AddComponent<EventSystem>();
            evGo.AddComponent<InputSystemUIInputModule>();

            // UI Canvas
            var uiGo = new GameObject("PaperForgeUI_Canvas");
            var uiMgr = uiGo.AddComponent<PaperForgeUIManager>();

            // GameManager + AssetLibrary
            var gmGo = new GameObject("PaperForgeGameManager");
            gmGo.transform.position = new Vector3(0f, 500f, 0f);
            var assets = gmGo.AddComponent<AssetLibrary>();
            PopulateAssetLibrary(assets);

            var gm = gmGo.AddComponent<PaperForgeGameManager>();
            gm.Assets = assets;
            gm.UI = uiMgr;

            // Save Scene & Register in Build Settings
            Directory.CreateDirectory("Assets/Scenes");
            string scenePath = "Assets/Scenes/PaperForgeMain.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };

            AssetDatabase.SaveAssets();
            Debug.Log("[PAPERFORGE] SETUP COMPLETE! Press the PLAY button in Unity to play PAPERFORGE immediately!");
            if (showPopup)
            {
                EditorUtility.DisplayDialog(
                    "PAPERFORGE Ready!",
                    "Setup complete!\n\n- 8 Animation Sprite Sheets sliced (4 frames x 256x256)\n- All Static/UI sprites imported\n- WebGL Decompression Fallback enabled for itch.io\n- PaperForgeMain scene saved & added to Build Settings\n\nPress PLAY now to test the game!",
                    "Awesome!");
            }
        }

        private static void ConfigureAnimatedSheet(string assetPath, int frameCount, int cellW, int cellH)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 128f;
            importer.maxTextureSize = 4096;
            importer.filterMode = FilterMode.Bilinear;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            dataProvider.InitSpriteEditorDataProvider();

            var rects = new List<SpriteRect>();
            string baseName = Path.GetFileNameWithoutExtension(assetPath);
            for (int i = 0; i < frameCount; i++)
            {
                rects.Add(new SpriteRect
                {
                    name = $"{baseName}_{i}",
                    rect = new Rect(i * cellW, 0, cellW, cellH),
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                    spriteID = GUID.Generate()
                });
            }

            dataProvider.SetSpriteRects(rects.ToArray());
            dataProvider.Apply();
            importer.SaveAndReimport();
        }

        private static void ConfigureFolderAsSingleSprites(string folder, float ppu)
        {
            if (!Directory.Exists(folder)) return;
            var files = Directory.GetFiles(folder, "*.*", SearchOption.TopDirectoryOnly)
                .Where(f => f.EndsWith(".png") || f.EndsWith(".jpg"));

            foreach (string file in files)
            {
                string path = file.Replace("\\", "/");
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = ppu;
                importer.maxTextureSize = 4096;
                importer.filterMode = FilterMode.Bilinear;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;

                // Crisp 9-Slice borders for torn paper panels & sticker slots so stretching never blurs!
                if (path.EndsWith("ui_torn_paper_panel.png"))
                {
                    importer.spriteBorder = new Vector4(38, 38, 38, 38);
                }
                else if (path.EndsWith("ui_sticker_slot.png"))
                {
                    importer.spriteBorder = new Vector4(22, 22, 22, 22);
                }

                importer.SaveAndReimport();
            }
        }

        private static Sprite[] LoadSlicedFrames(string assetPath)
        {
            return AssetDatabase.LoadAllAssetsAtPath(assetPath)
                .OfType<Sprite>()
                .OrderBy(s => s.name)
                .ToArray();
        }

        private static void PopulateAssetLibrary(AssetLibrary lib)
        {
            lib.heroAnimFrames = LoadSlicedFrames("Assets/Art/Animations/anim_hero_sketcher_4f.png");
            lib.craneAnimFrames = LoadSlicedFrames("Assets/Art/Animations/anim_proj_origami_crane_4f.png");
            lib.spiderAnimFrames = LoadSlicedFrames("Assets/Art/Animations/anim_enemy_spider_4f.png");
            lib.spitterAnimFrames = LoadSlicedFrames("Assets/Art/Animations/anim_enemy_spitter_4f.png");
            lib.staplerAnimFrames = LoadSlicedFrames("Assets/Art/Animations/anim_enemy_stapler_4f.png");
            lib.bossEraserAnimFrames = LoadSlicedFrames("Assets/Art/Animations/anim_boss_eraser_4f.png");
            lib.inkExplosionAnimFrames = LoadSlicedFrames("Assets/Art/Animations/anim_vfx_ink_explosion_4f.png");
            lib.waxSealAnimFrames = LoadSlicedFrames("Assets/Art/Animations/anim_obj_wax_seal_4f.png");

            lib.pushpinSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/StaticObjects/proj_pushpin_dart.png");
            lib.scissorSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/StaticObjects/proj_scissor_slash.png");
            lib.inkBombSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/StaticObjects/proj_ink_bomb.png");
            lib.doubleStampSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/StaticObjects/sticker_double_stamp.png");
            lib.enemyInkDropSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/proj_enemy_ink_drop.png");

            lib.gluePuddleSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/StaticObjects/obs_glue_puddle.png");
            lib.rulerBarrierSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/StaticObjects/obs_ruler_barrier.png");
            lib.tornPaperRiftSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/StaticObjects/obs_torn_paper_rift.png");
            lib.origamiStarSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/StaticObjects/pickup_origami_star.png");
            lib.waxSealStaticSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/StaticObjects/obj_golden_wax_seal.png");

            lib.sketchbookFloorSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Environment/bg_sketchbook_paper.jpg");
            lib.tornPaperPanelSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_torn_paper_panel.png");
            lib.stickerSlotSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_sticker_slot.png");
            lib.paperclipPointerSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_paperclip_pointer.png");
            lib.heartFullSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_heart_full.png");
            lib.heartEmptySprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_heart_empty.png");
            lib.heroPortraitSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/StaticObjects/hero_sketcher_idle.png");
            lib.bossPortraitSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/StaticObjects/boss_great_eraser.png");

            lib.parchmentBoardSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_parchment_board.png");
            lib.logoPaperforgeSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_logo_paperforge.png");
            lib.btnCrimsonSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_btn_crimson.png");
            lib.btnGoldSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_btn_gold.png");
            lib.ribbonTealSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_ribbon_teal.png");
            lib.cardNotchedSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_card_notched.png");
            lib.kraftTapeSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_kraft_tape.png");
            lib.comboArrowSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_combo_arrow.png");

            lib.sealAuraRingSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/vfx_seal_aura_ring.png");
            lib.heroFootRingSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/vfx_hero_foot_ring.png");
            lib.groundShadowSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/VFX/vfx_ground_shadow.png");
            lib.hudProfileCardSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_hud_profile_card.png");
            lib.topGoalBannerSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_top_goal_banner.png");
            lib.stickerDockSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_sticker_dock.png");
            lib.btnDashCircleSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_btn_dash_circle.png");
            lib.darkPillBadgeSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_dark_pill_badge.png");
            lib.btnPauseIconSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_btn_pause_icon.png");
            lib.iconWarningSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_icon_warning.png");
            lib.iconClockSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_icon_clock.png");
            lib.heroCloseupPortraitSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_hero_portrait_closeup.png");
            lib.circleMaskSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_circle_mask.png");
            lib.btnDashBaseSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_btn_dash_base.png");
            lib.btnDashRingFillSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_btn_dash_ring_fill.png");
            lib.joystickBgSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_joystick_bg.png");
            lib.joystickKnobSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_joystick_knob.png");
            lib.btnSoundOnSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_btn_sound_on.png");
            lib.btnSoundOffSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_btn_sound_off.png");
            lib.btnOopGearSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_btn_oop_icon.png");
            lib.wrapComboBadgeSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/ui_wrap_combo_badge.png");

            lib.storybookFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/StorybookSerif.ttf");
            lib.storybookBoldFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/StorybookSerifBold.ttf");
        }
    }
}
#endif
