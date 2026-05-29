using System;
using System.Linq;
using System.Xml.Linq;
using Jellyfin.Data.Enums;
using Jellyfin.Database.Implementations.Enums;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using JfUser = Jellyfin.Database.Implementations.Entities.User;

namespace Jellyfin.Plugin.Subsonic.Controllers;

/// <summary>
/// Subsonic / OpenSubsonic REST endpoints, served under <c>/rest</c>. Subsonic
/// carries its own auth in query parameters, so the controller is anonymous to
/// Jellyfin and validates credentials itself.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("rest")]
[Produces("application/xml", "application/json")]
public class SubsonicController : ControllerBase
{
    private readonly IUserManager _userManager;
    private readonly ILibraryManager _libraryManager;

    public SubsonicController(IUserManager userManager, ILibraryManager libraryManager)
    {
        _userManager = userManager;
        _libraryManager = libraryManager;
    }

    // ── System ────────────────────────────────────────────────────────────

    [HttpGet("ping")]
    [HttpGet("ping.view")]
    [HttpPost("ping")]
    [HttpPost("ping.view")]
    public ContentResult Ping([FromQuery] string? f)
    {
        var auth = SubsonicAuth.Authenticate(Request.Query, _userManager);
        return auth.Ok ? Ok(null, f) : Fail(auth, f);
    }

    [HttpGet("getLicense")]
    [HttpGet("getLicense.view")]
    public ContentResult GetLicense([FromQuery] string? f)
    {
        var auth = SubsonicAuth.Authenticate(Request.Query, _userManager);
        return auth.Ok
            ? Ok(SubsonicResponse.El("license", new XAttribute("valid", "true")), f)
            : Fail(auth, f);
    }

    // ── Browsing ──────────────────────────────────────────────────────────

    [HttpGet("getMusicFolders")]
    [HttpGet("getMusicFolders.view")]
    public ContentResult GetMusicFolders([FromQuery] string? f)
    {
        var auth = SubsonicAuth.Authenticate(Request.Query, _userManager);
        if (!auth.Ok)
        {
            return Fail(auth, f);
        }

        return Ok(
            SubsonicResponse.El(
                "musicFolders",
                SubsonicResponse.El("musicFolder", new XAttribute("id", "1"), new XAttribute("name", "Music"))),
            f);
    }

    [HttpGet("getArtists")]
    [HttpGet("getArtists.view")]
    public ContentResult GetArtists([FromQuery] string? f)
    {
        if (Guard(out var user, out var fail, f))
        {
            return fail!;
        }

        var artists = _libraryManager.GetItemList(new InternalItemsQuery(user)
        {
            IncludeItemTypes = new[] { BaseItemKind.MusicArtist },
            Recursive = true,
        });

        var artistsEl = SubsonicResponse.El("artists", new XAttribute("ignoredArticles", "The El La Los Las Le Les"));
        foreach (var group in artists
            .GroupBy(a => IndexLetter(a.Name))
            .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase))
        {
            var indexEl = SubsonicResponse.El("index", new XAttribute("name", group.Key));
            foreach (var artist in group.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase))
            {
                indexEl.Add(SubsonicModels.Artist(artist, AlbumCount(user, artist.Id)));
            }

