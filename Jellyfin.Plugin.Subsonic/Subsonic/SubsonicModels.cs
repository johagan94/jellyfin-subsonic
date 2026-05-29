using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Audio;

namespace Jellyfin.Plugin.Subsonic;

/// <summary>
/// Maps Jellyfin library items to OpenSubsonic XML element shapes. Shapes follow
/// the published OpenSubsonic spec (an interface), not any GPL implementation.
/// </summary>
public static class SubsonicModels
{
    public static XElement Artist(BaseItem artist, int albumCount)
        => SubsonicResponse.El(
            "artist",
            new XAttribute("id", artist.Id.ToString("N")),
            new XAttribute("name", artist.Name ?? string.Empty),
            new XAttribute("coverArt", artist.Id.ToString("N")),
            new XAttribute("albumCount", albumCount));

    public static XElement Album(BaseItem album, int songCount, long durationSec)
    {
        var el = SubsonicResponse.El(
            "album",
            new XAttribute("id", album.Id.ToString("N")),
            new XAttribute("name", album.Name ?? string.Empty),
            new XAttribute("coverArt", album.Id.ToString("N")),
            new XAttribute("songCount", songCount),
            new XAttribute("duration", durationSec),
            new XAttribute("created", album.DateCreated.ToString("yyyy-MM-ddTHH:mm:ss.000Z")),
            new XAttribute("type", "music"));

        var musicAlbum = album as MusicAlbum;
        var albumArtist = musicAlbum?.AlbumArtists?.FirstOrDefault();
        if (string.IsNullOrEmpty(albumArtist))
        {
            albumArtist = musicAlbum?.Artists?.FirstOrDefault();
        }

        if (!string.IsNullOrEmpty(albumArtist))
        {
            el.Add(new XAttribute("artist", albumArtist));
        }

        if (album.ProductionYear is int year)
        {
            el.Add(new XAttribute("year", year));
        }

        var genre = album.Genres?.FirstOrDefault();
        if (!string.IsNullOrEmpty(genre))
        {
            el.Add(new XAttribute("genre", genre));
        }

        return el;
    }

    public static XElement Song(BaseItem item, string elementName = "song")
    {
        var suffix = (item.Container ?? Path.GetExtension(item.Path ?? string.Empty).TrimStart('.')).ToLowerInvariant();
        var durationSec = item.RunTimeTicks is long ticks ? ticks / TimeSpan.TicksPerSecond : 0;
        var audio = item as Audio;

        var el = SubsonicResponse.El(
            elementName,
            new XAttribute("id", item.Id.ToString("N")),
            new XAttribute("parent", item.ParentId.ToString("N")),
            new XAttribute("isDir", "false"),
            new XAttribute("title", item.Name ?? string.Empty),
            new XAttribute("album", audio?.Album ?? string.Empty),
            new XAttribute("artist", audio?.Artists?.FirstOrDefault() ?? string.Empty),
            new XAttribute("coverArt", item.Id.ToString("N")),
            new XAttribute("duration", durationSec),
            new XAttribute("albumId", item.ParentId.ToString("N")),
            new XAttribute("type", "music"));

        if (item.IndexNumber is int track)
        {
            el.Add(new XAttribute("track", track));
        }

        if (item.ParentIndexNumber is int disc)
        {
            el.Add(new XAttribute("discNumber", disc));
        }

        if (item.ProductionYear is int year)
        {
            el.Add(new XAttribute("year", year));
        }

        var genre = item.Genres?.FirstOrDefault();
        if (!string.IsNullOrEmpty(genre))
        {
            el.Add(new XAttribute("genre", genre));
        }

        if (!string.IsNullOrEmpty(suffix))
        {
            el.Add(new XAttribute("suffix", suffix));
            el.Add(new XAttribute("contentType", Mime(suffix)));
        }

        try
        {
            if (!string.IsNullOrEmpty(item.Path) && File.Exists(item.Path))
            {
                el.Add(new XAttribute("size", new FileInfo(item.Path).Length));
            }
        }
        catch (IOException)
        {
            // size is optional
        }

        return el;
    }

    public static string Mime(string suffix) => suffix switch
    {
        "mp3" => "audio/mpeg",
        "flac" => "audio/flac",
        "ogg" or "oga" => "audio/ogg",
        "opus" => "audio/opus",
        "m4a" or "aac" => "audio/mp4",
        "wav" => "audio/wav",
        "wma" => "audio/x-ms-wma",
        _ => "audio/" + suffix,
    };
}
