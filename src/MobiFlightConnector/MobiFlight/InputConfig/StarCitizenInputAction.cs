using MobiFlight.StarCitizen;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Xml;

namespace MobiFlight.InputConfig
{
    /// <summary>
    /// Triggers a Star Citizen game action, e.g. "v_deploy_landing_system", through the game's telemetry service.
    /// </summary>
    /// <remarks>
    /// The licence of the telemetry service allows only actions the player starts deliberately,
    /// e.g. with a button. That is why this action does nothing right after "Retrigger switches":
    /// a retrigger replays every switch position at once, without the player touching anything.
    /// </remarks>
    public class StarCitizenInputAction : InputAction, ICloneable
    {
        new public const string Label = "Star Citizen";
        public const string TYPE = "StarCitizenInputAction";

        /// <summary>
        /// How long after a retrigger the action stays silent. Firmware and joysticks answer within this time.
        /// </summary>
        public static readonly TimeSpan RetriggerQuietTime = TimeSpan.FromSeconds(3);

        /// <summary>Action id from the game's list, e.g. "v_deploy_landing_system".</summary>
        public string ActionName { get; set; } = "";

        /// <summary>0 for a tap, otherwise how long a holdable action is held (the game allows up to 10 s).</summary>
        public uint HoldMs { get; set; } = 0;

        public override object Clone()
        {
            return new StarCitizenInputAction
            {
                ActionName = ActionName,
                HoldMs = HoldMs
            };
        }

        public override void ReadXml(XmlReader reader)
        {
            ActionName = reader.GetAttribute("actionName") ?? "";

            var hold = reader.GetAttribute("holdMs");
            HoldMs = uint.TryParse(hold, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0;

            reader.Read();
        }

        public override void WriteXml(XmlWriter writer)
        {
            writer.WriteAttributeString("type", TYPE);
            writer.WriteAttributeString("actionName", ActionName);
            writer.WriteAttributeString("holdMs", HoldMs.ToString(CultureInfo.InvariantCulture));
        }

        public override void execute(
            CacheCollection cacheCollection,
            InputEventArgs args,
            List<ConfigRefValue> configRefs)
        {
            if (string.IsNullOrWhiteSpace(ActionName)) return;

            var cache = cacheCollection?.starCitizenCache;
            if (cache == null || !cache.IsConnected()) return;

            if (DateTime.Now - RetriggerInputAction.LastExecution < RetriggerQuietTime)
            {
                Log.Instance.log($"Star Citizen: action \"{ActionName}\" skipped, switches were just retriggered.", LogSeverity.Debug);
                return;
            }

            cache.TriggerAction(ActionName, HoldMs);
        }

        public override bool Equals(object obj)
        {
            return obj is StarCitizenInputAction other &&
                   ActionName == other.ActionName &&
                   HoldMs == other.HoldMs;
        }

        public override int GetHashCode()
        {
            return (ActionName ?? "").GetHashCode() ^ HoldMs.GetHashCode();
        }
    }
}
