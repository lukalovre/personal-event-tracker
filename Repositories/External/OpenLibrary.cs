using System;
using System.IO;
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
    private const string EmailFileName = "openlibrary_email.txt";

    public static string UrlIdentifier => "openlibrary.org";

    private static readonly HttpClient HttpClient = new();

    internal static string GetContactEmail()
    {
        var path = GetEmailFilePath();
        return File.Exists(path) ? File.ReadAllText(path).Trim() : string.Empty;
    }

    internal static async Task SaveContactEmailAsync(string email)
    {
        Directory.CreateDirectory(Paths.APIKeys);
        await File.WriteAllTextAsync(GetEmailFilePath(), email.Trim());
    }

    internal static async Task<OpenLibraryItem> GetOpenLibraryItem<T>(string url)
    {
        var (entryType, identifier) = GetEntryIdentifier(url);
        var userAgent = GetUserAgent();
        var entryUrl = $"https://openlibrary.org/{entryType}/{identifier}.json";
        var entry = await GetFromOpenLibraryAsync<OpenLibraryEntry>(entryUrl, userAgent)
            ?? throw new JsonException("Open Library returned an empty book response.");

        var englishEdition = await GetEnglishEditionAsync(entryType, identifier, entry, userAgent);
        var selectedEntry = englishEdition?.Entry ?? entry;
        if (string.IsNullOrWhiteSpace(selectedEntry.Title))
        {
            throw new InvalidOperationException("Open Library returned book data without a title.");
        }

        var workIdentifier = entryType == "works" ? identifier : GetWorkIdentifier(entry);
        var workEntry = entryType == "works" ? entry : null;
        if (selectedEntry.Authors is not { Length: > 0 }
            && entry.Authors is not { Length: > 0 }
            && workEntry is null
            && workIdentifier is not null)
        {
            workEntry = await GetFromOpenLibraryAsync<OpenLibraryEntry>(
                $"https://openlibrary.org/works/{workIdentifier}.json",
                userAgent);
        }

        var authorKeys = (selectedEntry.Authors ?? [])
            .Concat(entry.Authors ?? [])
            .Concat(workEntry?.Authors ?? [])
            .Select(author => GetAuthorIdentifier(author.Author?.Key ?? author.Key))
            .Where(identifier => identifier is not null)
            .Select(identifier => identifier!)
            .Distinct(StringComparer.Ordinal)
            .ToArray() ?? [];
        var authors = await Task.WhenAll(authorKeys.Select(key => GetAuthorName(key, userAgent)));
        var author = string.Join(", ", authors.Where(name => !string.IsNullOrWhiteSpace(name)));
        var year = await GetFirstPublicationYearAsync(workIdentifier, userAgent);
        if (year == 0)
        {
            year = GetYear(workEntry?.FirstPublishDate);
        }

        if (year == 0)
        {
            year = GetYear(selectedEntry.PublishDate ?? selectedEntry.FirstPublishDate);
        }

        if (year == 0)
        {
            year = GetYear(entry.PublishDate ?? entry.FirstPublishDate);
        }

        var pages = selectedEntry.NumberOfPages ?? entry.NumberOfPages ?? 0;
        var imageUrl = (selectedEntry.Covers ?? entry.Covers)?.FirstOrDefault(coverId => coverId > 0) is int coverId
            ? $"https://covers.openlibrary.org/b/id/{coverId}-L.jpg"
            : string.Empty;
        await HtmlHelper.DownloadPNG<T>(imageUrl, Paths.GetTempPath<T>());

        return new OpenLibraryItem(
            selectedEntry.Title.Trim(),
            author,
            year,
            pages,
            englishEdition is null
                ? $"https://openlibrary.org/{entryType}/{identifier}"
                : $"https://openlibrary.org/books/{englishEdition.Identifier}");
    }

    private static async Task<EnglishEdition?> GetEnglishEditionAsync(
        string entryType,
        string identifier,
        OpenLibraryEntry entry,
        string userAgent)
    {
        if (entryType == "books" && HasEnglishLanguage(entry))
        {
            return null;
        }

        var workIdentifier = entryType == "works" ? identifier : GetWorkIdentifier(entry);
        if (workIdentifier is null)
        {
            return null;
        }

        var editions = await GetFromOpenLibraryAsync<OpenLibraryEditions>(
            $"https://openlibrary.org/works/{workIdentifier}/editions.json?limit=100",
            userAgent);
        var englishEdition = editions.Entries?
            .FirstOrDefault(edition => HasEnglishLanguage(edition) && !string.IsNullOrWhiteSpace(edition.Title));
        if (englishEdition is null)
        {
            return null;
        }

        var editionIdentifier = GetOpenLibraryIdentifier(englishEdition.Key, 'M');
        return editionIdentifier is null
            ? null
            : new EnglishEdition(englishEdition, editionIdentifier);
    }

    private static bool HasEnglishLanguage(OpenLibraryEntry entry)
    {
        return entry.Languages?.Any(language =>
            string.Equals(
                language.Key?.Split('/', StringSplitOptions.RemoveEmptyEntries).LastOrDefault(),
                "eng",
                StringComparison.OrdinalIgnoreCase)) == true;
    }

    private static string? GetWorkIdentifier(OpenLibraryEntry entry)
    {
        return entry.Works?
            .Select(work => GetOpenLibraryIdentifier(work.Key, 'W'))
            .FirstOrDefault(identifier => identifier is not null);
    }

    private static async Task<int> GetFirstPublicationYearAsync(string? workIdentifier, string userAgent)
    {
        if (workIdentifier is null)
        {
            return 0;
        }

        var query = Uri.EscapeDataString($"key:/works/{workIdentifier}");
        var searchResults = await GetFromOpenLibraryAsync<OpenLibrarySearchResults>(
            $"https://openlibrary.org/search.json?q={query}&limit=1&fields=first_publish_year",
            userAgent);

        return searchResults.Docs?.FirstOrDefault()?.FirstPublishYear ?? 0;
    }

    private static async Task<T> GetFromOpenLibraryAsync<T>(string url, string userAgent)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.UserAgent.ParseAdd(userAgent);
        using var response = await HttpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<T>()
            ?? throw new JsonException("Open Library returned an empty API response.");
    }

    private static async Task<string> GetAuthorName(string authorKey, string userAgent)
    {
        var author = await GetFromOpenLibraryAsync<OpenLibraryAuthor>(
            $"https://openlibrary.org/authors/{authorKey}.json",
            userAgent);

        return new[] { author.Name, author.PersonalName }
            .Concat(author.AlternateNames ?? [])
            .FirstOrDefault(name => !string.IsNullOrWhiteSpace(name))
            ?.Trim() ?? string.Empty;
    }

    private static string GetUserAgent()
    {
        var email = GetContactEmail();
        return string.IsNullOrWhiteSpace(email)
            ? "PersonalEventTracker/1.0"
            : $"PersonalEventTracker/1.0 (mailto:{email})";
    }

    private static string GetEmailFilePath()
    {
        return Path.Combine(Paths.APIKeys, EmailFileName);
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
        return GetOpenLibraryIdentifier(key, 'A');
    }

    private static string? GetOpenLibraryIdentifier(string? key, char suffix)
    {
        var identifier = key?.Split('/', StringSplitOptions.RemoveEmptyEntries).LastOrDefault();
        return identifier is not null && IsOpenLibraryIdentifier(identifier, suffix)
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
        [JsonPropertyName("key")]
        public string? Key { get; init; }

        [JsonPropertyName("title")]
        public string? Title { get; init; }

        [JsonPropertyName("publish_date")]
        public string? PublishDate { get; init; }

        [JsonPropertyName("first_publish_date")]
        public string? FirstPublishDate { get; init; }

        [JsonPropertyName("number_of_pages")]
        public int? NumberOfPages { get; init; }

        [JsonPropertyName("covers")]
        public int[]? Covers { get; init; }

        [JsonPropertyName("authors")]
        public OpenLibraryAuthorReference[]? Authors { get; init; }

        [JsonPropertyName("languages")]
        public OpenLibraryLanguageReference[]? Languages { get; init; }

        [JsonPropertyName("works")]
        public OpenLibraryWorkReference[]? Works { get; init; }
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

        [JsonPropertyName("personal_name")]
        public string? PersonalName { get; init; }

        [JsonPropertyName("alternate_names")]
        public string[]? AlternateNames { get; init; }
    }

    private sealed class OpenLibraryEditions
    {
        [JsonPropertyName("entries")]
        public OpenLibraryEntry[]? Entries { get; init; }
    }

    private sealed class OpenLibrarySearchResults
    {
        [JsonPropertyName("docs")]
        public OpenLibrarySearchResult[]? Docs { get; init; }
    }

    private sealed class OpenLibrarySearchResult
    {
        [JsonPropertyName("first_publish_year")]
        public int? FirstPublishYear { get; init; }
    }

    private sealed class OpenLibraryLanguageReference
    {
        [JsonPropertyName("key")]
        public string? Key { get; init; }
    }

    private sealed class OpenLibraryWorkReference
    {
        [JsonPropertyName("key")]
        public string? Key { get; init; }
    }

    private sealed record EnglishEdition(OpenLibraryEntry Entry, string Identifier);
}

internal sealed record OpenLibraryItem(string Title, string Author, int Year, int Pages, string Link);
