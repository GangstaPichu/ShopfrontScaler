using Newtonsoft.Json;
using Oxide.Core.Plugins;
using System.Collections.Generic;

namespace Oxide.Plugins {
    [Info("ShopfrontScaler", "YourName", "1.2.2")]
    [Description("Automatically scales shopfronts, resets them after 30 minutes, and announces countdown.")]

    public class ShopfrontScaler : RustPlugin {
        [PluginReference] Plugin EntityScaleManager;

        private const string ShopfrontShortName = "wall.frame.shopfront.metal.static";
        private const float DefaultScale = 1f;
        private const int CountdownStart = 30; // Countdown in minutes
        private int countdownTime;
        private Timer countdownTimer;

        #region Oxide Hooks

        void Init() {
            Puts("ShopfrontScaler plugin loaded! Starting countdown...");
            StartCountdown();
        }

        void OnEntitySpawned(BaseNetworkable entity) {
            if (!config.entityS.ContainsKey(entity.ShortPrefabName)) return;

            NextTick(() => {
                float scale = config.entityS[entity.ShortPrefabName];
                EntityScaleManager.Call("API_ScaleEntity", entity, scale);
                Puts($"Scaled {entity.ShortPrefabName} to {scale} at position {entity.transform.position}");
            });
        }

        #endregion

        #region Automated Countdown & Scale Reset

        private void StartCountdown() {
            countdownTime = CountdownStart; // Reset countdown

            if (countdownTimer != null) countdownTimer.Destroy();
            countdownTimer = timer.Repeat(60f, countdownTime + 1, () => {
                if (countdownTime > 1) {
                    PrintToChat($"<color=#FFFFFF>Walls Dropping in</color> <color=#FF0000>{countdownTime}</color> <color=#FFFFFF>minutes...</color>");
                    Puts($"[DEBUG] Countdown: {countdownTime} minutes remaining.");
                    countdownTime--;
                } 
                else if (countdownTime == 1) {
                    PrintToChat($"<color=#FFFFFF>Walls Dropping in</color> <color=#FF0000>1</color> <color=#FFFFFF>minute...</color>");
                    Puts($"[DEBUG] Countdown: 1 minute remaining.");
                    countdownTime--;
                }
                else {
                    ResetShopfrontScales();
                    PrintToChat("<color=#FFFFFF>Walls have dropped!</color>");
                    Puts("[DEBUG] Countdown reached 0. Resetting shopfront scales.");
                    countdownTimer.Destroy();
                }
            });

            Puts("[DEBUG] Countdown started successfully!");
        }

        private void ResetShopfrontScales() {
            int resetCount = 0;
            foreach (BaseNetworkable entity in BaseNetworkable.serverEntities) {
                BaseEntity baseEntity = entity as BaseEntity;
                if (baseEntity != null && baseEntity.ShortPrefabName == ShopfrontShortName) {
                    EntityScaleManager.Call("API_ScaleEntity", baseEntity, DefaultScale);
                    resetCount++;
                }
            }
            Puts($"Reset scale of {resetCount} shopfront(s) to {DefaultScale}.");
        }

        #endregion

        #region Config
        private ConfigData config;

        private class ConfigData {
            [JsonProperty("Entity shortname: Scale", ObjectCreationHandling = ObjectCreationHandling.Replace)]
            public Dictionary<string, float> entityS = new Dictionary<string, float>() {
                [ShopfrontShortName] = 50f,
            };
        }

        protected override void LoadConfig() {
            base.LoadConfig();

            try {
                config = Config.ReadObject<ConfigData>();
                if (config == null) {
                    LoadDefaultConfig();
                }
            } catch {
                LoadDefaultConfig();
            }
            SaveConfig();
        }

        protected override void LoadDefaultConfig() {
            PrintError("Configuration file is corrupt or doesn't exist, creating a new one!");
            config = new ConfigData();
        }

        protected override void SaveConfig() {
            Config.WriteObject(config);
        }
        #endregion
    }
}
