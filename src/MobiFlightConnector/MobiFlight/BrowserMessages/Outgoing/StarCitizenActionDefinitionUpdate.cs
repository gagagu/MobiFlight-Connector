using MobiFlight.StarCitizen;

namespace MobiFlight.BrowserMessages.Outgoing
{
    /// <summary>
    /// The game actions the running Star Citizen client accepts, for the input action of the config wizard.
    /// Empty while not connected or while "Game Telemetry Actions" is turned off in the game.
    /// </summary>
    public class StarCitizenActionDefinitionUpdate
    {
        public StarCitizenActionDefinition[] Actions { get; set; } = new StarCitizenActionDefinition[0];
    }
}
