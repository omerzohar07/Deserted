// Deserted/Editor/DesertedSetup.cs
// ONE CLICK SETUP — Menu: Deserted ► Setup Test Scene  (Ctrl+Shift+D)

using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using Deserted.Core;
using Deserted.Combat;
using Deserted.UI;
using Deserted.Juice;

namespace Deserted.Editor
{
    public static class DesertedSetup
    {
        private const string CowboySpritePath  = "Assets/Data/Sprites/Cowboy.png";
        private const string ZombieSpritePath  = "Assets/Data/Sprites/Zombie.png";
        private const string GunPistolPath        = "Assets/Data/Sprites/GunPistol.png";
        private const string GunShotgunPath       = "Assets/Data/Sprites/GunShotgun.png";
        private const string GunSMGPath           = "Assets/Data/Sprites/GunSMG.png";
        private const string GunSniperPath        = "Assets/Data/Sprites/GunSniper.png";
        private const string HealthPickupSpritePath = "Assets/Data/Sprites/HealthPickup.png";
        private const string LogoSpritePath          = "Assets/Data/Sprites/DesertedLogo.png";

        private static int _enemyLayer  = 6;
        private static int _bulletLayer = 7;

        [MenuItem("Deserted/Setup Test Scene %#d")]
        public static void SetupTestScene()
        {
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Deserted", "Stop Play mode first.", "OK");
                return;
            }

            Progress("Creating folders",    0.05f); EnsureFolders();
            Progress("Painting sprites",    0.12f);
            var cowboy     = CreateCowboySprite();
            var zombie     = CreateZombieSprite();
            var gunSprites = CreateGunSprites();
            Progress("Setting up layers",   0.20f); SetupLayers(); AssetDatabase.Refresh();
            Progress("EnemyData",           0.28f); var enemyData    = CreateOrLoadEnemyData();
            Progress("Bullet prefab",       0.36f); var bulletPrefab = CreateOrLoadBulletPrefab();
            AssetDatabase.Refresh(); // force Unity to register the new prefab GUID before referencing it
            Progress("WeaponData",          0.44f); var weaponData   = CreateOrLoadWeaponData(bulletPrefab, gunSprites[0]);
            Progress("Shop weapons",        0.50f); var shopWeapons  = CreateShopWeapons(bulletPrefab, gunSprites);
            Progress("Zombie prefab",       0.56f); var zombiePrefab    = CreateZombiePrefab(zombie, enemyData);
            Progress("Health pickup",       0.60f); var healthPickup    = CreateHealthPickupPrefab();
            Progress("DamageNumber prefab", 0.64f); var dmgNumPrefab    = CreateDamageNumberPrefab();
            Progress("Upgrade assets",        0.72f); var upgradePool = CreateUpgradeAssets();
            Progress("Building game scene",  0.76f);
            AssetDatabase.SaveAssets();
            BuildScene(cowboy, weaponData, shopWeapons, zombiePrefab, enemyData, dmgNumPrefab, healthPickup, upgradePool);

            Progress("Building main menu",   0.90f);
            BuildMainMenuScene();

            // Register both scenes in build settings (MainMenu = 0, TestScene = 1)
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity",  true),
                new EditorBuildSettingsScene("Assets/Scenes/TestScene.unity", true),
            };

