using System.Xml;

namespace MobiFlight.StarCitizen
{
    /// <summary>
    /// A value of the Star Citizen telemetry frame, addressed by its field path,
    /// e.g. "vehicle.state.flight.instruments.speed".
    /// See <see cref="StarCitizenFieldResolver"/> for the path syntax.
    /// </summary>
    public class StarCitizenField
    {
        public const string XmlType = "StarCitizenField";

        public string Path { get; set; } = "";

        public object Clone()
        {
            return new StarCitizenField
            {
                Path = Path
            };
        }

        public void ReadXml(XmlReader reader)
        {
            Path = reader["path"] ?? "";
        }

        public void WriteXml(XmlWriter writer)
        {
            writer.WriteAttributeString("type", XmlType);
            writer.WriteAttributeString("path", Path);
        }

        public override bool Equals(object obj)
        {
            return obj is StarCitizenField other && Path == other.Path;
        }

        public override int GetHashCode()
        {
            return (Path ?? "").GetHashCode();
        }
    }
}
