using System.Collections.Generic;
using UnityEngine;

namespace JamOut.Services
{
    public sealed class AnalyticsManager
    {
        private bool _sessionStarted;

        public void LogSessionStart()
        {
            if (_sessionStarted) return;
            _sessionStarted = true;
            LogEvent("session_start");
        }

        public void LogLevelStart(int levelId, string skinTheme)
        {
            LogEvent("level_start", new Dictionary<string, object>
            {
                { "level_id", levelId },
                { "skin_theme", skinTheme }
            });
        }

        public void LogLevelWin(int levelId, int livesRemaining, int stars, float durationSec)
        {
            LogEvent("level_win", new Dictionary<string, object>
            {
                { "level_id", levelId },
                { "lives_remaining", livesRemaining },
                { "stars", stars },
                { "duration_sec", Mathf.RoundToInt(durationSec) }
            });
        }

        public void LogLevelFail(int levelId, int remainingVehicles)
        {
            LogEvent("level_fail", new Dictionary<string, object>
            {
                { "level_id", levelId },
                { "remaining_vehicles", remainingVehicles }
            });
        }

        public void LogLifeLost(int levelId, int livesRemaining)
        {
            LogEvent("life_lost", new Dictionary<string, object>
            {
                { "level_id", levelId },
                { "lives_remaining", livesRemaining }
            });
        }

        public void LogReviveOffered(int levelId)
        {
            LogEvent("revive_offered", new Dictionary<string, object>
            {
                { "level_id", levelId }
            });
        }

        public void LogReviveAccepted(int levelId)
        {
            LogEvent("revive_accepted", new Dictionary<string, object>
            {
                { "level_id", levelId }
            });
        }

        public void LogAdImpression(string adFormat, string network, double revenueUsd)
        {
            LogEvent("ad_impression", new Dictionary<string, object>
            {
                { "ad_format", adFormat },
                { "network", network },
                { "revenue", revenueUsd }
            });
        }

        public void LogSkinUnlocked(int skinId, string method)
        {
            LogEvent("skin_unlocked", new Dictionary<string, object>
            {
                { "skin_id", skinId },
                { "method", method }
            });
        }

        public void LogRewardedOfferShown(string placement)
        {
            LogEvent("rewarded_offer_shown", new Dictionary<string, object>
            {
                { "placement", placement }
            });
        }

        public void LogRewardedCompleted(string placement)
        {
            LogEvent("rewarded_completed", new Dictionary<string, object>
            {
                { "placement", placement }
            });
        }

        private static void LogEvent(string eventName, Dictionary<string, object> parameters = null)
        {
            // FirebaseAnalytics.LogEvent wires here once Firebase Unity SDK is imported in Prompt 5.
            if (parameters == null || parameters.Count == 0)
            {
                Debug.Log($"[Analytics] {eventName}");
                return;
            }

            var parts = new List<string>(parameters.Count);
            foreach (var kv in parameters)
            {
                parts.Add($"{kv.Key}={kv.Value}");
            }
            Debug.Log($"[Analytics] {eventName} ({string.Join(", ", parts)})");
        }
    }
}
