using DtHub.Core.Localization;

namespace DtHub.Core.Papycha;

/// <summary>
/// Builds the branches of the guide list from the catalogue.
///
/// These rules used to live in the window's view model, mixed in with the
/// navigation stack and the search. Yet they are pure: they touch neither WPF,
/// nor the network, nor the disk, and they return data objects built from a
/// catalogue and a tally. Leaving them there amounted to keeping them out of
/// the reach of tests, in a project that none of them reaches.
///
/// Navigation stays where it is: it holds a window's state, and that is indeed
/// a view model's job.
/// </summary>
public sealed class QuestTree
{
    /// <summary>The site's category that holds all the quests.</summary>
    public const int RootSection = 7;

    /// <summary>
    /// Branches that do not come from the site's categories. Their identifiers
    /// are negative, out of reach of the site's, which are positive.
    /// </summary>
    public const int DungeonSection = -100;
    public const int RaidSection = -101;
    public const int LairSection = -102;
    public const int QuestPathSection = -103;
    public const int DungeonPathSection = -104;

    /// <summary>The quests the tracker suggests next, in the site's order.</summary>
    public const int NextSection = -105;

    /// <summary>The character's recommended quests and series, ranked by combined score.</summary>
    public const int ProfitSection = -106;

    /// <summary>Papycha's guides (<see cref="PapychaGuides"/>), by heading.</summary>
    public const int GuideSection = -107;

    /// <summary>
    /// The chevron that separates the levels of a breadcrumb trail. It lives
    /// here because three places used to write it each on their own: the
    /// window, a report's landmark, and the name of a two-level section. They
    /// must read the same way, the landmark serving precisely to find the page
    /// again in the list.
    /// </summary>
    public const string Separator = "  \u203a  ";

    /// <summary>
    /// The three kinds of combat locations, in the order the root presents
    /// them, with their title and the count's words.
    /// </summary>
    public static readonly (DungeonKind Kind, string Title, string One, string Many)[] DungeonGroups =
    [
        (DungeonKind.Dungeon, "Dungeons", "WordDungeon", "WordDungeons"),
        (DungeonKind.Raid, "Raids", "WordRaid", "WordRaids"),
        (DungeonKind.Lair, "Lairs", "WordLair", "WordLairs"),
    ];

    private readonly QuestCatalogService _catalog;
    private readonly IReadOnlyDictionary<int, int> _sectionCounts;

    /// <summary>
    /// What prerequisites link to, set by the caller for each catalogue. Used
    /// to attach a prerequisite to the quest it names.
    /// </summary>
    public QuestChainIndex? Chain { get; set; }

    /// <param name="catalog">The catalogue read from the site.</param>
    /// <param name="sectionCounts">
    /// The number of quests per section. The dictionary is the view model's
    /// own, which recounts it when the catalogue changes: passing it by
    /// reference avoids copying it on every display.
    /// </param>
    public QuestTree(QuestCatalogService catalog, IReadOnlyDictionary<int, int> sectionCounts)
    {
        _catalog = catalog;
        _sectionCounts = sectionCounts;
    }

    /// <summary>
    /// The root's four entries: the quests, and the three kinds of combat
    /// locations.
    /// </summary>
    public IReadOnlyList<QuestNode> Root() =>
    [
        new(QuestNodeKind.Branch, Strings.Get("Quests"),
            Nombre(_catalog.Catalog.Quests.Count),
            Id: RootSection, Glyph: QuestNodeGlyph.Quests),
        new(QuestNodeKind.Branch, Strings.Get("Dungeons"),
            Combien(Fighting(DungeonKind.Dungeon).Count, "WordDungeon", "WordDungeons"),
            Id: DungeonSection, Glyph: QuestNodeGlyph.Dungeons),
        new(QuestNodeKind.Branch, Strings.Get("Raids"),
            Combien(Fighting(DungeonKind.Raid).Count, "WordRaid", "WordRaids"),
            Id: RaidSection, Glyph: QuestNodeGlyph.Raids),
        new(QuestNodeKind.Branch, Strings.Get("Lairs"),
            Combien(Fighting(DungeonKind.Lair).Count, "WordLair", "WordLairs"),
            Id: LairSection, Glyph: QuestNodeGlyph.Lairs),
    ];

