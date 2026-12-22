namespace MobiFlight.StarCitizen
{
    /// <summary>
    /// Describes one selectable value of the Star Citizen telemetry frame.
    /// The list is built from the telemetry schema, so it always matches the
    /// schema version MobiFlight was compiled against.
    /// </summary>
    public class StarCitizenFieldDefinition
    {
        public const string TypeNumber = "number";
        public const string TypeBool = "bool";
        public const string TypeEnum = "enum";
        public const string TypeString = "string";
        public const string TypeCount = "count";
        public const string TypePresence = "presence";

        /// <summary>Field path, e.g. "vehicle.state.flight.state.gear".</summary>
        public string Path { get; set; } = "";

        /// <summary>One of the Type* constants.</summary>
        public string DataType { get; set; } = TypeNumber;

        /// <summary>For enums: the numeric values and their names, e.g. "1 = RETRACTED, 3 = DEPLOYED".</summary>
        public string Description { get; set; } = "";
    }
}
