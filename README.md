# Jellyfin Subsonic

An **OpenSubsonic-compatible API** plugin for Jellyfin, so Subsonic clients
(Amperfy, Symfonium, substreamer, …) can browse and stream a Jellyfin music
library.

## Status

Early scaffold (0.1.0): plugin skeleton, response envelope (XML + JSON), and
`ping` / `getLicense`. Endpoint coverage is being built out from the
[OpenSubsonic spec](https://opensubsonic.netlify.app/).

## License & provenance

MIT licensed. This is an **independent, clean-room implementation written from
the OpenSubsonic specification** — it does not derive from, and contains no code
from, the GPL-licensed JellySonic or other implementations. The prior projects
were used only as behavioural references for the (spec-defined) API surface.

## Building

Requires the .NET 8 SDK (or build via the `mcr.microsoft.com/dotnet/sdk:8.0`
container). Targets Jellyfin 10.11.x.

```
dotnet publish Jellyfin.Plugin.Subsonic -c Release
```

Copy the resulting `Jellyfin.Plugin.Subsonic.dll` into a `plugins/Subsonic`
folder in your Jellyfin config directory and restart.
