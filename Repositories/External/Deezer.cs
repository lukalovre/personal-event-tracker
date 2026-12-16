using System;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Repositories;

namespace EventTracker.Repositories.External;

public static class Deezer
{
    public static string UrlIdentifier => "deezer.com";

    private static readonly HttpClient HttpClient = new();

    internal static async Task<DeezerItem> GetDeezerAlbum<T>(string url)
    {
        var albumId = GetAlbumId(url);
        using var response = await HttpClient.GetAsync($"https://api.deezer.com/album/{albumId}");
        response.EnsureSuccessStatusCode();

        var album = await response.Content.ReadFromJsonAsync<DeezerAlbumResponse>()
            ?? throw new JsonException("Deezer returned an empty album response.");

        if (album.Error is not null)
        {
            throw new InvalidOperationException($"Deezer API error: {album.Error.Message}");
        }

        var artistNames = album.Contributors?
            .Where(contributor => string.Equals(contributor.Role, "Main", StringComparison.OrdinalIgnoreCase))
            .Select(contributor => contributor.Name?.Trim())
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var artist = artistNames is { Length: > 0 }
            ? string.Join(" & ", artistNames)
            : album.Artist?.Name;

        if (string.IsNullOrWhiteSpace(album.Title) || string.IsNullOrWhiteSpace(artist))
        {
            throw new InvalidOperationException("Deezer returned album data without a title or artist.");
        }

        var year = DateTime.TryParseExact(
            album.ReleaseDate,
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var releaseDate)
            ? releaseDate.Year
            : 0;
        var runtime = (int)Math.Round(album.Duration / 60d, MidpointRounding.AwayFromZero);

        var imageUrl = album.CoverXl ?? album.CoverBig ?? album.CoverMedium ?? string.Empty;
        await HtmlHelper.DownloadPNG<T>(imageUrl, Paths.GetTempPath<T>());

        return new DeezerItem(
            album.Title,
            artist,
            year,
            runtime,
            string.IsNullOrWhiteSpace(album.Link) ? url : album.Link);
    }

    private static string GetAlbumId(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || !(uri.Host.Equals("deezer.com", StringComparison.OrdinalIgnoreCase)
                || uri.Host.EndsWith(".deezer.com", StringComparison.OrdinalIgnoreCase)))
        {
            throw new ArgumentException("Enter a Deezer album URL.", nameof(url));
        }

        var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        for (var index = 0; index < segments.Length - 1; index++)
        {
            if (segments[index].Equals("album", StringComparison.OrdinalIgnoreCase)
                && long.TryParse(segments[index + 1], NumberStyles.None, CultureInfo.InvariantCulture, out var albumId)
                && albumId > 0)
            {
                return albumId.ToString(CultureInfo.InvariantCulture);
            }
        }

        throw new ArgumentException("The Deezer URL must point to an album.", nameof(url));
    }

    private sealed class DeezerAlbumResponse
    {
        [JsonPropertyName("title")]
        public string? Title { get; init; }

        [JsonPropertyName("link")]
        public string? Link { get; init; }

        [JsonPropertyName("cover_medium")]
        public string? CoverMedium { get; init; }

        [JsonPropertyName("cover_big")]
        public string? CoverBig { get; init; }

        [JsonPropertyName("cover_xl")]
        public string? CoverXl { get; init; }

        [JsonPropertyName("release_date")]
        public string? ReleaseDate { get; init; }

        [JsonPropertyName("duration")]
        public int Duration { get; init; }

        [JsonPropertyName("artist")]
        public DeezerArtist? Artist { get; init; }

        [JsonPropertyName("contributors")]
        public DeezerContributor[]? Contributors { get; init; }

        [JsonPropertyName("error")]
        public DeezerApiError? Error { get; init; }
    }

    private sealed class DeezerArtist
    {
        [JsonPropertyName("name")]
        public string? Name { get; init; }
    }

    private sealed class DeezerContributor
    {
        [JsonPropertyName("name")]
        public string? Name { get; init; }

        [JsonPropertyName("role")]
        public string? Role { get; init; }
    }

    private sealed class DeezerApiError
    {
        [JsonPropertyName("message")]
        public string? Message { get; init; }
    }
}

internal sealed record DeezerItem(string Title, string Artist, int Year, int Runtime, string Link);
