using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.Subsonic.Configuration;

public class PluginConfiguration : BasePluginConfiguration
{
    /// <summary>
    /// Gets or sets the Jellyfin username whose library is exposed over Subsonic.
    /// Subsonic clients must authenticate with this username.
    /// </summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the Subsonic password. Subsonic's salted-token auth requires
    /// the server to know the password, and Jellyfin only stores hashes — so a
    /// dedicated password is stored here. Keep it different from the Jellyfin
    /// password and serve the API over HTTPS / a trusted network.
    /// </summary>
    public string Password { get; set; } = string.Empty;
}
