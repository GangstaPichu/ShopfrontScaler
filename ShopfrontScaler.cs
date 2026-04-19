using Newtonsoft.Json;
using Oxide.Core;
using Oxide.Core.Plugins;
using System;
using System.Collections.Generic;

namespace Oxide.Plugins {
    [Info("ShopfrontScaler", "YourName", "1.2.2")]
    [Description("Automatically scales shopfronts, resets them after 30 minutes, and announces countdown.")]

    public class ShopfrontScaler : RustPlugin {
        [PluginReference] Plugin EntityScaleManager;

        private const string ShopfrontShortName = "wall.frame.shopfront.metal.static";
        private const float DefaultScale = 1f;
        private const int CountdownStart = 30;

        private bool _scalingActive;
        private int countdownTime;
        private Timer countdownTimer;
        private PluginData _data;

        #region Oxide Hooks

        void OnServerInitialized() {
            Puts("ShopfrontScaler loaded.");
            LoadData();

            if (!_data.CycleStarted) {
                StartCountdown();
                return;
            }

            long remaining = _data.WallsDropAtUnix - DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (remaining > 0) {
                _scalingActive = true;
                int remainingMinutes = (int)Math.Ceiling(remaining / 60.0);
                Puts($"[DEBUG] Resuming countdown: {remainingMinutes} minute(s) remaining.");
                RunCountdown(remainingMinutes);
            } else {
                // Countdown expired while server was offline. Delay reset briefly so
                // EntityScaleManager has time to re-apply its stored scales first.
                _scalingActive = false;
                timer.Once(0.5f, () => {
                    ResetShopfrontScales();
                    PrintToChat("<color=#FFFFFF>Walls have dropped!</color>");
                    Puts("[DEBUG] Countdown had expired during downtime. Walls reset on startup.");
                });
            }
        }

        void OnNewSave() {
            // Server wipe — clear state so a fresh cycle starts after restart.
            if (countdownTimer != null) countdownTimer.Destroy();
            _scalingActive = false;
            _data = new PluginData();
            SaveData();
            Puts("ShopfrontScaler: Wipe detected. Cycle will restart on next server initialization.");
        }

        void OnEntitySpawned(BaseNetworkable entity) {
            if (!_scalingActive) return;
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

        #region Countdown

        private void StartCountdown() {
            _scalingActive = true;
            _data.CycleStarted = true;
            _data.WallsDropAtUnix = DateTimeOffset.UtcNow.AddMinutes(CountdownStart).ToUnixTimeSeconds();
            SaveData();
            RunCountdown(CountdownStart);
            Puts("[DEBUG] Countdown started.");
        }

        private void RunCountdown(int minutes) {
            countdownTime = minutes;
            if (countdownTimer != null) countdownTimer.Destroy();

            AnnounceCountdown(countdownTime);
            countdownTime--;

            countdownTimer = timer.Repeat(60f, minutes, () => {
                if (countdownTime > 0) {
                    AnnounceCountdown(countdownTime);
                    countdownTime--;
                } else {
                    ResetShopfrontScales();
                    PrintToChat("<color=#FFFFFF>Walls have dropped!</color>");
                    Puts("[DEBUG] Countdown reached 0. Resetting shopfront scales.");
                }
            });
        }

        private void AnnounceCountdown(int minutes) {
            string s = minutes == 1 ? "" : "s";
            PrintToChat($"<color=#FFFFFF>Walls Dropping in</color> <color=#FF0000>{minutes}</color> <color=#FFFFFF>minute{s}...</color>");
            Puts($"[DEBUG] Countdown: {minutes} minute{s} remaining.");
        }

        private void ResetShopfrontScales() {
            _scalingActive = false;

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

        #region Data

        private class PluginData {
            [JsonProperty("cycle_started")]
            public bool CycleStarted;

            [JsonProperty("walls_drop_at_unix")]
            public long WallsDropAtUnix;
        }

        private void LoadData() {
            _data = Interface.Oxide.DataFileSystem.ReadObject<PluginData>(Name) ?? new PluginData();
        }

        private void SaveData() {
            Interface.Oxide.DataFileSystem.WriteObject(Name, _data);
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
                if (config == null) LoadDefaultConfig();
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
