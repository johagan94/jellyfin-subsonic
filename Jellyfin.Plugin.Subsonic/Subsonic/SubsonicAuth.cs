using System;
using System.Security.Cryptography;
using System.Text;
using MediaBrowser.Controller.Library;
using Microsoft.AspNetCore.Http;

namespace Jellyfin.Plugin.Subsonic;

/// <summary>
/// Validates Subsonic request credentials (per the OpenSubsonic auth scheme)
/// against the plugin's configured username/password. The resolved Jellyfin
/// user is fetched by the caller to avoid binding to Jellyfin's entity type.
/// </summary>
public static class SubsonicAuth
{
    /// <summary>Outcome of an auth attempt.</summary>
    public sealed class AuthResult
    {
        public bool Ok { get; init; }

        public int ErrorCode { get; init; }

        public string ErrorMessage { get; init; } = string.Empty;

        public static AuthResult Success { get; } = new() { Ok = true };

        public static AuthResult Fail(int code, string message)
            => new() { Ok = false, ErrorCode = code, ErrorMessage = message };
    }

    /// <summary>Authenticate a request from its Subsonic query parameters.</summary>
    public static AuthResult Authenticate(IQueryCollection query, IUserManager userManager)
    {
        var config = Plugin.Instance?.Configuration;
        if (config is null || string.IsNullOrEmpty(config.Username) || string.IsNullOrEmpty(config.Password))
        {
            return AuthResult.Fail(0, "Subsonic plugin not configured (set username/password in plugin settings).");
        }

        var u = query["u"].ToString();
        var p = query["p"].ToString();
        var t = query["t"].ToString();
        var s = query["s"].ToString();

        if (!string.Equals(u, config.Username, StringComparison.Ordinal))
        {
            return AuthResult.Fail(40, "Wrong username or password.");
        }

        var passwordOk = !string.IsNullOrEmpty(p)
            ? VerifyPassword(p, config.Password)
            : VerifyToken(t, s, config.Password);

        if (!passwordOk)
        {
            return AuthResult.Fail(40, "Wrong username or password.");
        }

        if (userManager.GetUserByName(config.Username) is null)
        {
            return AuthResult.Fail(40, "Configured Jellyfin user not found.");
        }

        return AuthResult.Success;
    }

    private static bool VerifyPassword(string provided, string expected)
    {
        if (provided.StartsWith("enc:", StringComparison.Ordinal))
        {
            provided = FromHex(provided[4..]);
        }

        return FixedTimeEquals(provided, expected);
    }

    private static bool VerifyToken(string token, string salt, string expected)
    {
        if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(salt))
        {
            return false;
        }

        // token = md5(password + salt)
        var bytes = MD5.HashData(Encoding.UTF8.GetBytes(expected + salt));
        var computed = Convert.ToHexString(bytes).ToLowerInvariant();
        return FixedTimeEquals(computed, token.ToLowerInvariant());
    }

    private static string FromHex(string hex)
    {
        try
        {
            return Encoding.UTF8.GetString(Convert.FromHexString(hex));
        }
        catch (FormatException)
        {
            return string.Empty;
        }
    }

    private static bool FixedTimeEquals(string a, string b)
        => CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(a),
            Encoding.UTF8.GetBytes(b));
}
