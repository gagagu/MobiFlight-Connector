using System;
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

        /// <summary>
        /// The game actions the running game accepts. Empty until the game has sent the list,
        /// and while "Game Telemetry Actions" is turned off in the game.
        /// </summary>
        IList<StarCitizenActionDefinition> GetActionDefinitions();

        /// <summary>
        /// Raised when the list of game actions has changed, e.g. after connecting.
        /// </summary>
        event EventHandler ActionDefinitionsChanged;

        /// <summary>
        /// Asks the game for its list of actions again, e.g. after the player turned on
        /// "Game Telemetry Actions". The result arrives through ActionDefinitionsChanged.
        /// </summary>
        void RefreshActionDefinitions();

        /// <summary>
        /// Triggers a game action. Only for actions the player starts deliberately, e.g. with a
        /// button: the licence of the telemetry service forbids triggering actions from telemetry.
        /// Returns at once; the result is written to the log.
        /// </summary>
        /// <param name="actionName">Action id from the game's list, e.g. "v_deploy_landing_system".</param>
        /// <param name="holdMs">0 for a tap, otherwise how long to hold a holdable action (the game allows up to 10 s).</param>
        void TriggerAction(string actionName, uint holdMs);
    }
}
