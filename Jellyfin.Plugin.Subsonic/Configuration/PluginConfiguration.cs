using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.Subsonic.Configuration;

public class PluginConfiguration : BasePluginConfiguration
{
    /// <summary>
    /// Gets or sets a value indicating whether Subsonic auth is verified against
    /// Jellyfin credentials. Subsonic clients send a salted one-way token of the
    /// password, so it must be verifiable server-side.
    /// </summary>
    public bool UseJellyfinAuth { get; set; } = true;
}
