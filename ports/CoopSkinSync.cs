using System;
using System.Reflection;
using Modding;
using UnityEngine;
using CustomKnight;

public sealed class CoopSkinSync : Mod
{
    public override void Initialize()
    {
        var skins = Type.GetType("HKMultiplayer.Game.Features.Skins, HKMultiplayer", false);
        if (skins == null) return;
        var root = new GameObject("CoopSkinSync");
        UnityEngine.Object.DontDestroyOnLoad(root);
        root.AddComponent<CoopSkinFollower>().Bind(skins);
    }
}

public sealed class CoopSkinFollower : MonoBehaviour
{
    private static readonly FieldInfo current = typeof(SkinManager).GetField("CurrentSkin",
        BindingFlags.NonPublic | BindingFlags.Static);
    private PropertyInfo session, choice;
    private ISelectableSkin original, applied;
    private string lastName;
    private float nextCheck;
    private GameObject canvas;
    private tk2dSprite health;
    private SpriteRenderer orb;
    private bool inSession;
    private string hudChoice;
    private Sprite localOrb;

    private void LateUpdate()
    {
        if (inSession && session.GetValue(null, null) != null && HeroController.instance != null) CheckDisplay(hudChoice);
    }

    private void CheckDisplay(string onlineName)
    {
        var cams = GameCameras.instance;
        if (cams == null || cams.hudCanvas == null) return;
        if (canvas != cams.hudCanvas || health == null || orb == null)
        {
            canvas = cams.hudCanvas;
            foreach (var s in canvas.GetComponentsInChildren<tk2dSprite>(true))
                if (s.name == "Health 1") { health = s; break; }
            foreach (var r in canvas.GetComponentsInChildren<SpriteRenderer>(true))
                if (r.name == "Orb Full") { orb = r; break; }
        }
        Skinable item;
        if (health != null && SkinManager.Skinables.TryGetValue("Hud", out item) && !item.ckTex.missing && item.ckTex.tex != null)
        {
            var mat = health.GetComponent<Renderer>().sharedMaterial;
            if (mat != null && !Matches(mat.mainTexture,item.ckTex.tex,onlineName,"Hud.png")) mat.mainTexture=item.ckTex.tex;
            var def = health.GetCurrentSpriteDef().material;
            if (def != null && !Matches(def.mainTexture,item.ckTex.tex,onlineName,"Hud.png")) def.mainTexture=item.ckTex.tex;
        }
        if (orb != null && SkinManager.Skinables.TryGetValue("OrbFull",out item) && !item.ckTex.missing && item.ckTex.tex != null &&
            (orb.sprite == null || !Matches(orb.sprite.texture,item.ckTex.tex,onlineName,"OrbFull.png")))
        {
            var tex = item.ckTex.tex;
            if (localOrb == null || localOrb.texture != tex)
            {
                var model = item.ckTex.defaultSprite != null ? item.ckTex.defaultSprite : orb.sprite;
                if (model == null) return;
                if (localOrb != null) Destroy(localOrb);
                localOrb = Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(0.5f,0.5f),model.pixelsPerUnit);
            }
            orb.sprite = localOrb;
        }
    }

    private static bool Matches(Texture seen, Texture expected, string name, string file)
    {
        return seen == expected || (seen != null && !string.IsNullOrEmpty(name) && seen.name == name + "/" + file);
    }

    internal void Bind(Type skins)
    {
        session = skins.GetProperty("Current");
        choice = skins.GetProperty("LocalSkinName");
    }

    private void Update()
    {
        if (session == null || Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + 0.2f;
        var online = session.GetValue(null, null) != null;
        var name = online ? (string)choice.GetValue(null, null) : null;
        Sync(online, name);
        inSession = online;
        hudChoice = name;
    }

    internal void Sync(bool online, string name)
    {
        var actual = (ISelectableSkin)current.GetValue(null);
        if (!online)
        {
            if (applied != null && actual == applied) Apply(original);
            original = applied = null;
            lastName = null;
            return;
        }
        if (HeroController.instance == null || actual == null || SkinManager.GetDefaultSkin() == null) return;
        if (applied != null && actual == applied && name == lastName) return;
        if (applied == null || actual != applied) original = actual;
        // Unknown multiplayer-only skins leave local HUD rendering to HKMultiplayer.
        applied = string.IsNullOrEmpty(name) ? SkinManager.GetDefaultSkin() : SkinManager.GetSkinById(name);
        lastName = name;
        if (actual != applied) Apply(applied);
    }

    private static void Apply(ISelectableSkin skin)
    {
        current.SetValue(null, skin);
        if (HeroController.instance != null) SkinManager.RefreshSkin(true);
    }
}
