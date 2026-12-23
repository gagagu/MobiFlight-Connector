using System.Runtime.Serialization;

namespace MobiFlight.BrowserMessages.Incoming
{

    public enum PresetType
    {
        [EnumMember(Value = "prosim")]
        PROSIM,
        [EnumMember(Value = "vjoy")]
        VJOY,
        [EnumMember(Value = "starcitizen")]
        STARCITIZEN,
        [EnumMember(Value = "starcitizen-actions")]
        STARCITIZEN_ACTIONS
    }
    public class CommandRefreshPresets
    {
        public PresetType type;
    }
}