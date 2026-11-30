using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Modding;
using UnityEngine;
using UnityEngine.SceneManagement;
using UObj = UnityEngine.Object;

namespace CustomImage
{
    public sealed class CustomImage : Mod, ITogglableMod
    {
        readonly string directory = Path.GetDirectoryName(typeof(CustomImage).Assembly.Location);
        readonly Dictionary<string,Texture2D> textures = new Dictionary<string,Texture2D>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<Renderer,MaterialPropertyBlock> previousBlocks = new Dictionary<Renderer,MaterialPropertyBlock>();
        readonly Dictionary<SpriteRenderer,Sprite> previousSprites = new Dictionary<SpriteRenderer,Sprite>();
        readonly Dictionary<Texture2D,Dictionary<Sprite,Sprite>> replacements = new Dictionary<Texture2D,Dictionary<Sprite,Sprite>>();
        readonly HashSet<string> recorded = new HashSet<string>();
        string[] names;
        StreamWriter writer;
        bool active;
        static readonly Dictionary<string,string> objectAliases = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase) {
            {"Double J Feather","DoubleJFeather"}, {"Dung Recharge","DungRecharge"},
            {"Hit Pt 1","HitPt"}, {"Hit Pt 2","HitPt"}, {"Low Health Leak","Leak"},
            {"SD Crystal Burst GL","SDCrystalBurst"}, {"SD Crystal Burst GR","SDCrystalBurst"},
            {"SD Crystal Burst W","SDCrystalBurst"}, {"Shadow Dash Blobs","ShadowDashBlobs"}
        };
        public override string GetVersion() { return "2.0.12620-local"; }

        public override void Initialize()
        {
            if (active) return;
            foreach (string file in Directory.GetFiles(directory, "*.png")) {
                var tex = new Texture2D(2,2,TextureFormat.RGBA32,false);
                try {
                    if (!ImageConversion.LoadImage(tex, File.ReadAllBytes(file), true)) throw new InvalidDataException("PNG decode failed");
                    tex.name = Path.GetFileNameWithoutExtension(file);
                    textures.Add(tex.name,tex);
                } catch (Exception e) { UObj.Destroy(tex); LogError(file + ": " + e.Message); }
            }
            names = textures.Keys.OrderByDescending(name => name.Length).ThenBy(name => name,StringComparer.Ordinal).ToArray();
            active = true;
            ModHooks.ObjectPoolSpawnHook += Apply;
            ModHooks.SlashHitHook += Record;
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged += SceneChanged;
            Scan();
            Log("CustomImage ready: " + names.Length + " textures");
        }

        void Record(Collider2D target, GameObject slash)
        {
            if (!target || !recorded.Add(target.gameObject.name)) return;
            try {
                if (writer == null) writer = new StreamWriter(Path.Combine(directory,"Objectlist.txt"),true);
                writer.WriteLine("you hit " + target.gameObject.name);
                writer.Flush();
            } catch(IOException e) { LogError(e.Message); }
              catch(UnauthorizedAccessException e) { LogError(e.Message); }
        }

        void SceneChanged(Scene oldScene, Scene newScene)
        {
            foreach(var dead in previousBlocks.Keys.Where(r => !r).ToArray()) previousBlocks.Remove(dead);
            foreach(var dead in previousSprites.Keys.Where(r => !r).ToArray()) previousSprites.Remove(dead);
            Scan();
        }
        void Scan()
        {
            if (names.Length == 0) return;
            foreach(var renderer in UObj.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
                Apply(renderer.gameObject);
        }

        public GameObject Apply(GameObject obj)
        {
            if (!obj || names.Length == 0) return obj;
            string name = obj.name.Replace("(Clone)","").Trim(), key;
            if (!objectAliases.TryGetValue(name,out key) || !textures.ContainsKey(key))
                key = names.FirstOrDefault(n => obj.name.IndexOf(n,StringComparison.OrdinalIgnoreCase) >= 0);
            if (key == null) return obj;
            Renderer renderer = obj.GetComponent<Renderer>();
            if (!renderer) return obj;
            var texture = textures[key];
            var spriteRenderer = renderer as SpriteRenderer;
            if (spriteRenderer && spriteRenderer.sprite) {
                if (previousSprites.ContainsKey(spriteRenderer)) return obj;
                Sprite original = spriteRenderer.sprite;
                Sprite replacement = SpriteFor(texture,original);
                if (replacement) { previousSprites.Add(spriteRenderer,original); spriteRenderer.sprite = replacement; }
                return obj;
            }
            if (previousBlocks.ContainsKey(renderer)) return obj;
            Material material = renderer.sharedMaterial;
            if (!material || !material.HasProperty("_MainTex") || !material.mainTexture) return obj;
            Texture atlas = material.mainTexture;
            // tk2d uses normalized atlas UVs; different dimensions require the same proportions.
            if ((long)atlas.width * texture.height != (long)atlas.height * texture.width) return obj;
            var old = new MaterialPropertyBlock(); renderer.GetPropertyBlock(old);
            var next = new MaterialPropertyBlock(); renderer.GetPropertyBlock(next);
            next.SetTexture("_MainTex",texture);
            renderer.SetPropertyBlock(next); previousBlocks.Add(renderer,old);
            return obj;
        }

        Sprite SpriteFor(Texture2D texture, Sprite original)
        {
            Dictionary<Sprite,Sprite> cache;
            if (!replacements.TryGetValue(texture,out cache))
                replacements.Add(texture, cache = new Dictionary<Sprite,Sprite>());
            Sprite cached;
            if (cache.TryGetValue(original,out cached)) return cached;
            Rect rect = original.rect;
            float scale = 1;
            if (texture.width != original.texture.width || texture.height != original.texture.height) {
                scale = texture.width / rect.width;
                if (Math.Abs(scale * rect.height - texture.height) > 1) return null;
                rect = new Rect(0,0,texture.width,texture.height);
            }
            Vector2 pivot = new Vector2(original.pivot.x/original.rect.width,original.pivot.y/original.rect.height);
            Sprite newSprite = Sprite.Create(texture,rect,pivot,original.pixelsPerUnit*scale,0,SpriteMeshType.FullRect,original.border*scale);
            cache.Add(original,newSprite);
            return newSprite;
        }

        public void Unload()
        {
            if (!active) return;
            active = false;
            ModHooks.ObjectPoolSpawnHook -= Apply;
            ModHooks.SlashHitHook -= Record;
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged -= SceneChanged;
            foreach (var pair in previousBlocks) if (pair.Key) pair.Key.SetPropertyBlock(pair.Value.isEmpty ? null : pair.Value);
            foreach (var pair in previousSprites) if (pair.Key) pair.Key.sprite = pair.Value;
            foreach (var cache in replacements.Values) foreach(var sprite in cache.Values) if (sprite) UObj.Destroy(sprite);
            foreach (var texture in textures.Values) UObj.Destroy(texture);
            previousBlocks.Clear(); previousSprites.Clear(); replacements.Clear(); textures.Clear(); recorded.Clear();
            if (writer != null) { writer.Dispose(); writer = null; }
        }
    }
}

