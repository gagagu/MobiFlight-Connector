namespace MobiFlight.BrowserMessages.Incoming
{
    /// <summary>
    /// Stores the passphrase of the Star Citizen telemetry service.
    /// </summary>
    /// <remarks>
    /// The passphrase has a message of its own instead of being part of the settings:
    /// the settings travel back to the frontend and can be synced to the cloud, the
    /// passphrase must stay on this computer. It is never sent back to the frontend.
    /// </remarks>
    public class CommandStarCitizenPassphrase
    {
        public string Passphrase { get; set; }
    }
}
