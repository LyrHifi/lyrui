using LyrHifi.Ui.Models;

namespace LyrHifi.Ui.Services;

/// <summary>The saves of the connector the settings pages send.</summary>
public static class ConnectorSaves
{
    /// <summary>The connector as a save that keeps it as it is: the stored LMS password stays.</summary>
    /// <param name="connector">The connector.</param>
    /// <returns>The save.</returns>
    public static ConnectorUpdate Unchanged(this ConnectorSettings connector) =>
        new(
            connector.Kind,
            connector.ServerAddress,
            connector.Control switch
            {
                ControlSettings.Lms lms => new ControlUpdate.Lms(
                    lms.Port, lms.Credentials is { } user ? new CredentialsUpdate(user.Username) : null),
                ControlSettings.Roon roon => new ControlUpdate.Roon(roon.Host, roon.Port),
                _ => null,
            });
}
