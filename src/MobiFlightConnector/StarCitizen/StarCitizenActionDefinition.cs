namespace MobiFlight.StarCitizen
{
    /// <summary>
    /// A game action that the running game lets clients trigger, e.g. "v_deploy_landing_system".
    /// The list comes from the game (ListTriggerableActions), not from the telemetry schema.
    /// </summary>
    public class StarCitizenActionDefinition
    {
        /// <summary>Stable engine action id, e.g. "v_deploy_landing_system".</summary>
        public string Name { get; set; } = "";

        /// <summary>Category the game reports, e.g. "spaceship_general".</summary>
        public string Category { get; set; } = "";

        /// <summary>Whether the action may be held for a number of milliseconds.</summary>
        public bool Holdable { get; set; }
    }
}
