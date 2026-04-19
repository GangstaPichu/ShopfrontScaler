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
                if (EntityScaleManager == null) {
                    PrintWarning("EntityScaleManager is not loaded. Cannot scale entity.");
                    return;
                }
                BaseEntity baseEntity = entity as BaseEntity;
                if (baseEntity == null) return;
                float scale = config.entityS[entity.ShortPrefabName];
                EntityScaleManager.Call("API_ScaleEntity", baseEntity, scale);
                Puts($"Scaled {entity.ShortPrefabName} to {scale} at position {entity.transform.position}");
            });
        }

        #endregion

        #region Automated Countdown & Scale Reset

        private void StartCountdown() {
            countdownTime = CountdownStart; // Reset countdown

            if (countdownTimer != null) countdownTimer.Destroy();
            // Announce immediately, then fire CountdownStart times to count down and reset at exactly 30 minutes
            PrintToChat($"<color=#FFFFFF>Walls Dropping in</color> <color=#FF0000>{countdownTime}</color> <color=#FFFFFF>minutes...</color>");
            Puts($"[DEBUG] Countdown: {countdownTime} minutes remaining.");
            countdownTime--;
            countdownTimer = timer.Repeat(60f, CountdownStart, () => {
                if (countdownTime > 0) {
                    PrintToChat($"<color=#FFFFFF>Walls Dropping in</color> <color=#FF0000>{countdownTime}</color> <color=#FFFFFF>minute{(countdownTime == 1 ? "" : "s")}...</color>");
                    Puts($"[DEBUG] Countdown: {countdownTime} minute{(countdownTime == 1 ? "" : "s")} remaining.");
                    countdownTime--;
                }
                else {
                    ResetShopfrontScales();
                    PrintToChat("<color=#FFFFFF>Walls have dropped!</color>");
                    Puts("[DEBUG] Countdown reached 0. Resetting shopfront scales.");
                }
            });

            Puts("[DEBUG] Countdown started successfully!");
        }

        private void ResetShopfrontScales() {
            if (EntityScaleManager == null) {
                PrintWarning("EntityScaleManager is not loaded. Cannot reset shopfront scales.");
                return;
            }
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