            artistsEl.Add(indexEl);
        }

        return Ok(artistsEl, f);
    }

    [HttpGet("getArtist")]
    [HttpGet("getArtist.view")]
    public ContentResult GetArtist([FromQuery] string? id, [FromQuery] string? f)
    {
        if (Guard(out var user, out var fail, f))
        {
            return fail!;
        }

        var artist = GetById(id);
        if (artist is null)
        {
            return Fail(70, "Artist not found.", f);
        }

        var albums = _libraryManager.GetItemList(new InternalItemsQuery(user)
        {
            IncludeItemTypes = new[] { BaseItemKind.MusicAlbum },
            ArtistIds = new[] { artist.Id },
            Recursive = true,
            OrderBy = new[] { (ItemSortBy.ProductionYear, SortOrder.Descending), (ItemSortBy.SortName, SortOrder.Ascending) },
        });

        var artistEl = SubsonicModels.Artist(artist, albums.Count);
        foreach (var album in albums)
        {
            artistEl.Add(SubsonicModels.Album(album, SongCount(user, album.Id), 0));
        }

        return Ok(artistEl, f);
    }

    [HttpGet("getAlbum")]
    [HttpGet("getAlbum.view")]
    public ContentResult GetAlbum([FromQuery] string? id, [FromQuery] string? f)
    {
        if (Guard(out var user, out var fail, f))
        {
            return fail!;
        }

        var album = GetById(id);
        if (album is null)
        {
            return Fail(70, "Album not found.", f);
        }

        var songs = _libraryManager.GetItemList(new InternalItemsQuery(user)
        {
            IncludeItemTypes = new[] { BaseItemKind.Audio },
            ParentId = album.Id,
            Recursive = true,
            OrderBy = new[] { (ItemSortBy.ParentIndexNumber, SortOrder.Ascending), (ItemSortBy.IndexNumber, SortOrder.Ascending) },
        });

        long totalDuration = songs.Sum(s => (s.RunTimeTicks ?? 0) / TimeSpan.TicksPerSecond);
        var albumEl = SubsonicModels.Album(album, songs.Count, totalDuration);
        foreach (var song in songs)
        {
            albumEl.Add(SubsonicModels.Song(song));
        }

        return Ok(albumEl, f);
    }

    [HttpGet("getAlbumList2")]
    [HttpGet("getAlbumList2.view")]
    public ContentResult GetAlbumList2(
        [FromQuery] string? type,
        [FromQuery] int size,
        [FromQuery] int offset,
        [FromQuery] string? f)
    {
        if (Guard(out var user, out var fail, f))
        {
            return fail!;
        }

        var (sortBy, order) = type switch
        {
            "newest" => (ItemSortBy.DateCreated, SortOrder.Descending),
            "recent" => (ItemSortBy.DatePlayed, SortOrder.Descending),
            "frequent" => (ItemSortBy.PlayCount, SortOrder.Descending),
            "random" => (ItemSortBy.Random, SortOrder.Ascending),
            _ => (ItemSortBy.SortName, SortOrder.Ascending),
        };

        var albums = _libraryManager.GetItemList(new InternalItemsQuery(user)
        {
            IncludeItemTypes = new[] { BaseItemKind.MusicAlbum },
            Recursive = true,
            OrderBy = new[] { (sortBy, order) },
            Limit = size > 0 ? size : 50,
            StartIndex = offset > 0 ? offset : 0,
        });

        var listEl = SubsonicResponse.El("albumList2");
        foreach (var album in albums)
        {
            listEl.Add(SubsonicModels.Album(album, SongCount(user, album.Id), 0));
        }

        return Ok(listEl, f);
    }

    [HttpGet("getSong")]
    [HttpGet("getSong.view")]
    public ContentResult GetSong([FromQuery] string? id, [FromQuery] string? f)
    {
        if (Guard(out _, out var fail, f))
        {
            return fail!;
        }

        var song = GetById(id);
        return song is null
            ? Fail(70, "Song not found.", f)
            : Ok(SubsonicModels.Song(song), f);
    }

    [HttpGet("search3")]
    [HttpGet("search3.view")]
    public ContentResult Search3(
        [FromQuery] string? query,
        [FromQuery] int artistCount,
        [FromQuery] int albumCount,
        [FromQuery] int songCount,
        [FromQuery] string? f)
    {
        if (Guard(out var user, out var fail, f))
        {
            return fail!;
        }

        var term = query ?? string.Empty;
        var resultEl = SubsonicResponse.El("searchResult3");

        foreach (var artist in Search(user, BaseItemKind.MusicArtist, term, artistCount > 0 ? artistCount : 20))
        {
            resultEl.Add(SubsonicModels.Artist(artist, AlbumCount(user, artist.Id)));
        }

        foreach (var album in Search(user, BaseItemKind.MusicAlbum, term, albumCount > 0 ? albumCount : 20))
        {
            resultEl.Add(SubsonicModels.Album(album, SongCount(user, album.Id), 0));
        }

        foreach (var song in Search(user, BaseItemKind.Audio, term, songCount > 0 ? songCount : 50))
        {
            resultEl.Add(SubsonicModels.Song(song));
        }

        return Ok(resultEl, f);
    }

    // ── Media ─────────────────────────────────────────────────────────────

    [HttpGet("stream")]
    [HttpGet("stream.view")]
    public IActionResult Stream([FromQuery] string? id, [FromQuery] string? f)
    {
        var auth = SubsonicAuth.Authenticate(Request.Query, _userManager);
        if (!auth.Ok)
        {
            return Fail(auth, f);
        }

        var item = GetById(id);
        if (item is null || string.IsNullOrEmpty(item.Path) || !System.IO.File.Exists(item.Path))
        {
            return Fail(70, "Song not found.", f);
        }

        var suffix = (item.Container ?? System.IO.Path.GetExtension(item.Path).TrimStart('.')).ToLowerInvariant();
        return PhysicalFile(item.Path, SubsonicModels.Mime(suffix), enableRangeProcessing: true);
    }

    [HttpGet("getCoverArt")]
    [HttpGet("getCoverArt.view")]
    public IActionResult GetCoverArt([FromQuery] string? id, [FromQuery] string? f)
    {
        var auth = SubsonicAuth.Authenticate(Request.Query, _userManager);
        if (!auth.Ok)
        {
            return Fail(auth, f);
        }

        var item = GetById(id);
        var imgPath = item?.PrimaryImagePath;
        if (string.IsNullOrEmpty(imgPath) || !System.IO.File.Exists(imgPath))
        {
            return Fail(70, "Cover art not found.", f);
        }

        var ext = System.IO.Path.GetExtension(imgPath).TrimStart('.').ToLowerInvariant();
        var mime = ext switch
        {
            "png" => "image/png",
            "webp" => "image/webp",
            "gif" => "image/gif",
            _ => "image/jpeg",
        };
        return PhysicalFile(imgPath, mime);
    }

    [HttpGet("scrobble")]
    [HttpGet("scrobble.view")]
    public ContentResult Scrobble([FromQuery] string? f)
    {
        // Acknowledged; play-count write-back is a follow-up.
        var auth = SubsonicAuth.Authenticate(Request.Query, _userManager);
        return auth.Ok ? Ok(null, f) : Fail(auth, f);
    }

    [HttpGet("getPlaylists")]
    [HttpGet("getPlaylists.view")]
    public ContentResult GetPlaylists([FromQuery] string? f)
    {
        // Stub: returns an empty list so clients' playlist views load cleanly.
        var auth = SubsonicAuth.Authenticate(Request.Query, _userManager);
        return auth.Ok ? Ok(SubsonicResponse.El("playlists"), f) : Fail(auth, f);
    }

    // ── Helpers ─────────────────────────────────────────────────────────────

    private System.Collections.Generic.IReadOnlyList<BaseItem> Search(JfUser user, BaseItemKind kind, string term, int limit)
        => _libraryManager.GetItemList(new InternalItemsQuery(user)
        {
            IncludeItemTypes = new[] { kind },
            SearchTerm = term,
            Recursive = true,
            Limit = limit,
        });

    private int AlbumCount(JfUser user, Guid artistId)
        => _libraryManager.GetCount(new InternalItemsQuery(user)
        {
            IncludeItemTypes = new[] { BaseItemKind.MusicAlbum },
            ArtistIds = new[] { artistId },
            Recursive = true,
        });

    private int SongCount(JfUser user, Guid albumId)
        => _libraryManager.GetCount(new InternalItemsQuery(user)
        {
            IncludeItemTypes = new[] { BaseItemKind.Audio },
            ParentId = albumId,
            Recursive = true,
        });

    private BaseItem? GetById(string? id)
        => Guid.TryParse(id, out var guid) ? _libraryManager.GetItemById(guid) : null;

    private static string IndexLetter(string? name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return "#";
        }

        var c = char.ToUpperInvariant(name[0]);
        return char.IsLetter(c) ? c.ToString() : "#";
    }

    /// <summary>Authenticate and resolve the Jellyfin user; returns true if it should short-circuit.</summary>
    private bool Guard(out JfUser user, out ContentResult? fail, string? f)
    {
        user = null!;
        var auth = SubsonicAuth.Authenticate(Request.Query, _userManager);
        if (!auth.Ok)
        {
            fail = Fail(auth, f);
            return true;
        }

        user = _userManager.GetUserByName(Plugin.Instance!.Configuration.Username)!;
        fail = null;
        return false;
    }

    private ContentResult Ok(XElement? body, string? f)
        => SubsonicResponse.Render(SubsonicResponse.Ok(body), f);

    private ContentResult Fail(SubsonicAuth.AuthResult auth, string? f)
        => SubsonicResponse.Render(SubsonicResponse.Error(auth.ErrorCode, auth.ErrorMessage), f);

    private ContentResult Fail(int code, string message, string? f)
        => SubsonicResponse.Render(SubsonicResponse.Error(code, message), f);
}
