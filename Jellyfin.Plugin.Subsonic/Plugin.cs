using System;
using System.Collections.Generic;
using Jellyfin.Plugin.Subsonic.Configuration;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace Jellyfin.Plugin.Subsonic;

/// <summary>
/// Subsonic / OpenSubsonic API plugin for Jellyfin. MIT licensed; implemented
/// independently from the OpenSubsonic specification (no GPL sources used).
/// </summary>
public class Plugin : BasePlugin<PluginConfiguration>, IHasWebPages
{
    public Plugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer)
        : base(applicationPaths, xmlSerializer)
    {
        Instance = this;
    }

    /// <inheritdoc />
    public override string Name => "Subsonic";

    /// <inheritdoc />
    public override Guid Id => Guid.Parse("96cb114b-67aa-4edb-9896-ba00e4da29ad");

    /// <inheritdoc />
    public override string Description => "OpenSubsonic-compatible API for Jellyfin music clients.";

    public static Plugin? Instance { get; private set; }

    /// <inheritdoc />
    public IEnumerable<PluginPageInfo> GetPages()
    {
        yield return new PluginPageInfo
        {
            Name = Name,
            EmbeddedResourcePath = GetType().Namespace + ".Configuration.configPage.html",
        };
    }
}
