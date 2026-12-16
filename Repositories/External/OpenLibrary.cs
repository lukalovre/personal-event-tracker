using System;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Repositories;

namespace EventTracker.Repositories.External;

public static class OpenLibrary
{
    public static string UrlIdentifier => "openlibrary.org";

    private static readonly HttpClient HttpClient = new();

    static OpenLibrary()
    {
        HttpClient.DefaultRequestHeaders.UserAgent.ParseAdd("PersonalEventTracker/1.0");
    }

    internal static async Task<OpenLibraryItem> GetOpenLibraryItem<T>(string url)
    {
        var (entryType, identifier) = GetEntryIdentifier(url);
        var entryUrl = $"https://openlibrary.org/{entryType}/{identifier}.json";
        var entry = await HttpClient.GetFromJsonAsync<OpenLibraryEntry>(entryUrl)
            ?? throw new JsonException("Open Library returned an empty book response.");

        if (string.IsNullOrWhiteSpace(entry.Title))
        {
            throw new InvalidOperationException("Open Library returned book data without a title.");
        }

        var authorKeys = entry.Authors?
            .Select(author => GetAuthorIdentifier(author.Author?.Key ?? author.Key))
            .Where(identifier => identifier is not null)
            .Select(identifier => identifier!)
            .Distinct(StringComparer.Ordinal)
            .ToArray() ?? [];
        var authors = await Task.WhenAll(authorKeys.Select(GetAuthorName));
        var author = string.Join(", ", authors.Where(name => !string.IsNullOrWhiteSpace(name)));
        var year = GetYear(entry.PublishDate ?? entry.FirstPublishDate);

        var imageUrl = entry.Covers?.FirstOrDefault(coverId => coverId > 0) is int coverId
            ? $"https://covers.openlibrary.org/b/id/{coverId}-L.jpg"
            : string.Empty;
        await HtmlHelper.DownloadPNG<T>(imageUrl, Paths.GetTempPath<T>());

        return new OpenLibraryItem(
            entry.Title.Trim(),
            author,
            year,
            $"https://openlibrary.org/{entryType}/{identifier}");
    }

    private static async Task<string> GetAuthorName(string authorKey)
    {
        var author = await HttpClient.GetFromJsonAsync<OpenLibraryAuthor>(
            $"https://openlibrary.org/authors/{authorKey}.json")
            ?? throw new JsonException("Open Library returned an empty author response.");

        return author.Name?.Trim() ?? string.Empty;
    }

    private static (string EntryType, string Identifier) GetEntryIdentifier(string url)
    {
        var candidate = url;
        if (!candidate.Contains("://", StringComparison.Ordinal))
        {
            candidate = $"https://{candidate}";
        }

        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || !(uri.Host.Equals("openlibrary.org", StringComparison.OrdinalIgnoreCase)
                || uri.Host.Equals("www.openlibrary.org", StringComparison.OrdinalIgnoreCase)))
        {
            throw new ArgumentException("Enter an Open Library book or work URL.", nameof(url));
        }

        var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        for (var index = 0; index < segments.Length - 1; index++)
        {
            var entryType = segments[index].ToLowerInvariant();
            if (entryType is not ("books" or "works"))
            {
                continue;
            }

            var identifier = segments[index + 1];
            if (identifier.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                identifier = identifier[..^5];
            }

            var expectedSuffix = entryType == "books" ? 'M' : 'W';
            if (IsOpenLibraryIdentifier(identifier, expectedSuffix))
            {
                return (entryType, identifier);
            }
        }

        throw new ArgumentException("The Open Library URL must point to a book or work.", nameof(url));
    }

    private static bool IsOpenLibraryIdentifier(string identifier, char suffix)
    {
        return identifier.Length > 3
            && identifier.StartsWith("OL", StringComparison.OrdinalIgnoreCase)
            && char.ToUpperInvariant(identifier[^1]) == suffix
            && identifier[2..^1].All(char.IsAsciiDigit);
    }

    private static string? GetAuthorIdentifier(string? key)
    {
        if (key is null)
        {
            return null;
        }

        var identifier = key.Split('/', StringSplitOptions.RemoveEmptyEntries).LastOrDefault();
        return identifier is not null && IsOpenLibraryIdentifier(identifier, 'A')
            ? identifier
            : null;
    }

    private static int GetYear(string? date)
    {
        if (string.IsNullOrWhiteSpace(date))
        {
            return 0;
        }

        var yearMatch = Regex.Match(date, @"\d{4}");
        return yearMatch.Success && int.TryParse(yearMatch.Value, out var year) ? year : 0;
    }

    private sealed class OpenLibraryEntry
    {
        [JsonPropertyName("title")]
        public string? Title { get; init; }

        [JsonPropertyName("publish_date")]
        public string? PublishDate { get; init; }

        [JsonPropertyName("first_publish_date")]
        public string? FirstPublishDate { get; init; }

        [JsonPropertyName("covers")]
        public int[]? Covers { get; init; }

        [JsonPropertyName("authors")]
        public OpenLibraryAuthorReference[]? Authors { get; init; }
    }

    private sealed class OpenLibraryAuthorReference
    {
        [JsonPropertyName("key")]
        public string? Key { get; init; }

        [JsonPropertyName("author")]
        public OpenLibraryAuthorKey? Author { get; init; }
    }

    private sealed class OpenLibraryAuthorKey
    {
        [JsonPropertyName("key")]
        public string? Key { get; init; }
    }

    private sealed class OpenLibraryAuthor
    {
        [JsonPropertyName("name")]
        public string? Name { get; init; }
    }
}

internal sealed record OpenLibraryItem(string Title, string Author, int Year, string Link);
