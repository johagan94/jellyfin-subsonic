using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Xml.Linq;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.Subsonic;

/// <summary>
/// Builds the &lt;subsonic-response&gt; envelope and renders it as XML (default)
/// or JSON per the Subsonic <c>f</c> parameter. Shapes follow the OpenSubsonic
/// specification (an open interface), not any GPL implementation.
/// </summary>
public static class SubsonicResponse
{
    public const string ApiVersion = "1.16.1";
    public const string ServerType = "jellyfin-subsonic";

    private static readonly XNamespace _ns = "http://subsonic.org/restapi";

    /// <summary>Build an OK envelope, optionally carrying a single body element.</summary>
    public static XElement Ok(XElement? body = null) => Envelope("ok", body);

    /// <summary>Build a failed envelope carrying a Subsonic error element.</summary>
    public static XElement Error(int code, string message)
    {
        var err = new XElement(
            _ns + "error",
            new XAttribute("code", code),
            new XAttribute("message", message));
        return Envelope("failed", err);
    }

    /// <summary>Helper to create a namespaced child element.</summary>
    public static XElement El(string name, params object[] content) => new XElement(_ns + name, content);

    private static XElement Envelope(string status, XElement? body)
    {
        var version = typeof(SubsonicResponse).Assembly.GetName().Version?.ToString() ?? "0.1.0";
        var root = new XElement(
            _ns + "subsonic-response",
            new XAttribute("status", status),
            new XAttribute("version", ApiVersion),
            new XAttribute("type", ServerType),
            new XAttribute("serverVersion", version));
        if (body is not null)
        {
            root.Add(body);
        }

        return root;
    }

    /// <summary>Render the envelope honoring the request's <c>f</c> format (xml default, json).</summary>
    public static ContentResult Render(XElement envelope, string? format)
    {
        if (string.Equals(format, "json", StringComparison.OrdinalIgnoreCase))
        {
            return new ContentResult
            {
                Content = ToJson(envelope),
                ContentType = "application/json; charset=utf-8",
                StatusCode = 200,
            };
        }

        return new ContentResult
        {
            Content = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" + envelope.ToString(SaveOptions.DisableFormatting),
            ContentType = "application/xml; charset=utf-8",
            StatusCode = 200,
        };
    }

    // Subsonic JSON nests the root under a "subsonic-response" key. Attributes
    // become string properties; repeated child elements become arrays.
    private static string ToJson(XElement root)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
        {
            writer.WriteStartObject();
            writer.WritePropertyName("subsonic-response");
            WriteElement(writer, root);
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private static void WriteElement(Utf8JsonWriter writer, XElement element)
    {
        writer.WriteStartObject();

        foreach (var attr in element.Attributes())
        {
            writer.WriteString(attr.Name.LocalName, attr.Value);
        }

        foreach (var group in element.Elements().GroupBy(e => e.Name.LocalName))
        {
            var items = group.ToList();
            if (items.Count > 1)
            {
                writer.WritePropertyName(group.Key);
                writer.WriteStartArray();
                foreach (var item in items)
                {
                    WriteElement(writer, item);
                }

                writer.WriteEndArray();
            }
            else
            {
                writer.WritePropertyName(group.Key);
                WriteElement(writer, items[0]);
            }
        }

        writer.WriteEndObject();
    }
}
