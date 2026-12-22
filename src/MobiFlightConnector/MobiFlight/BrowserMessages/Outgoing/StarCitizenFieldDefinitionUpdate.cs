using MobiFlight.StarCitizen;

namespace MobiFlight.BrowserMessages.Outgoing
{
    /// <summary>
    /// The values the Star Citizen telemetry offers, for the preset list of the config wizard.
    /// </summary>
    public class StarCitizenFieldDefinitionUpdate
    {
        public StarCitizenFieldDefinition[] Fields { get; set; } = new StarCitizenFieldDefinition[0];
    }
}
