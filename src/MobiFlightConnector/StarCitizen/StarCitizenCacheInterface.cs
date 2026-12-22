using System.Collections.Generic;

namespace MobiFlight.StarCitizen
{
    public interface StarCitizenCacheInterface : Base.CacheInterface
    {
        /// <summary>
        /// Reads a value of the latest telemetry frame.
        /// </summary>
        /// <param name="path">Field path, e.g. "vehicle.state.flight.instruments.speed".</param>
        /// <returns>
        /// A <see cref="double"/> for numbers, booleans (1/0) and enums (their number),
        /// a <see cref="string"/> for text. Never null: unknown paths and values the game
        /// currently does not send read as 0 (or an empty string).
        /// </returns>
        object ReadField(string path);

        /// <summary>
        /// All values the telemetry schema offers, for the preset list of the config wizard.
        /// </summary>
        IList<StarCitizenFieldDefinition> GetFieldDefinitions();
    }
}