            EditorUtility.ClearProgressBar();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog("Deserted — Ready!",
                "Main menu created!\n\nPHONE → on-screen joystick & buttons\nPC → WASD + mouse\n\nHit Play to start from the menu!",
                "Let's ride!");
        }

        private static void Progress(string msg, float t) =>
            EditorUtility.DisplayProgressBar("Deserted Setup", msg, t);

        // ═══ FOLDERS ══════════════════════════════════════════════════════
        private static void EnsureFolders()
        {
            MakeFolder("Assets", "Data");
            MakeFolder("Assets", "Prefabs");
            MakeFolder("Assets", "Scenes");
            MakeFolder("Assets/Data", "Sprites");
            MakeFolder("Assets/Data", "Upgrades");
        }

        private static void MakeFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{child}"))
                AssetDatabase.CreateFolder(parent, child);
        }

        // ═══ PIXEL ART ════════════════════════════════════════════════════
        private static Sprite CreateCowboySprite()
        {
            // If the user placed a custom sprite, re-import with correct settings and keep it
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(CowboySpritePath);
            if (existing != null)
            {
                ReimportAsPixelArt(CowboySpritePath);
                return AssetDatabase.LoadAssetAtPath<Sprite>(CowboySpritePath);
            }

            const int S = 32;
            var p = Clear(S);
            var hatBrim  = C(0.82f, 0.71f, 0.55f);
            var hatCrown = C(0.30f, 0.16f, 0.06f);
            var hatBand  = C(0.15f, 0.08f, 0.02f);
            var skin     = C(0.99f, 0.80f, 0.67f);
            var shirt    = C(0.60f, 0.15f, 0.10f);
            var jeans    = C(0.22f, 0.32f, 0.55f);
            var boot     = C(0.25f, 0.14f, 0.05f);
            var star     = C(1.00f, 0.85f, 0.00f);

            Rect(p,S, 10,1, 13,5, boot); Rect(p,S, 18,1, 21,5, boot);
            Rect(p,S, 11,4, 14,10, jeans); Rect(p,S, 17,4, 20,10, jeans);
            Ellipse(p,S, 16,12, 6,7, shirt);
            Dot(p,S,16,14,star); Dot(p,S,15,13,star); Dot(p,S,16,13,star);
            Dot(p,S,17,13,star); Dot(p,S,16,12,star);
            Ellipse(p,S, 16,18, 5,5, skin);
            Ellipse(p,S, 16,22, 13,4, hatBrim);
            Ellipse(p,S, 16,23,  8,1, hatBand);
            Ellipse(p,S, 16,27,  7,6, hatCrown);
            return SaveSprite(p, S, CowboySpritePath);
        }

        private static Sprite CreateZombieSprite()
        {
            // If the user placed a custom sprite, keep it
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(ZombieSpritePath);
            if (existing != null)
            {
                ReimportAsPixelArt(ZombieSpritePath);
                return AssetDatabase.LoadAssetAtPath<Sprite>(ZombieSpritePath);
            }

            const int S = 32;
            var p = Clear(S);
            var bodyGreen = C(0.18f, 0.52f, 0.18f);
            var headGreen = C(0.28f, 0.68f, 0.24f);
            var armGreen  = C(0.22f, 0.58f, 0.20f);
            var clothes   = C(0.18f, 0.18f, 0.16f);
            var eyeRed    = C(0.95f, 0.08f, 0.08f);
            var blood     = C(0.55f, 0.04f, 0.04f);
            var mouth     = C(0.08f, 0.04f, 0.04f);

            Rect(p,S,  1,13, 10,17, armGreen); Rect(p,S, 21,13, 30,17, armGreen);
            Ellipse(p,S,  5,15, 4,4, headGreen); Ellipse(p,S, 27,15, 4,4, headGreen);
            Ellipse(p,S, 16,12, 8,10, clothes);
            Ellipse(p,S, 16,12, 7, 9, bodyGreen);
            Dot(p,S,14,16,blood); Dot(p,S,18,17,blood);
            Dot(p,S,13,11,blood); Dot(p,S,20,13,blood);
            Ellipse(p,S, 16,23, 6,6, headGreen);
            Ellipse(p,S, 13,24, 2,2, eyeRed); Ellipse(p,S, 19,24, 2,2, eyeRed);
            Rect(p,S, 13,21, 19,21, mouth);
            Dot(p,S,13,20,mouth); Dot(p,S,19,20,mouth);
            Dot(p,S,15,20,mouth); Dot(p,S,17,20,mouth);
            return SaveSprite(p, S, ZombieSpritePath);
        }

        // ─── Gun Sprites ──────────────────────────────────────────────────
        // All guns are designed facing right (barrel → right edge).
        // WeaponVisual rotates them at runtime to match AimDirection.

        private static Sprite[] CreateGunSprites() => new[]
        {
            CreatePistolSprite(),
            CreateShotgunSprite(),
            CreateSMGSprite(),
            CreateSniperSprite(),
        };

        private static Sprite CreatePistolSprite()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(GunPistolPath);
            if (existing != null) return existing;

            const int W = 20, H = 10;
            var p      = ClearNS(W, H);
            var grip   = C(0.40f, 0.22f, 0.08f); // brown
            var slide  = C(0.22f, 0.22f, 0.24f); // very dark gray
            var barrel = C(0.55f, 0.55f, 0.60f); // medium gray
            var gold   = C(0.80f, 0.65f, 0.10f); // gold trim

            RectNS(p, W, H,  1, 0,  4, 5, grip);   // grip
            RectNS(p, W, H,  1, 4,  8, 7, slide);  // body/frame
            RectNS(p, W, H,  2, 7,  9, 9, slide);  // slide top
            RectNS(p, W, H,  7, 3, 19, 6, barrel); // barrel
            RectNS(p, W, H,  3, 7,  8, 8, gold);   // slide gold stripe
            DotNS (p, W, H,  5, 2, slide);          // trigger guard
            DotNS (p, W, H,  5, 3, slide);

            return SaveSpriteNS(p, W, H, GunPistolPath);
        }

        private static Sprite CreateShotgunSprite()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(GunShotgunPath);
            if (existing != null) return existing;

            const int W = 24, H = 10;
            var p    = ClearNS(W, H);
            var wood = C(0.55f, 0.32f, 0.10f); // wood brown
            var dark = C(0.20f, 0.20f, 0.22f); // dark metal
            var lite = C(0.45f, 0.45f, 0.50f); // lighter metal

            RectNS(p, W, H,  0, 2,  6, 8, wood);  // stock
            RectNS(p, W, H,  5, 2,  9, 8, dark);  // receiver
            RectNS(p, W, H,  8, 6, 23, 8, dark);  // top barrel
            RectNS(p, W, H,  8, 2, 23, 4, dark);  // bottom barrel
            // highlight lines on barrels
            RectNS(p, W, H, 10, 7, 22, 7, lite);
            RectNS(p, W, H, 10, 3, 22, 3, lite);

            return SaveSpriteNS(p, W, H, GunShotgunPath);
        }

        private static Sprite CreateSMGSprite()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(GunSMGPath);
            if (existing != null) return existing;

            const int W = 20, H = 12;
            var p    = ClearNS(W, H);
            var dark = C(0.18f, 0.18f, 0.20f); // body
            var rail = C(0.12f, 0.12f, 0.14f); // top rail (darker)
            var lite = C(0.50f, 0.50f, 0.55f); // barrel
            var grip = C(0.25f, 0.14f, 0.06f); // pistol grip

            RectNS(p, W, H,  0, 4, 12, 9, dark);  // body
            RectNS(p, W, H,  0, 9, 12,10, rail);  // top rail
            RectNS(p, W, H, 11, 5, 19, 7, lite);  // barrel
            RectNS(p, W, H,  4, 0,  7, 4, dark);  // magazine
            RectNS(p, W, H,  3, 3,  5, 5, grip);  // pistol grip
            // charging handle nub
            DotNS (p, W, H,  1, 9, lite);
            DotNS (p, W, H,  1,10, lite);

            return SaveSpriteNS(p, W, H, GunSMGPath);
        }

        private static Sprite CreateSniperSprite()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(GunSniperPath);
            if (existing != null) return existing;

            const int W = 28, H = 8;
            var p     = ClearNS(W, H);
            var wood  = C(0.52f, 0.30f, 0.10f); // wood stock
            var dark  = C(0.18f, 0.18f, 0.20f); // body
            var metal = C(0.60f, 0.62f, 0.65f); // barrel
            var scope = C(0.08f, 0.08f, 0.10f); // scope black

            RectNS(p, W, H,  0, 1,  6, 6, wood);  // stock
            RectNS(p, W, H,  5, 2, 11, 6, dark);  // receiver
            RectNS(p, W, H, 10, 3, 27, 5, metal); // long barrel
            RectNS(p, W, H, 12, 5, 19, 7, scope); // scope on top
            // scope lens glints
            DotNS (p, W, H, 13, 6, metal);
            DotNS (p, W, H, 18, 6, metal);

            return SaveSpriteNS(p, W, H, GunSniperPath);
        }

        // Non-square pixel helpers
        private static Color[] ClearNS(int w, int h)
        {
            var p = new Color[w * h];
            for (int i = 0; i < p.Length; i++) p[i] = Color.clear;
            return p;
        }

        private static void RectNS(Color[] p, int w, int h, int x0, int y0, int x1, int y1, Color c)
        {
            for (int y = Mathf.Max(0, y0); y <= Mathf.Min(h - 1, y1); y++)
            for (int x = Mathf.Max(0, x0); x <= Mathf.Min(w - 1, x1); x++)
                p[y * w + x] = c;
        }

        private static void DotNS(Color[] p, int w, int h, int x, int y, Color c)
        {
            if (x >= 0 && x < w && y >= 0 && y < h) p[y * w + x] = c;
        }

        private static Sprite SaveSpriteNS(Color[] pixels, int w, int h, string path)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels(pixels); tex.Apply();
            var abs = Application.dataPath + path.Substring("Assets".Length);
            Directory.CreateDirectory(Path.GetDirectoryName(abs)!);
            File.WriteAllBytes(abs, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType        = TextureImporterType.Sprite;
                imp.spriteImportMode   = SpriteImportMode.Single;
                imp.filterMode         = FilterMode.Point;
                imp.mipmapEnabled      = false;
                imp.spritePixelsPerUnit = 32;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Color[] Clear(int s)
        {
            var p = new Color[s * s];
            for (int i = 0; i < p.Length; i++) p[i] = Color.clear;
            return p;
        }
        private static Color C(float r, float g, float b) => new Color(r, g, b, 1f);
        private static void Ellipse(Color[] p, int s, int cx, int cy, int rx, int ry, Color c)
        {
            for (int y = Mathf.Max(0,cy-ry); y <= Mathf.Min(s-1,cy+ry); y++)
            for (int x = Mathf.Max(0,cx-rx); x <= Mathf.Min(s-1,cx+rx); x++)
            {
                float dx = (x-cx)/(float)rx, dy = (y-cy)/(float)ry;
                if (dx*dx+dy*dy <= 1f) p[y*s+x] = c;
            }
        }
        private static void Rect(Color[] p, int s, int x0, int y0, int x1, int y1, Color c)
        {
            for (int y=Mathf.Max(0,y0); y<=Mathf.Min(s-1,y1); y++)
            for (int x=Mathf.Max(0,x0); x<=Mathf.Min(s-1,x1); x++)
                p[y*s+x] = c;
        }
        private static void Dot(Color[] p, int s, int x, int y, Color c)
        {
            if (x>=0&&x<s&&y>=0&&y<s) p[y*s+x] = c;
        }
        private static Sprite SaveSprite(Color[] pixels, int size, string path)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels(pixels); tex.Apply();
            var abs = Application.dataPath + path.Substring("Assets".Length);
            Directory.CreateDirectory(Path.GetDirectoryName(abs)!);
            File.WriteAllBytes(abs, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType        = TextureImporterType.Sprite;
                imp.spriteImportMode   = SpriteImportMode.Single;
                imp.filterMode         = FilterMode.Point;
                imp.mipmapEnabled      = false;
                imp.spritePixelsPerUnit = 32;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ═══ LAYERS ═══════════════════════════════════════════════════════
        private static void SetupLayers()
        {
            var tm  = new SerializedObject(
                AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var lay = tm.FindProperty("layers");
            _enemyLayer  = FindOrCreateLayer(lay, "Enemy",  6);
            _bulletLayer = FindOrCreateLayer(lay, "Bullet", 7);
            tm.ApplyModifiedProperties();
        }

        private static int FindOrCreateLayer(SerializedProperty layers, string name, int preferred)
        {
            for (int i = 0; i < layers.arraySize; i++)
                if (layers.GetArrayElementAtIndex(i).stringValue == name) return i;
            if (preferred < layers.arraySize)
            {
                var s = layers.GetArrayElementAtIndex(preferred);
                if (string.IsNullOrEmpty(s.stringValue)) { s.stringValue = name; return preferred; }
            }
            for (int i = 6; i < layers.arraySize; i++)
            {
                var s = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(s.stringValue)) { s.stringValue = name; return i; }
            }
            Debug.LogError($"[Deserted] No free layer slot for '{name}'.");
            return preferred;
        }

        // ═══ SCRIPTABLE OBJECTS ═══════════════════════════════════════════
        private static EnemyData CreateOrLoadEnemyData()
        {
            const string path = "Assets/Data/BasicZombie.asset";
            // Always recreate so stat changes apply immediately
            if (AssetDatabase.LoadAssetAtPath<EnemyData>(path) != null)
                AssetDatabase.DeleteAsset(path);

            var d = ScriptableObject.CreateInstance<EnemyData>();
            d.maxHealth          = 30f;
            d.moveSpeed          = 2.5f;
            d.contactDamage      = 10f;
            d.attackCooldown     = 0.5f;
            d.attackRange        = 2.0f;  // generous range — center-to-center at contact is ~1.0
            d.separationRadius   = 1.5f;
            d.knockbackResistance = 0.3f;
            d.gemValue           = 2;
            d.xpValue            = 8;
            d.volume             = 0.7f;
            AssetDatabase.CreateAsset(d, path);
            return d;
        }

        private static Sprite CreateBulletSprite()
        {
            const string path = "Assets/Data/Sprites/BulletCircle.png";
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null) return existing;

            const int S = 16;
            var p = Clear(S);
            // Filled circle with bright glow center
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = (x - S / 2f + 0.5f) / (S / 2f);
                float dy = (y - S / 2f + 0.5f) / (S / 2f);
                float d  = dx * dx + dy * dy;
                if (d <= 1f)
                    p[y * S + x] = Color.Lerp(Color.white, new Color(1f, 0.8f, 0f), d);
            }
            return SaveSprite(p, S, path);
        }

        private static GameObject CreateOrLoadBulletPrefab()
        {
            const string path = "Assets/Prefabs/Bullet.prefab";
            // Always recreate so sprite and layer changes apply
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
                AssetDatabase.DeleteAsset(path);

            var bulletSprite = CreateBulletSprite();

            var go = new GameObject("Bullet"); go.layer = _bulletLayer;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = bulletSprite;
            sr.color  = new Color(1f, 0.92f, 0.15f);
            go.transform.localScale = new Vector3(0.35f, 0.35f, 1f);
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true; col.radius = 0.5f;
            go.AddComponent<Bullet>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static WeaponData CreateOrLoadWeaponData(GameObject bulletPrefab, Sprite sprite)
        {
            const string path = "Assets/Data/SixShooter.asset";
            // Always recreate — bullet prefab gets a new GUID each run, stale refs cause MissingReferenceException
            if (AssetDatabase.LoadAssetAtPath<WeaponData>(path) != null)
                AssetDatabase.DeleteAsset(path);
            var d = ScriptableObject.CreateInstance<WeaponData>();
            d.weaponName="Six-Shooter"; d.fireRate=3f; d.damage=15f;
            d.bulletSpeed=14f; d.detectionRange=8f; d.spread=3f;
            d.screenShakeIntensity=0.08f; d.hitStopDuration=0.04f;
            d.hapticOnHit=true; d.volume=0.8f; d.bulletPrefab=bulletPrefab;
            d.weaponSprite = sprite;
            AssetDatabase.CreateAsset(d, path);
            return d;
        }

        private static WeaponData[] CreateShopWeapons(GameObject bulletPrefab, Sprite[] gunSprites)
        {
            return new[]
            {
                CreateShopWeapon(bulletPrefab, "Shotgun",      "Assets/Data/Shotgun.asset",
                    fireRate:1.5f, damage:8f,  speed:10f, range:8f,  spread:14f, count:5, pierce:0,
                    sprite: gunSprites.Length > 1 ? gunSprites[1] : null),
                CreateShopWeapon(bulletPrefab, "SMG",          "Assets/Data/SMG.asset",
                    fireRate:8f,   damage:5f,  speed:18f, range:9f,  spread:4f,  count:1, pierce:0,
                    sprite: gunSprites.Length > 2 ? gunSprites[2] : null),
                CreateShopWeapon(bulletPrefab, "Sniper Rifle", "Assets/Data/Sniper.asset",
                    fireRate:0.8f, damage:50f, speed:25f, range:12f, spread:0f,  count:1, pierce:2,
                    sprite: gunSprites.Length > 3 ? gunSprites[3] : null),
            };
        }

        private static WeaponData CreateShopWeapon(GameObject bulletPrefab, string name, string path,
            float fireRate, float damage, float speed, float range, float spread, int count, int pierce,
            Sprite sprite = null)
        {
            // Always recreate so bulletPrefab GUID stays in sync
            if (AssetDatabase.LoadAssetAtPath<WeaponData>(path) != null)
                AssetDatabase.DeleteAsset(path);

            var d = ScriptableObject.CreateInstance<WeaponData>();
            d.weaponName           = name;
            d.fireRate             = fireRate;
            d.damage               = damage;
            d.bulletSpeed          = speed;
            d.detectionRange       = range;
            d.spread               = spread;
            d.projectileCount      = count;
            d.pierceCount          = pierce;
            d.screenShakeIntensity = 0.06f;
            d.hitStopDuration      = 0.04f;
            d.hapticOnHit          = true;
            d.volume               = 0.7f;
            d.bulletPrefab         = bulletPrefab;
            d.weaponSprite         = sprite;
            AssetDatabase.CreateAsset(d, path);
            return d;
        }

        // ═══ PREFABS ══════════════════════════════════════════════════════
        private static GameObject CreateHealthPickupPrefab()
        {
            const string path = "Assets/Prefabs/HealthPickup.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
                AssetDatabase.DeleteAsset(path);

            // Red cross sprite
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(HealthPickupSpritePath);
            if (existing == null)
            {
                const int S = 16;
                var p   = Clear(S);
                var red  = C(0.95f, 0.12f, 0.12f);
                var lite = C(1.00f, 0.55f, 0.55f);
                Rect(p, S, 5,  2, 10, 13, red);  // vertical bar
                Rect(p, S, 2,  5, 13, 10, red);  // horizontal bar
                Rect(p, S, 6,  6,  9,  9, lite); // bright center
                existing = SaveSprite(p, S, HealthPickupSpritePath);
            }

            var go = new GameObject("HealthPickup");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = existing;
            go.transform.localScale = new Vector3(0.8f, 0.8f, 1f);
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true; col.radius = 0.5f;
            go.AddComponent<HealthPickup>();

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateZombiePrefab(Sprite zombieSprite, EnemyData enemyData)
        {
            const string path = "Assets/Prefabs/Zombie.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
                AssetDatabase.DeleteAsset(path);

            var go = new GameObject("Zombie"); go.layer = _enemyLayer;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = zombieSprite;
            go.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
            var col = go.AddComponent<CapsuleCollider2D>(); col.size = new Vector2(0.7f, 0.8f);
            var rb  = go.AddComponent<Rigidbody2D>();
            rb.gravityScale=0f; rb.freezeRotation=true; rb.drag=3f;
            go.AddComponent<Health>();
            var ai = go.AddComponent<ZombieAI>();
            var so = new SerializedObject(ai);
            so.FindProperty("data").objectReferenceValue = enemyData;
            so.FindProperty("zombieLayer").intValue      = 1 << _enemyLayer;
            so.ApplyModifiedProperties();
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateDamageNumberPrefab()
        {
            const string path = "Assets/Prefabs/DamageNumber.prefab";
            var ex = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (ex != null) return ex;

            var go  = new GameObject("DamageNumber");
            var tm  = go.AddComponent<TextMesh>();
            tm.text      = "0";
            tm.fontSize  = 20;
            tm.color     = new Color(1f, 0.9f, 0.1f);
            tm.anchor    = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;

            // Scale down so it fits world units
            go.transform.localScale = new Vector3(0.15f, 0.15f, 0.15f);

            go.AddComponent<DamageNumber>();

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        // ═══ SCENE ════════════════════════════════════════════════════════
        private static void BuildScene(Sprite cowboy, WeaponData weaponData, WeaponData[] shopWeapons,
            GameObject zombiePrefab, EnemyData enemyData, GameObject dmgNumPrefab, GameObject healthPickupPrefab,
            UpgradeDefinition[] upgradePool)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateEventSystem();
            CreateGround();
            var player     = CreatePlayer(cowboy, weaponData);
            var camFollow  = CreateCamera(player.transform);
            var hud        = CreateHUD(upgradePool);
            CreateMobileControls(hud, player);
            CreateShopUI(hud, player, shopWeapons);
            CreateGameManager();
            CreateJuiceManager(camFollow, dmgNumPrefab);
            CreateWaveSpawner(zombiePrefab, enemyData, healthPickupPrefab);

            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/TestScene.unity");
        }

        private static void BuildMainMenuScene()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateEventSystem();

            // Canvas
            var canvasGo = new GameObject("Canvas");
            var canvas   = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight  = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // Dark background
            var bg = new GameObject("Background");
            bg.transform.SetParent(canvasGo.transform, false);
            StretchRect(bg.AddComponent<RectTransform>());
            bg.AddComponent<Image>().color = new Color(0.05f, 0.04f, 0.02f);

            // Logo image — imported from DesertedLogo.png (pixel art, preserve aspect)
            var logoSprite = ImportLogoSprite();
            if (logoSprite != null)
            {
                var logoGo = new GameObject("Logo");
                logoGo.transform.SetParent(canvasGo.transform, false);
                var logoRect = logoGo.AddComponent<RectTransform>();
                logoRect.anchorMin = new Vector2(0.01f, 0.60f);
                logoRect.anchorMax = new Vector2(0.99f, 0.87f);
                logoRect.offsetMin = logoRect.offsetMax = Vector2.zero;
                var logoImg = logoGo.AddComponent<Image>();
                logoImg.sprite          = logoSprite;
                logoImg.preserveAspect  = true;
                logoImg.color           = Color.white;
            }
            else
            {
                // Fallback text if logo file hasn't been placed yet
                MakeTextChild(canvasGo, "Title", "DESERTED",
                    new Vector2(0.05f, 0.66f), new Vector2(0.95f, 0.82f),
                    140, new Color(0.95f, 0.20f, 0.10f));
            }

            // Subtitle
            MakeTextChild(canvasGo, "Subtitle", "Choose your control mode",
                new Vector2(0.05f, 0.57f), new Vector2(0.95f, 0.65f),
                52, new Color(0.80f, 0.80f, 0.80f));

            // PHONE button (blue, left)
            var phoneBtn = MakeButton(canvasGo, "PhoneButton", "PHONE",
                new Vector2(0.07f, 0.40f), new Vector2(0.46f, 0.54f),
                new Color(0.10f, 0.40f, 0.82f));

            // PC button (green, right)
            var pcBtn = MakeButton(canvasGo, "PCButton", "PC",
                new Vector2(0.54f, 0.40f), new Vector2(0.93f, 0.54f),
                new Color(0.10f, 0.65f, 0.22f));

            // Hint text
            MakeTextChild(canvasGo, "Hint",
                "PHONE — on-screen joystick & buttons\nPC — WASD + mouse to aim & shoot",
                new Vector2(0.05f, 0.30f), new Vector2(0.95f, 0.40f),
                36, new Color(0.55f, 0.55f, 0.55f));

            // MainMenuManager wires button callbacks
            var mmGo = new GameObject("MainMenuManager");
            var mm   = mmGo.AddComponent<MainMenuManager>();

            UnityEditor.Events.UnityEventTools.AddPersistentListener(phoneBtn.onClick, mm.SelectPhone);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(pcBtn.onClick,    mm.SelectPC);

            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/MainMenu.unity");
        }

        private static void CreateGround()
        {
            var go = new GameObject("Ground");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.color = new Color(0.38f, 0.29f, 0.14f);
            sr.sortingOrder = -10;
            go.transform.localScale = new Vector3(80f, 80f, 1f);
            var tex = new Texture2D(1,1); tex.SetPixel(0,0,Color.white); tex.Apply();
            sr.sprite = Sprite.Create(tex, new Rect(0,0,1,1), Vector2.one*0.5f, 1f);
        }

        private static GameObject CreatePlayer(Sprite cowboy, WeaponData weaponData)
        {
            var go = new GameObject("Player"); go.tag = "Player";
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = cowboy; sr.sortingOrder = 1;
            go.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
            var col = go.AddComponent<CapsuleCollider2D>(); col.size = new Vector2(0.6f,0.7f);
            var rb  = go.AddComponent<Rigidbody2D>(); rb.gravityScale=0f; rb.freezeRotation=true;
            go.AddComponent<Health>().GetType(); // ensure component exists

            var motor = go.AddComponent<PlayerMotor>();
            var mip   = go.AddComponent<MobileInputProvider>();

            var muzzle = new GameObject("MuzzlePoint");
            muzzle.transform.SetParent(go.transform);
            muzzle.transform.localPosition = Vector3.zero; // center — bullets fly in all directions

            var ws   = go.AddComponent<WeaponSystem>();
            var wsSO = new SerializedObject(ws);
            var list = wsSO.FindProperty("equippedWeapons");
            list.arraySize = 1;
            list.GetArrayElementAtIndex(0).objectReferenceValue = weaponData;
            wsSO.FindProperty("enemyLayer").intValue              = 1 << _enemyLayer;
            wsSO.FindProperty("muzzlePoint").objectReferenceValue = muzzle.transform;
            wsSO.ApplyModifiedProperties();

            go.AddComponent<WeaponVisual>();   // floating gun sprites that rotate toward aim
            go.AddComponent<PlayerDeath>();   // triggers game over when health reaches zero
            go.AddComponent<WorldHealthBar>(); // world-space HP bar above the player's head
            go.AddComponent<XpSystem>();       // XP & level tracking

            var da   = go.AddComponent<DashAttack>();
            var daSO = new SerializedObject(da);
            daSO.FindProperty("enemyLayer").intValue = 1 << _enemyLayer;
            daSO.ApplyModifiedProperties();

            return go;
        }

        private static CameraFollow CreateCamera(Transform player)
        {
            var go = new GameObject("Main Camera"); go.tag = "MainCamera";
            go.transform.position = new Vector3(0f, 0f, -10f);
            var cam = go.AddComponent<Camera>();
            cam.orthographic=true; cam.orthographicSize=6f;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color(0.07f,0.05f,0.03f);
            go.AddComponent<AudioListener>();
            var cf   = go.AddComponent<CameraFollow>();
            var cfSO = new SerializedObject(cf);
            cfSO.FindProperty("target").objectReferenceValue = player;
            cfSO.FindProperty("smoothSpeed").floatValue      = 8f;
            cfSO.ApplyModifiedProperties();
            return cf;
        }

        // ─── HUD ──────────────────────────────────────────────────────────
        private static GameObject CreateHUD(UpgradeDefinition[] upgradePool)
        {
            var canvasGo = new GameObject("HUD");
            var canvas   = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight  = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            AddWaveScoreText(canvasGo);
            AddGameOverPanel(canvasGo);
            AddLevelUpPanel(canvasGo, upgradePool);

            return canvasGo;
        }

        private static void AddHealthBar(GameObject canvas, Health playerHealth)
        {
            var container     = new GameObject("HealthBarContainer");
            container.transform.SetParent(canvas.transform, false);
            var cr = container.AddComponent<RectTransform>();
            cr.anchorMin=new Vector2(0.05f,0.02f); cr.anchorMax=new Vector2(0.75f,0.06f);
            cr.offsetMin=cr.offsetMax=Vector2.zero;

            var bg = MakeImage(container, "BG", Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(0.05f,0.05f,0.05f,0.9f));

            var fill = MakeImage(container, "Fill", Vector2.zero, Vector2.one,
                new Vector2(3,3), new Vector2(-3,-3), new Color(0.2f,0.9f,0.2f));

            // Use SerializedObject so Unity actually saves these to the scene file.
            // Direct property assignment in editor scripts is not serialized.
            var fillSO = new SerializedObject(fill);
            fillSO.FindProperty("m_Type").enumValueIndex       = (int)Image.Type.Filled;
            fillSO.FindProperty("m_FillMethod").enumValueIndex = (int)Image.FillMethod.Horizontal;
            fillSO.FindProperty("m_FillOrigin").intValue       = 0; // left
            fillSO.FindProperty("m_FillAmount").floatValue     = 1f;
            fillSO.ApplyModifiedProperties();

            var hb   = container.AddComponent<HealthBar>();
            var hbSO = new SerializedObject(hb);
            hbSO.FindProperty("trackedHealth").objectReferenceValue = playerHealth;
            hbSO.FindProperty("fillImage").objectReferenceValue     = fill;
            hbSO.ApplyModifiedProperties();
        }

        private static void AddWaveScoreText(GameObject canvas)
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Wave label top-left
            var waveGo   = new GameObject("WaveText");
            waveGo.transform.SetParent(canvas.transform, false);
            var waveRect = waveGo.AddComponent<RectTransform>();
            waveRect.anchorMin=new Vector2(0f,0.93f); waveRect.anchorMax=new Vector2(0.4f,1f);
            waveRect.offsetMin=waveRect.offsetMax=Vector2.zero;
            var waveTxt  = waveGo.AddComponent<Text>();
            waveTxt.text="Wave 0"; waveTxt.color=Color.white;
            waveTxt.font=font; waveTxt.fontSize=42; waveTxt.alignment=TextAnchor.MiddleLeft;

            // Score label top-right
            var scoreGo   = new GameObject("ScoreText");
            scoreGo.transform.SetParent(canvas.transform, false);
            var scoreRect = scoreGo.AddComponent<RectTransform>();
            scoreRect.anchorMin=new Vector2(0.6f,0.93f); scoreRect.anchorMax=new Vector2(1f,1f);
            scoreRect.offsetMin=scoreRect.offsetMax=Vector2.zero;
            var scoreTxt  = scoreGo.AddComponent<Text>();
            scoreTxt.text="Score: 0"; scoreTxt.color=Color.white;
            scoreTxt.font=font; scoreTxt.fontSize=42; scoreTxt.alignment=TextAnchor.MiddleRight;

            // Gem label top-center
            var gemGo   = new GameObject("GemText");
            gemGo.transform.SetParent(canvas.transform, false);
            var gemRect = gemGo.AddComponent<RectTransform>();
            gemRect.anchorMin=new Vector2(0.3f,0.93f); gemRect.anchorMax=new Vector2(0.7f,1f);
            gemRect.offsetMin=gemRect.offsetMax=Vector2.zero;
            var gemTxt  = gemGo.AddComponent<Text>();
            gemTxt.text="Gems: 0"; gemTxt.color=new Color(1f,0.85f,0.1f);
            gemTxt.font=font; gemTxt.fontSize=42; gemTxt.alignment=TextAnchor.MiddleCenter;

            // Level / XP — below the top row, left side
            var lvlGo   = new GameObject("LevelText");
            lvlGo.transform.SetParent(canvas.transform, false);
            var lvlRect = lvlGo.AddComponent<RectTransform>();
            lvlRect.anchorMin=new Vector2(0f,0.87f); lvlRect.anchorMax=new Vector2(0.5f,0.93f);
            lvlRect.offsetMin=lvlRect.offsetMax=Vector2.zero;
            var lvlTxt  = lvlGo.AddComponent<Text>();
            lvlTxt.text="LVL 1"; lvlTxt.color=new Color(0.55f,0.85f,1f);
            lvlTxt.font=font; lvlTxt.fontSize=34; lvlTxt.alignment=TextAnchor.MiddleLeft;

            // HUDWatcher wires GameManager + XpSystem events
            var hudWatcher = new GameObject("HUDWatcher");
            hudWatcher.transform.SetParent(canvas.transform, false);
            hudWatcher.AddComponent<RectTransform>();
            var hw   = hudWatcher.AddComponent<HUDWatcher>();
            var hwSO = new SerializedObject(hw);
            hwSO.FindProperty("waveText").objectReferenceValue  = waveTxt;
            hwSO.FindProperty("scoreText").objectReferenceValue = scoreTxt;
            hwSO.FindProperty("gemText").objectReferenceValue   = gemTxt;
            hwSO.FindProperty("levelText").objectReferenceValue = lvlTxt;
            hwSO.ApplyModifiedProperties();
        }

        private static void AddGameOverPanel(GameObject canvas)
        {
            // Full-screen dark overlay
            var panel = new GameObject("GameOverPanel");
            panel.transform.SetParent(canvas.transform, false);
            StretchRect(panel.AddComponent<RectTransform>());
            panel.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.85f);

            // Own Canvas so this always renders on top of every other UI element
            var panelCanvas = panel.AddComponent<Canvas>();
            panelCanvas.overrideSorting = true;
            panelCanvas.sortingOrder    = 50;
            panel.AddComponent<GraphicRaycaster>();

            // "YOU DIED" — big red title
            MakeTextChild(panel, "Title", "YOU DIED",
                new Vector2(0.05f, 0.58f), new Vector2(0.95f, 0.78f),
                110, new Color(0.95f, 0.10f, 0.10f));

            var waveLbl = MakeTextChild(panel, "WaveLabel", "Reached Wave 0",
                new Vector2(0.1f, 0.49f), new Vector2(0.9f, 0.58f), 52, Color.white);

            var scoreLbl = MakeTextChild(panel, "ScoreLabel", "Score: 0",
                new Vector2(0.1f, 0.41f), new Vector2(0.9f, 0.50f), 52, Color.white);

            // Big bright green RESTART button — impossible to miss
            var btnGo = new GameObject("RestartBtn");
            btnGo.transform.SetParent(panel.transform, false);
            var btnRect = btnGo.AddComponent<RectTransform>();
            btnRect.anchorMin = new Vector2(0.2f, 0.27f);
            btnRect.anchorMax = new Vector2(0.8f, 0.39f);
            btnRect.offsetMin = btnRect.offsetMax = Vector2.zero;
            var btnImg = btnGo.AddComponent<Image>();
            btnImg.color = new Color(0.10f, 0.78f, 0.22f); // bright green
            var btn = btnGo.AddComponent<Button>();
            MakeTextChild(btnGo, "Label", "RESTART", Vector2.zero, Vector2.one, 64, Color.white);

            // ─── IMPORTANT: GameOverUI must be on a SEPARATE always-active object. ───
            // If it lives on the panel itself, Start() never fires while the panel is
            // inactive, so OnGameOver is never subscribed and Show() is never called.
            var ctrl = new GameObject("GameOverController");
            ctrl.transform.SetParent(canvas.transform, false);
            ctrl.AddComponent<RectTransform>();

            var goUI = ctrl.AddComponent<GameOverUI>();
            var goSO = new SerializedObject(goUI);
            goSO.FindProperty("panel").objectReferenceValue            = panel;
            goSO.FindProperty("waveSurvivedText").objectReferenceValue = waveLbl;
            goSO.FindProperty("finalScoreText").objectReferenceValue   = scoreLbl;
            goSO.ApplyModifiedProperties();

            UnityEditor.Events.UnityEventTools.AddPersistentListener(btn.onClick, goUI.OnRestartPressed);

            panel.SetActive(false);
        }

        // ─── Mobile Controls ──────────────────────────────────────────────
        private static void CreateMobileControls(GameObject canvas, GameObject player)
        {
            // Joystick outer (shown at touch position)
            var outer = new GameObject("JoystickOuter");
            outer.transform.SetParent(canvas.transform, false);
            var outerRect = outer.AddComponent<RectTransform>();
            outerRect.sizeDelta = new Vector2(220f, 220f);
            var outerImg  = outer.AddComponent<Image>();
            outerImg.color = new Color(1f,1f,1f,0.15f);
            outer.SetActive(false);

            // Joystick knob
            var knob = new GameObject("JoystickKnob");
            knob.transform.SetParent(outer.transform, false);
            var knobRect = knob.AddComponent<RectTransform>();
            knobRect.sizeDelta = new Vector2(100f,100f);
            var knobImg   = knob.AddComponent<Image>();
            knobImg.color = new Color(1f,1f,1f,0.4f);

            // Dash button (bottom right)
            var dashGo = new GameObject("DashButton");
            dashGo.transform.SetParent(canvas.transform, false);
            var dashRect = dashGo.AddComponent<RectTransform>();
            dashRect.anchorMin=new Vector2(0.75f,0.06f); dashRect.anchorMax=new Vector2(0.95f,0.16f);
            dashRect.offsetMin=dashRect.offsetMax=Vector2.zero;
            dashGo.AddComponent<Image>().color = new Color(0.8f,0.3f,0.1f,0.85f);
            var dashBtn = dashGo.AddComponent<Button>();
            MakeTextChild(dashGo,"Label","DASH",Vector2.zero,Vector2.one,44,Color.white);

            // Fire button (bottom right, above dash)
            var fireGo = new GameObject("FireButton");
            fireGo.transform.SetParent(canvas.transform, false);
            var fireRect = fireGo.AddComponent<RectTransform>();
            fireRect.anchorMin=new Vector2(0.75f,0.18f); fireRect.anchorMax=new Vector2(0.95f,0.30f);
            fireRect.offsetMin=fireRect.offsetMax=Vector2.zero;
            fireGo.AddComponent<Image>().color = new Color(0.7f, 0.1f, 0.1f, 0.85f);
            fireGo.AddComponent<Button>();
            MakeTextChild(fireGo,"Label","FIRE",Vector2.zero,Vector2.one,44,Color.white);

            // Wire MobileInputProvider — includes mobileOnlyObjects so Start() hides them in PC mode
            var mip   = player.GetComponent<MobileInputProvider>();
            var mipSO = new SerializedObject(mip);
            mipSO.FindProperty("joystickOuter").objectReferenceValue = outerRect;
            mipSO.FindProperty("joystickKnob").objectReferenceValue  = knobRect;
            var mobileOnly = mipSO.FindProperty("mobileOnlyObjects");
            mobileOnly.arraySize = 2;
            mobileOnly.GetArrayElementAtIndex(0).objectReferenceValue = fireGo;
            mobileOnly.GetArrayElementAtIndex(1).objectReferenceValue = dashGo;
            mipSO.ApplyModifiedProperties();

            UnityEditor.Events.UnityEventTools.AddPersistentListener(
                dashBtn.onClick, mip.OnDashButtonPressed);

            var trigger = fireGo.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            var downEntry = new UnityEngine.EventSystems.EventTrigger.Entry();
            downEntry.eventID = UnityEngine.EventSystems.EventTriggerType.PointerDown;
            downEntry.callback.AddListener(_ => mip.OnFireButtonDown());
            var upEntry = new UnityEngine.EventSystems.EventTrigger.Entry();
            upEntry.eventID = UnityEngine.EventSystems.EventTriggerType.PointerUp;
            upEntry.callback.AddListener(_ => mip.OnFireButtonUp());
            trigger.triggers.Add(downEntry);
            trigger.triggers.Add(upEntry);
        }

        // ─── Shop UI ──────────────────────────────────────────────────────
        private static void CreateShopUI(GameObject canvas, GameObject player, WeaponData[] shopWeapons)
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // SHOP button (HUD, top area between wave and score)
            var shopBtnGo = new GameObject("ShopButton");
            shopBtnGo.transform.SetParent(canvas.transform, false);
            var shopBtnRect = shopBtnGo.AddComponent<RectTransform>();
            shopBtnRect.anchorMin=new Vector2(0.38f,0.86f); shopBtnRect.anchorMax=new Vector2(0.62f,0.93f);
            shopBtnRect.offsetMin=shopBtnRect.offsetMax=Vector2.zero;
            var shopBtnImg = shopBtnGo.AddComponent<Image>();
            shopBtnImg.color = new Color(0.6f,0.45f,0.05f,0.9f);
            var shopBtn = shopBtnGo.AddComponent<Button>();
            MakeTextChild(shopBtnGo,"Label","SHOP [Tab]",Vector2.zero,Vector2.one,36,Color.white);

            // Shop panel (full screen overlay)
            var panelGo = new GameObject("ShopPanel");
            panelGo.transform.SetParent(canvas.transform, false);
            StretchRect(panelGo.AddComponent<RectTransform>());
            var panelImg = panelGo.AddComponent<Image>();
            panelImg.color = new Color(0.03f,0.03f,0.06f,0.92f);

            // Header bar
            var header = new GameObject("Header");
            header.transform.SetParent(panelGo.transform, false);
            var headerRect = header.AddComponent<RectTransform>();
            headerRect.anchorMin=new Vector2(0f,0.88f); headerRect.anchorMax=Vector2.one;
            headerRect.offsetMin=headerRect.offsetMax=Vector2.zero;
            header.AddComponent<Image>().color = new Color(0.08f,0.08f,0.12f);

            MakeTextChild(header,"Title","GUN SHOP",
                new Vector2(0.05f,0f),new Vector2(0.5f,1f),60,Color.white);

            var gemHeaderTxt = MakeTextChild(header,"Gems","Gems: 0",
                new Vector2(0.5f,0f),new Vector2(0.85f,1f),48,new Color(1f,0.85f,0.1f));

            // Close button
            var closeBtnGo = new GameObject("CloseBtn");
            closeBtnGo.transform.SetParent(header.transform, false);
            var closeBtnRect = closeBtnGo.AddComponent<RectTransform>();
            closeBtnRect.anchorMin=new Vector2(0.87f,0.1f); closeBtnRect.anchorMax=new Vector2(0.98f,0.9f);
            closeBtnRect.offsetMin=closeBtnRect.offsetMax=Vector2.zero;
            var closeBtnImg = closeBtnGo.AddComponent<Image>(); closeBtnImg.color=new Color(0.6f,0.1f,0.1f);
            var closeBtn = closeBtnGo.AddComponent<Button>();
            MakeTextChild(closeBtnGo,"Label","X",Vector2.zero,Vector2.one,52,Color.white);

            // Card container (scrollable list of weapon cards)
            var containerGo = new GameObject("CardContainer");
            containerGo.transform.SetParent(panelGo.transform, false);
            var containerRect = containerGo.AddComponent<RectTransform>();
            containerRect.anchorMin=new Vector2(0.04f,0.04f); containerRect.anchorMax=new Vector2(0.96f,0.86f);
            containerRect.offsetMin=containerRect.offsetMax=Vector2.zero;
            var vlg = containerGo.AddComponent<VerticalLayoutGroup>();
            vlg.spacing=16f; vlg.padding=new RectOffset(8,8,8,8);
            vlg.childControlWidth=true; vlg.childControlHeight=false;
            vlg.childForceExpandWidth=true; vlg.childForceExpandHeight=false;

            // Feedback text (shown at bottom of panel — "Not enough gems!" etc.)
            var feedbackGo = new GameObject("FeedbackText");
            feedbackGo.transform.SetParent(panelGo.transform, false);
            var feedbackRect = feedbackGo.AddComponent<RectTransform>();
            feedbackRect.anchorMin=new Vector2(0.05f,0f); feedbackRect.anchorMax=new Vector2(0.95f,0.06f);
            feedbackRect.offsetMin=feedbackRect.offsetMax=Vector2.zero;
            var feedbackTxt = feedbackGo.AddComponent<Text>();
            feedbackTxt.font=font; feedbackTxt.fontSize=38;
            feedbackTxt.alignment=TextAnchor.MiddleCenter;
            feedbackTxt.color=new Color(1f,0.4f,0.4f);
            feedbackTxt.text="";

            // GunShop must be on an ALWAYS-ACTIVE object so Update() (Tab key) runs even when panel is hidden
            var controllerGo = new GameObject("ShopController");
            controllerGo.transform.SetParent(canvas.transform, false);
            controllerGo.AddComponent<RectTransform>();

            var gs   = controllerGo.AddComponent<GunShop>();
            var gsSO = new SerializedObject(gs);
            gsSO.FindProperty("panel").objectReferenceValue         = panelGo;
            gsSO.FindProperty("gemCountText").objectReferenceValue  = gemHeaderTxt;
            gsSO.FindProperty("cardContainer").objectReferenceValue = containerGo.transform;
            gsSO.FindProperty("feedbackText").objectReferenceValue  = feedbackTxt;

            // Weapon catalogue
            var catalogue = gsSO.FindProperty("catalogue");
            int[] weaponCosts = { 10, 15, 20 };
            catalogue.arraySize = shopWeapons.Length;
            for (int i = 0; i < shopWeapons.Length; i++)
            {
                var elem = catalogue.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("weapon").objectReferenceValue = shopWeapons[i];
                elem.FindPropertyRelative("cost").intValue               = weaponCosts[i];
            }

            // Dash upgrade catalogue
            var dashCat = gsSO.FindProperty("dashUpgrades");
            dashCat.arraySize = 3;
            SetDashUpgrade(dashCat, 0, "Dash Shockwave I",  20f,  8);
            SetDashUpgrade(dashCat, 1, "Dash Shockwave II", 35f, 16);
            SetDashUpgrade(dashCat, 2, "Death Dash",        60f, 28);

            gsSO.ApplyModifiedProperties();

            // Wire buttons
            UnityEditor.Events.UnityEventTools.AddPersistentListener(shopBtn.onClick, gs.Open);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(closeBtn.onClick, gs.Close);

            panelGo.SetActive(false);
        }

        private static void CreateEventSystem()
        {
            var go = new GameObject("EventSystem");
            go.AddComponent<UnityEngine.EventSystems.EventSystem>();
            go.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        // ─── Managers ─────────────────────────────────────────────────────
        private static void CreateGameManager()
        {
            var go = new GameObject("GameManager");
            go.AddComponent<GameManager>();
        }

        private static void CreateJuiceManager(CameraFollow cf, GameObject dmgNumPrefab)
        {
            var go = new GameObject("JuiceManager");
            var jm   = go.AddComponent<JuiceManager>();
            var jmSO = new SerializedObject(jm);
            jmSO.FindProperty("cameraFollow").objectReferenceValue      = cf;
            jmSO.FindProperty("damageNumberPrefab").objectReferenceValue = dmgNumPrefab;
            jmSO.ApplyModifiedProperties();
        }

        private static void CreateWaveSpawner(GameObject zombiePrefab, EnemyData enemyData,
            GameObject healthPickupPrefab)
        {
            var go = new GameObject("WaveSpawner");
            var ws   = go.AddComponent<WaveSpawner>();
            var wsSO = new SerializedObject(ws);
            wsSO.FindProperty("zombiePrefab").objectReferenceValue       = zombiePrefab;
            wsSO.FindProperty("baseEnemyData").objectReferenceValue      = enemyData;
            wsSO.FindProperty("healthPickupPrefab").objectReferenceValue = healthPickupPrefab;
            wsSO.ApplyModifiedProperties();
        }

        // ─── UI Helpers ───────────────────────────────────────────────────
        private static Image MakeImage(GameObject parent, string name,
            Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax, Color color)
        {
            var go   = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin=anchorMin; rect.anchorMax=anchorMax;
            rect.offsetMin=offsetMin; rect.offsetMax=offsetMax;
            var img  = go.AddComponent<Image>();
            img.color = color;
            return img;
        }

        private static Text MakeTextChild(GameObject parent, string name, string content,
            Vector2 anchorMin, Vector2 anchorMax, int fontSize, Color color)
        {
            var go   = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin=anchorMin; rect.anchorMax=anchorMax;
            rect.offsetMin=rect.offsetMax=Vector2.zero;
            var txt  = go.AddComponent<Text>();
            txt.text      = content;
            txt.color     = color;
            txt.fontSize  = fontSize;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return txt;
        }

        private static void AddLevelUpPanel(GameObject canvas, UpgradeDefinition[] upgradePool)
        {
            // Full-screen overlay panel (starts inactive)
            var panel = new GameObject("LevelUpPanel");
            panel.transform.SetParent(canvas.transform, false);
            StretchRect(panel.AddComponent<RectTransform>());
            panel.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.80f);
            var panelCanvas = panel.AddComponent<Canvas>();
            panelCanvas.overrideSorting = true;
            panelCanvas.sortingOrder    = 40; // above HUD, below GameOver (50)
            panel.AddComponent<GraphicRaycaster>();

            // "LEVEL X!" title
            var lvlTxt = MakeTextChild(panel, "LevelTitle", "LEVEL UP!",
                new Vector2(0.05f, 0.78f), new Vector2(0.95f, 0.92f),
                100, new Color(0.3f, 0.85f, 1f));

            // Card container — 3 cards side by side
            var containerGo = new GameObject("CardContainer");
            containerGo.transform.SetParent(panel.transform, false);
            var containerRect = containerGo.AddComponent<RectTransform>();
            containerRect.anchorMin = new Vector2(0.02f, 0.36f);
            containerRect.anchorMax = new Vector2(0.98f, 0.76f);
            containerRect.offsetMin = containerRect.offsetMax = Vector2.zero;
            var hlg = containerGo.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing              = 18f;
            hlg.padding              = new RectOffset(10, 10, 0, 0);
            hlg.childControlWidth    = false;
            hlg.childControlHeight   = true;
            hlg.childForceExpandWidth  = false;
            hlg.childForceExpandHeight = true;
            hlg.childAlignment = TextAnchor.MiddleCenter;

            // Hint text at bottom
            MakeTextChild(panel, "Hint", "Choose an upgrade",
                new Vector2(0.05f, 0.28f), new Vector2(0.95f, 0.36f),
                38, new Color(0.65f, 0.65f, 0.65f));

            // LevelUpUI controller — always-active sibling of the panel
            var ctrl = new GameObject("LevelUpController");
            ctrl.transform.SetParent(canvas.transform, false);
            ctrl.AddComponent<RectTransform>();
            var lui   = ctrl.AddComponent<LevelUpUI>();
            var luiSO = new SerializedObject(lui);
            luiSO.FindProperty("panel").objectReferenceValue         = panel;
            luiSO.FindProperty("levelText").objectReferenceValue     = lvlTxt;
            luiSO.FindProperty("cardContainer").objectReferenceValue = containerGo.transform;

            var pool = luiSO.FindProperty("upgradePool");
            pool.arraySize = upgradePool.Length;
            for (int i = 0; i < upgradePool.Length; i++)
                pool.GetArrayElementAtIndex(i).objectReferenceValue = upgradePool[i];

            luiSO.ApplyModifiedProperties();
            panel.SetActive(false);
        }

        private static UpgradeDefinition[] CreateUpgradeAssets()
        {
            return new UpgradeDefinition[]
            {
                CreateUpgrade<GemUpgrade>("Assets/Data/Upgrades/LuckyFind.asset",
                    u => { u.upgradeName="Lucky Find";   u.description="+20 gems";         u.amount=20; }),
                CreateUpgrade<GemUpgrade>("Assets/Data/Upgrades/Jackpot.asset",
                    u => { u.upgradeName="Jackpot!";     u.description="+45 gems";         u.amount=45; }),
                CreateUpgrade<DashDamageUpgrade>("Assets/Data/Upgrades/DashBoost.asset",
                    u => { u.upgradeName="Dash Boost";   u.description="+20 dash damage";  u.damageBonus=20f; }),
                CreateUpgrade<MaxHealthUpgrade>("Assets/Data/Upgrades/IronHide.asset",
                    u => { u.upgradeName="Iron Hide";    u.description="+30 max HP";       u.healthBonus=30f; }),
                CreateUpgrade<MaxHealthUpgrade>("Assets/Data/Upgrades/Fortress.asset",
                    u => { u.upgradeName="Fortress";     u.description="+60 max HP";       u.healthBonus=60f; }),
                CreateUpgrade<DashDamageUpgrade>("Assets/Data/Upgrades/DeathBlade.asset",
                    u => { u.upgradeName="Death Blade";  u.description="+50 dash damage";  u.damageBonus=50f; }),
            };
        }

        private static T CreateUpgrade<T>(string path, System.Action<T> configure)
            where T : UpgradeDefinition
        {
            if (AssetDatabase.LoadAssetAtPath<T>(path) != null)
                AssetDatabase.DeleteAsset(path);
            var asset = ScriptableObject.CreateInstance<T>();
            configure(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void ReimportAsPixelArt(string path)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return;
            imp.textureType         = TextureImporterType.Sprite;
            imp.spriteImportMode    = SpriteImportMode.Single;
            imp.filterMode          = FilterMode.Point;
            imp.mipmapEnabled       = false;
            imp.spritePixelsPerUnit = 32;
            imp.SaveAndReimport();
        }

        private static Sprite ImportLogoSprite()
        {
            if (!File.Exists(Application.dataPath + LogoSpritePath.Substring("Assets".Length)))
                return null;

            AssetDatabase.ImportAsset(LogoSpritePath);
            var imp = AssetImporter.GetAtPath(LogoSpritePath) as TextureImporter;
            if (imp != null)
            {
                imp.textureType       = TextureImporterType.Sprite;
                imp.spriteImportMode  = SpriteImportMode.Single;
                imp.filterMode        = FilterMode.Point;
                imp.mipmapEnabled     = false;
                imp.spritePixelsPerUnit = 32;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(LogoSpritePath);
        }

        private static void SetDashUpgrade(SerializedProperty arr, int i,
            string label, float bonus, int cost)
        {
            var elem = arr.GetArrayElementAtIndex(i);
            elem.FindPropertyRelative("label").stringValue       = label;
            elem.FindPropertyRelative("damageBonus").floatValue  = bonus;
            elem.FindPropertyRelative("cost").intValue           = cost;
        }

        private static Button MakeButton(GameObject parent, string name, string label,
            Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin; rect.anchorMax = anchorMax;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            go.AddComponent<Image>().color = color;
            var btn = go.AddComponent<Button>();
            MakeTextChild(go, "Label", label, Vector2.zero, Vector2.one, 72, Color.white);
            return btn;
        }

        private static void StretchRect(RectTransform rt)
        {
            rt.anchorMin=Vector2.zero; rt.anchorMax=Vector2.one;
            rt.offsetMin=rt.offsetMax=Vector2.zero;
        }
    }
}
