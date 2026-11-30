using System;
using System.Collections.Generic;
using Modding;
using UnityEngine;

namespace Satchel.Compatibility {
    // Each hero owns the assets it overrides, leaving the game's shared source assets intact.
    public sealed class HeroVibrationBridge : MonoBehaviour {
        private readonly Dictionary<string,VibrationDataAsset> owned=new Dictionary<string,VibrationDataAsset>();

        private static HeroVibrationController Controller() {
            return ReflectionHelper.GetField<HeroController,HeroVibrationController>(HeroController.instance,"vibrationCtrl");
        }
        private static VibrationDataAsset[] Sounds(HeroVibrationController ctrl) {
            return ReflectionHelper.GetField<HeroVibrationController,VibrationDataAsset[]>(ctrl,"heroSoundVibrations");
        }
        public static VibrationData Read(string name) {
            var ctrl=Controller();
            if(name=="wallJumpVibration") {
                var sounds=Sounds(ctrl);
                int index=(int)GlobalEnums.HeroSounds.WALLJUMP;
                return sounds!=null && sounds.Length>index ? (VibrationData)sounds[index] : default(VibrationData);
            }
            return ReflectionHelper.GetField<HeroVibrationController,VibrationDataAsset>(ctrl,name);
        }
        public static void Write(string name,VibrationData value) {
            var ctrl=Controller();
            var bridge=ctrl.GetComponent<HeroVibrationBridge>();
            if(!bridge) bridge=ctrl.gameObject.AddComponent<HeroVibrationBridge>();
            VibrationDataAsset asset;
            if(!bridge.owned.TryGetValue(name,out asset)) {
                asset=ScriptableObject.CreateInstance<VibrationDataAsset>();
                bridge.owned.Add(name,asset);
            }
            asset.SetData(value);
            if(name=="wallJumpVibration") {
                var sounds=Sounds(ctrl);
                int index=(int)GlobalEnums.HeroSounds.WALLJUMP;
                if(sounds==null || sounds.Length<=index) {
                    Array.Resize(ref sounds,index+1);
                    ReflectionHelper.SetField<HeroVibrationController,VibrationDataAsset[]>(ctrl,"heroSoundVibrations",sounds);
                }
                sounds[index]=asset;
            } else {
                ReflectionHelper.SetField<HeroVibrationController,VibrationDataAsset>(ctrl,name,asset);
            }
        }
        public static VibrationPlayer ReadWallSlide() {
            return ReflectionHelper.GetField<HeroVibrationController,VibrationPlayer>(Controller(),"wallSlideVibrationPlayer");
        }
        public static void WriteWallSlide(VibrationPlayer value) {
            ReflectionHelper.SetField<HeroVibrationController,VibrationPlayer>(Controller(),"wallSlideVibrationPlayer",value);
        }
        private void OnDestroy() { foreach(var asset in owned.Values) if(asset) Destroy(asset); }
    }
}