    /// <summary>The branch where a combat location belongs.</summary>
    public static int SectionOf(DungeonSummary place) => place.Kind switch
    {
        DungeonKind.Raid => RaidSection,
        DungeonKind.Lair => LairSection,
        _ => DungeonSection,
    };

    /// <summary>The combat locations of a kind, in the site's order.</summary>
    public IReadOnlyList<DungeonSummary> Fighting(DungeonKind kind) =>
        [.. _catalog.Catalog.Dungeons.Where(d => d.Kind == kind)];

    /// <summary>
    /// The paths on one side that nothing else takes: on the quests side,
    /// those no zone takes; on the dungeons side, those no dungeon takes.
    /// The others are listed with what they serve.
    /// </summary>
    public IReadOnlyList<PathSummary> Paths(PathSide side) =>
    [
        .. _catalog.Catalog.Paths.Where(p => p.Side == side && side switch
        {
            PathSide.Quests => PathTarget.ZoneOf(p, _catalog.Catalog.Sections) == 0,
            PathSide.Dungeons => PathOf(p) is null,
            _ => true,
        }),
    ];

    /// <summary>The quest paths a zone takes, listed at its head.</summary>
    public IReadOnlyList<PathSummary> PathsIn(int section) =>
    [
        .. _catalog.Catalog.Paths
            .Where(p => p.Side == PathSide.Quests && PathTarget.ZoneOf(p, _catalog.Catalog.Sections) == section)
            .OrderBy(p => p.Title, StringComparer.CurrentCulture),
    ];

    /// <summary>A quest path's row, at the head of its zone.</summary>
    public static QuestNode NodeOf(PathSummary path) => new(
        QuestNodeKind.Quest,
        (path ?? throw new ArgumentNullException(nameof(path))).Title,
        Path: path,
        Glyph: QuestNodeGlyph.Route);

    /// <summary>
    /// Each dungeon row preceded by the row of the path that leads to it,
    /// named after the dungeon and aligned on the dungeon names: the path is
    /// followed before the dungeon is entered.
    ///
    /// A row of the list and not a link on the dungeon's row: a link alone
    /// left the path out of the list, which could no longer show where one
    /// was once the path open, and an icon did not say what it was.
    /// </summary>
    public IEnumerable<QuestNode> WithPaths(IEnumerable<QuestNode> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);

        var paths = _catalog.Catalog.Paths
            .Where(p => p.Side == PathSide.Dungeons)
            .Select(p => (Path: p, Dungeon: PathOf(p)))
            .Where(pair => pair.Dungeon is not null)
            .ToLookup(pair => pair.Dungeon!.Id, pair => pair.Path);

