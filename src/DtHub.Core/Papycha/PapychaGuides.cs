namespace DtHub.Core.Papycha;

/// <summary>
/// The site's pages the API does not serve, filed by hand with Papycha's
/// agreement of 2026-11-29 (D238): guides, and quests the API lacks.
/// </summary>
public sealed record PapychaGuideList
{
    public static readonly PapychaGuideList Empty = new();

    public IReadOnlyList<GuideEntry> Guides { get; init; } = [];

    /// <summary>Quests with the site's post id as id, so the tracker can mark them.</summary>
    public IReadOnlyList<QuestSummary> Quests { get; init; } = [];
}

/// <param name="Heading">A <c>GuideHeading*</c> string key.</param>
public sealed record GuideEntry(string Title, string Url, string Heading);

public static class PapychaGuides
{
    /// <summary>
    /// The catalogue with the list laid over it, the given one untouched: the
    /// list is never written to the cache, so a release that changes it
    /// changes what every player sees. A guide the API also serves as a path
    /// is kept once, as a guide; a quest the API serves wins over the list's.
    /// </summary>
    public static QuestCatalogDocument Apply(QuestCatalogDocument catalog, PapychaGuideList list)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(list);

        if (list.Guides.Count == 0 && list.Quests.Count == 0)
        {
            return catalog;
        }

        var guideUrls = list.Guides.Select(g => UrlKey(g.Url)).ToHashSet(StringComparer.Ordinal);
        var known = catalog.Quests.Select(q => q.Id).ToHashSet();

        return new QuestCatalogDocument
        {
            SchemaVersion = catalog.SchemaVersion,
            IndexedUtc = catalog.IndexedUtc,
            SiteModifiedUtc = catalog.SiteModifiedUtc,
            Quests =
            [
                .. catalog.Quests,
                .. list.Quests.Where(q => !known.Contains(q.Id)).Select(q => q with { SearchKey = QuestSearch.Normalize(q.Title) }),
            ],
            Sections = catalog.Sections,
            Dungeons = catalog.Dungeons,
            Paths =
            [
                .. catalog.Paths.Where(p => !guideUrls.Contains(UrlKey(p.Url))),
                .. list.Guides.Select((g, i) => new PathSummary
                {
                    Id = -(i + 1),
                    Title = g.Title,
                    Url = g.Url,
                    SearchKey = QuestSearch.Normalize(g.Title),
                    Side = PathSide.Guides,
                    Heading = g.Heading,
                }),
            ],
            SectionOrder = catalog.SectionOrder,
            SuccessOrder = catalog.SuccessOrder,
        };
    }

    private static string UrlKey(string url) => url.TrimEnd('/');
}