        foreach (var row in rows)
        {
            if (row.Dungeon is not { } dungeon || !paths.Contains(dungeon.Id))
            {
                yield return row;
                continue;
            }

            foreach (var path in paths[dungeon.Id])
            {
                yield return NodeOf(path) with
                {
                    Label = Strings.Format("PathTo", dungeon.Title),
                    Nested = true,
                };
            }

            yield return row with { AfterPath = true };
        }
    }

    /// <summary>
    /// The list a path is shown in, which the list returns to once the path
    /// is open: its zone, its dungeon's list, or the Paths branch for one
    /// nothing takes.
    /// </summary>
    public int SectionOf(PathSummary path)
    {
        ArgumentNullException.ThrowIfNull(path);

        if (path.Side == PathSide.Guides)
        {
            return GuideSection;
        }

        if (path.Side == PathSide.Dungeons)
        {
            return PathOf(path) is { } dungeon ? SectionOf(dungeon) : DungeonPathSection;
        }

        var zone = PathTarget.ZoneOf(path, _catalog.Catalog.Sections);

        return zone != 0 ? zone : QuestPathSection;
    }

    /// <summary>
    /// Matched on the French titles, since paths are Papycha's: the dungeon
    /// returned is the shown one, so it keeps its game name.
    /// </summary>
    private DungeonSummary? PathOf(PathSummary path) =>
        PathTarget.DungeonOf(path.Title, _catalog.Source.Dungeons) is { } found
            ? _catalog.Catalog.Dungeons.FirstOrDefault(d => d.Id == found.Id) ?? found
            : null;

    /// <summary>
    /// The paths sub-branch, at the head of the branch it serves.
    ///
    /// A folder rather than a group tacked on after: a path compares neither
    /// to a zone nor to a dungeon, and mixing them would lengthen a list that
    /// is already long to go through.
    /// </summary>
    public QuestNode PathBranch(PathSide side, int section) => new(
        QuestNodeKind.Branch,
        Strings.Get("Paths"),
        Combien(Paths(side).Count, "WordPath", "WordPaths"),
        Id: section,
        Glyph: QuestNodeGlyph.Route);

    /// <summary>
    /// The dungeons, from the most approachable to the most demanding, cut
    /// into bands of fifty levels.
    ///
    /// Eighty-three lines cannot be scanned in one glance: one looks there for
    /// what is within reach, and the bands save counting. Those for which the
    /// site does not give a level bring up the rear under their own header,
    /// rather than passing for level zero.
    /// </summary>
    public IEnumerable<QuestNode> DungeonNodes() => WithPaths(Banded(Fighting(DungeonKind.Dungeon)));

    /// <summary>Dungeons cut into bands of fifty levels, in level order.</summary>
    public static IEnumerable<QuestNode> Banded(IEnumerable<DungeonSummary> dungeons)
    {
        var ordered = dungeons
            .OrderBy(d => DungeonLevelBand.RankOf(d.Level))
            .ThenBy(d => d.Level)
            .ThenBy(d => d.Title, StringComparer.CurrentCulture);

        var band = int.MinValue;

        foreach (var dungeon in ordered)
        {
            var rank = DungeonLevelBand.RankOf(dungeon.Level);

            if (rank != band)
            {
                band = rank;

                yield return new QuestNode(
                    QuestNodeKind.Header,
                    DungeonLevelBand.NameOf(dungeon.Level));
            }

            yield return NodeOf(dungeon);
        }
    }

    /// <summary>
    /// A dungeon line: its bare name, and its three facts for the columns on
    /// the right.
    ///
    /// **The level left the name.** It used to be formatted into it, which made
    /// the whole line one run of text that nothing could align or weight
    /// separately. It also made the list disagree with the banner above it,
    /// which has always shown the title alone.
    /// </summary>
    public static QuestNode NodeOf(DungeonSummary dungeon) => new(
        QuestNodeKind.Quest,
        (dungeon ?? throw new ArgumentNullException(nameof(dungeon))).Title,
        Dungeon: dungeon,
        Facts: DungeonFacts.Of(dungeon));

    /// <summary>
    /// Sections that contain at least one quest, in the order the site files
    /// them.
    ///
    /// The catalogue already returns them ordered; resorting them by quest
    /// count, as used to be done, amounted to ignoring the site's order after
    /// having gone to fetch it.
    /// </summary>
    public IEnumerable<QuestNode> Branches()
    {
        var zones = _catalog.Catalog.Sections
            .Where(s => s.Id != RootSection && _sectionCounts.GetValueOrDefault(s.Id) > 0)
            .OrderBy(s => QuestZoneOrder.RankOf(s.Name))
            .ThenBy(s => QuestZoneOrder.DisplayName(s.Name), StringComparer.CurrentCulture);

        List<QuestSection> ordered = [.. zones];
        var separated = false;

        for (var i = 0; i < ordered.Count; i++)
        {
            var zone = ordered[i];

            // Whatever is not part of progression comes after a header, so
            // that the list does not mix a place with a track.
            if (!separated && QuestZoneOrder.IsExtra(zone.Name))
            {
                separated = true;

                yield return new QuestNode(
                    QuestNodeKind.Header,
                    QuestZoneOrder.ExtrasHeader,
                    Glyph: QuestNodeGlyph.Family);
            }

            // A blank line where one goes from a family of quests to places:
            // "Quêtes principales" ("Main quests") opens the list without
            // being a place, and without this breathing space it reads as the
            // world's first zone. The blank belongs to the row that precedes
            // the break, and not to the one that follows it, so as not to
            // double the one from the header further below.
            var next = i + 1 < ordered.Count ? ordered[i + 1] : null;

            yield return new QuestNode(
                QuestNodeKind.Branch,
                $"{QuestSectionTitle.Of(zone)} ({_sectionCounts[zone.Id]})",
                Detail: QuestLevelRange.Of(_catalog.InSection(zone.Id)),
                Id: zone.Id,
                Glyph: GlyphOf(zone.Name),
                Spaced: next is not null
                    && !QuestZoneOrder.IsPlace(zone.Name)
                    && QuestZoneOrder.IsPlace(next.Name));
        }
    }

    public static string Text(int value) =>
        value.ToString(System.Globalization.CultureInfo.CurrentCulture);

    /// <summary>
    /// Adds a section's quests in the order they are played.
    ///
    /// This is how the site presents them, and how they are played: an
    /// isolated quest rarely says what it is for. The sorting is that of
    /// <see cref="QuestZonePlan"/>, which follows the prerequisites.
    /// </summary>
    public IEnumerable<QuestNode> BySuccess(IReadOnlyList<QuestSummary> quests)
    {
        var plan = QuestZonePlan.Of(quests, _catalog.Catalog.SuccessOrder);

        // The count announced is that of the whole achievement, not that of
        // the fragment: a series cut by a lone quest remains a single series,
        // and its first header must say how many quests it carries in total.
        var total = plan
            .Where(b => b.IsSuccess)
            .GroupBy(b => b.SuccessName, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Sum(b => b.Quests.Count), StringComparer.Ordinal);

        var ranges = plan
            .Where(b => b.IsSuccess)
            .GroupBy(b => b.SuccessName, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => QuestLevelRange.Of(g.SelectMany(b => b.Quests)), StringComparer.Ordinal);

        foreach (var block in plan)
        {
            if (block.IsSuccess)
            {
                yield return new QuestNode(
                    QuestNodeKind.Success,
                    block.IsContinuation
                        ? $"{block.SuccessName} ({Strings.Get("SeriesContinued")})"
                        : $"{block.SuccessName} ({Text(total[block.SuccessName])})",
                    block.IsContinuation ? null : ranges[block.SuccessName],
                    Glyph: QuestNodeGlyph.Success);
            }

            foreach (var quest in block.Quests)
            {
                // The indentation says the belonging: a quest flush with the
                // margin is not claimed by any achievement.
                yield return NodeOf(quest) with { InSuccess = block.IsSuccess };
            }
        }
    }


    /// <summary>
    /// The rows of <see cref="BySuccess"/> a filter keeps, in the same order.
    ///
    /// The filter comes after the plan, never before: the plan orders a
    /// section from the quests it is given, and a section filtered first came
    /// out in another order. A filter only removes rows. An achievement
    /// heading stays only when one of its quests does; with
    /// <paramref name="count"/> (a filter on), the first one shown of each
    /// achievement counts its quests kept, as a zone does ("Médiation
    /// expéditive (2)", not "(6)"), every piece of a series cut by a lone
    /// quest included, as <see cref="BySuccess"/> counts it; the later
    /// pieces keep "(suite)".
    /// </summary>
    public static IEnumerable<QuestNode> Keep(IEnumerable<QuestNode> rows, Func<QuestSummary, bool> keep, bool count = false)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(keep);

        List<QuestNode> kept = [];
        QuestNode? heading = null;

        foreach (var row in rows)
        {
            if (row.Kind == QuestNodeKind.Success)
            {
                heading = row;
                continue;
            }

            if (row.Quest is { } quest && !keep(quest))
            {
                continue;
            }

            if (heading is not null && row.InSuccess)
            {
                kept.Add(heading);
            }

            heading = null;
            kept.Add(row);
        }

        if (!count)
        {
            return kept;
        }

        // A heading is always followed by a row of its achievement.
        var shown = kept.Where(r => r.InSuccess && r.Quest is not null)
            .GroupBy(r => r.Quest!.SuccessName).ToDictionary(g => g.Key, g => g.Count());
        HashSet<string> seen = [];
        for (var i = 0; i + 1 < kept.Count; i++)
        {
            if (kept[i].Kind == QuestNodeKind.Success && kept[i + 1].Quest is { } first && seen.Add(first.SuccessName))
            {
                kept[i] = kept[i] with { Label = $"{first.SuccessName} ({Text(shown[first.SuccessName])})" };
            }
        }

        return kept;
    }

    /// <summary>
    /// A quest line.
    ///
    /// The right-hand column does not carry the level: it carries the
    /// prerequisites, which cover six hundred and thirteen quests out of seven
    /// hundred and eighty-two and say something useful before setting off:
    /// what needs to have been done. The level is back on the left, where
    /// <see cref="QuestNode.Level"/> gives it; the catalogue now holds the
    /// game's own level, so the column is no longer empty nine times out of
    /// ten.
    /// </summary>
    public QuestNode NodeOf(QuestSummary quest) => new(
        QuestNodeKind.Quest,
        quest.Title,
        Quest: quest,
        Needs: NeedsOf(quest));

    /// <summary>
    /// A quest's prerequisites, each attached to the quest it names when it is
    /// one. Out of five hundred and sixty-seven distinct prerequisites, many
    /// are items, an alignment or a time slot: those stay as text, and only
    /// the others become links.
    /// </summary>
    public IReadOnlyList<QuestNeed> NeedsOf(QuestSummary quest) =>
        quest.Prerequisites.Count == 0
            ? []
            : [.. quest.Prerequisites.Select(need => new QuestNeed(need, Chain?.Find(need)))];


    /// <summary>
    /// A section's icon, depending on whether it locates a place or files a
    /// family.
    /// </summary>
    public static QuestNodeGlyph GlyphOf(string? zone) =>
        QuestZoneOrder.IsPlace(zone) ? QuestNodeGlyph.Place : QuestNodeGlyph.Family;

    /// <summary>
    /// A combat location's icon, which says which of the three is being looked
    /// at.
    ///
    /// The three are similar enough to share a type; they are not similar
    /// enough to share an icon, since a search can return all three at once.
    /// </summary>
    public static QuestNodeGlyph GlyphOf(DungeonKind kind) => kind switch
    {
        DungeonKind.Raid => QuestNodeGlyph.Raids,
        DungeonKind.Lair => QuestNodeGlyph.Lairs,
        _ => QuestNodeGlyph.Dungeons,
    };

    /// <summary>
    /// A section's name, as the window displays it above itself.
    ///
    /// The four branches that do not come from the site have no name to look
    /// up there, and the fallback used to name them all "Section": a report
    /// about the Minotoror carried "Section › Minotoror" instead of "Dungeons
    /// › Minotoror", and therefore did not say where to look. Paths keep their
    /// two levels, as the breadcrumb trail shows them.
    /// </summary>
    public string NameOf(int section) => section switch
    {
        // RootSection is not part of this: it is a real category from the
        // site, and its name is read from the catalogue like the others.
        DungeonSection => Strings.Get("Dungeons"),
        RaidSection => Strings.Get("Raids"),
        LairSection => Strings.Get("Lairs"),
        DungeonPathSection => Strings.Get("Dungeons") + Separator + Strings.Get("Paths"),
        QuestPathSection => Strings.Get("QuestAreaCrumb") + Separator + Strings.Get("Paths"),
        GuideSection => Strings.Get("Guides"),
        _ => (_catalog.Catalog.Sections.FirstOrDefault(s => s.Id == section) is { } found
                 ? QuestSectionTitle.Of(found)
                 : string.Empty)
             is { Length: > 0 } name
                 ? name
                 : Strings.Get("Section"),
    };

    public static string Nombre(int count) => Combien(count, "WordQuest", "WordQuests");

    /// <summary>
    /// Count for a search header. The word follows the kind: announcing "1
    /// quest" above a zone would make the header lie right above what it caps.
    /// </summary>
    public static string Combien(int count, string singulier, string pluriel) =>
        Strings.Format("Count", count, Strings.Get(count == 1 ? singulier : pluriel));
}
