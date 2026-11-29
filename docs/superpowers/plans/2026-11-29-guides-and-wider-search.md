# Papycha guides and wider search Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add the Papycha guides and five missing quests to the guides window, and let the search find rows by NPC, objectives, key, boss or heading, title matches first.

**Architecture:** A hand-filed asset (`assets/papycha-guides.json`) is laid over the catalogue by `QuestCatalogService` at every view build, never written to the cache. Guides are `PathSummary` rows with `Side = PathSide.Guides` and a `Heading`. Search keeps title keys and gains per-row hints `(label, text)`; `QuestSearch.Search` returns the rows plus a reason per non-title row, keyed by URL.

**Tech Stack:** .NET 10, C#, xUnit, WPF (Windows) and Avalonia (Mac/Linux) sharing `QuestViewModel`.

**Spec:** `docs/superpowers/specs/2026-11-29-guides-and-wider-search-design.md`

## Global Constraints

- No new request to Ankama's server; objectives come from the facts `QuestViewModel` already holds.
- Objectives are searched in the interface language only.
- A quest's zone and its achievement name never make it match.
- Title matches first in every group, in today's order; the per-group limit stays 60.
- Guide titles stay in French; branch, heading and reason words are localised FR/EN/ES.
- New files carry a UTF-8 BOM (`.editorconfig`); `dotnet format DtHub.slnx --verify-no-changes --no-restore` must pass.

## Review Focus

- Facts not read yet (first launch, offline): quests still searchable by title and starting NPC, no crash. Test in Task 1.
- A guide URL also served by the API as a path: listed once, under Guides. Test in Task 3.
- One of the five quests later published by the API: the API's copy wins, no duplicate. Test in Task 3.
- A query with a word only in a hint and a word only in the title ("boules moon"): one row, reason named. Test in Task 1.
- An old cache without `boss`: dungeons load, boss empty. Test in Task 2.

---

### Task 1: Search hints and reasons

**Files:**
- Modify: `src/DtHub.Core/Papycha/QuestSearch.cs`, `src/DtHub.Core/Papycha/QuestSearchResult.cs`
- Create: `src/DtHub.Core/Papycha/SearchHint.cs`
- Test: `tests/DtHub.Tests/Papycha/QuestSearchTests.cs`

**Interfaces:**
- Produces: `public sealed record SearchHint(string Label, string Text)` with `Key => QuestSearch.Normalize(Text)`.
- Produces: `QuestSearch.Search(quests, sections, dungeons, paths, query, limit = 50, Func<QuestSummary, IReadOnlyList<SearchHint>>? questHints = null)`; dungeons get hints from `Person` (label `HintNpc`), `Key` (`HintKey`), `Boss` (`HintBoss`); guides from `Heading` (`HintHeading`); paths none.
- Produces: `QuestSearchResults.Reasons : IReadOnlyDictionary<string, string>` keyed by row URL, value "label : text" with the label localised (`Strings.Get`).
- Produces: `QuestSearchResults.Guides : IReadOnlyList<PathSummary>` (paths with `Side == Guides`, ordered by title); `Paths` keeps the others.

- [ ] Tests: `WideSearchFindsQuestByObjective` ("kanniboul" → quest titled « T'as les boules » with hint ("objectif","Donjon Kanniboul"), reason "objectif : Donjon Kanniboul"); `TitleMatchesComeBeforeHintMatches` (two quests, one titled "Moon", one with hint "île de Moon": title one first); `WordsMaySplitBetweenTitleAndHint` ("boules moon"); `NoHintsStillSearchesTitles` (questHints null); `DungeonFoundByBoss` ("jorbak"); `GuideFoundByHeading`; `ZoneNameDoesNotMatchQuest` (quest in section "Frigost" without the word in title/hints not returned).
- [ ] Run `dotnet test --filter QuestSearchTests`: FAIL.
- [ ] Implement. Rank: 0 title starts with first term, 1 title holds all terms, 2 title + hints hold all terms; reason = first hint (in given order) whose key holds the first term the title lacks.
- [ ] Run the filter: PASS. Commit `feat(guides): search by NPC, objectives, key, boss and heading`.

### Task 2: Dungeon boss

**Files:**
- Modify: `src/DtHub.Core/Papycha/DungeonSummary.cs` (`public string Boss { get; init; } = string.Empty;`), `src/DtHub.Infrastructure/Papycha/PapychaClient.cs` (`boss` string → `Boss`, decoded), `src/DtHub.Core/Papycha/QuestCatalogMerge.cs` (dungeon merge picks `Boss` like `Key`), `src/DtHub.Core/Papycha/QuestCatalogDocument.cs` (schema 19, comment: boss added, a merged catalog would wait for the site to change).
- Test: `PapychaClientTests.cs`, `QuestCatalogMergeTests.cs`

- [ ] Tests: client reads `"boss":"Jorbak"`; reads `"boss":null` as empty; merge keeps a known boss when the update has none and takes a new one.
- [ ] FAIL, implement, PASS. Commit `feat(guides): keep each dungeon's boss`.

### Task 3: Guide list laid over the catalogue

**Files:**
- Create: `assets/papycha-guides.json` (from the reviewed draft: `{ "guides": [{ "title", "url", "heading" }], "quests": [QuestSummary-shaped] }`), `src/DtHub.Core/Papycha/PapychaGuides.cs`
- Modify: `src/DtHub.Core/Papycha/PathSummary.cs` (`PathSide.Guides`, `public string Heading { get; init; } = string.Empty;`), `src/DtHub.Infrastructure/DtHub.Infrastructure.csproj` (embed as `DtHub.Infrastructure.papycha-guides.json`), loader next to `EmbeddedQuestCatalogSnapshot`, `src/DtHub.Core/Papycha/QuestCatalogService.cs` (apply in `Source`/view build).
- Test: `tests/DtHub.Tests/Papycha/PapychaGuidesTests.cs`, `EmbeddedQuestCatalogSnapshotTests.cs`

**Interfaces:**
- Produces: `PapychaGuides.Apply(QuestCatalogDocument doc, PapychaGuideList list) : QuestCatalogDocument`: adds every guide as a `PathSummary` (`Side = Guides`, `Id = -(index+1)`, `SearchKey = Normalize(title)`), drops API paths whose URL (trailing slash ignored) a guide has, adds each listed quest whose id the catalogue lacks.
- Heading keys (`GuideHeading*` strings): Start, Interface, Jobs, LegendaryWeapons, Incarnations, DofusItems, Mounts, Achievements, Attitudes, Events. The two API guides go in the list too (Cawotte → DofusItems, Restat → Start).
- Quests: tire-fesses 48969 (sections 25, 682, repeatable), source des sentiments 49416 (18), Troubles à Bonta 48734 (657, 682, repeatable), Troubles à Brâkmar 48747 (682, repeatable), Vols à la charrette 49464 (18, 682, repeatable).

- [ ] Tests: `ApplyAddsGuidesUnderGuides`; `ApplyDropsApiPathOfAListedGuide`; `ApplyAddsMissingQuest`; `ApplyKeepsApiQuestOverListedOne`; embedded list loads with 98 + 2 guides and 5 quests, every heading known, every URL on papycha.fr.
- [ ] FAIL, implement, PASS. Commit `feat(guides): add Papycha's guides and five missing quests`.

### Task 4: The window

**Files:**
- Modify: `src/DtHub.Core/Papycha/QuestTree.cs` (`GuideSection = -105`, `SectionOf(path)` → `GuideSection` for guides), `src/DtHub.App/ViewModels/QuestViewModel.cs` (root branch « Guides » after Lairs with count; `ShowSection(GuideSection)` lists headings as Section rows and their guides as path rows with `Glyph = Route`; `ShowSearch` adds the Guides group after Paths and sets `Suffix = " · " + reason` from `found.Reasons`; `SectionOfPage` maps guide paths to `GuideSection`; quest hints built from `_facts` and `StartPerson`, labels `HintNpc`/`HintObjective`), `src/DtHub.Core/Localization/Strings*.resx` (Guides, WordGuide(s), GuideHeading*, Hint*).
- Test: `QuestTreeTests.cs`

- [ ] Test: `SectionOfGuideIsGuideSection`. FAIL, implement, PASS.
- [ ] Objective hints: for each objective, its `Text`, then monster (types 6, 7, 14 → `Monsters[param0]`; 12 → `Monsters[param1]`), item (2, 3 → `Items[param1]`), dungeon names from `_dungeonNames`, skipping empties.
- [ ] Full suite `dotnet test` green; `dotnet format DtHub.slnx --verify-no-changes --no-restore` clean. Commit `feat(guides): Guides branch and search reasons in the window`.

### Task 5: Ship

- [ ] Decision D238 in `docs/DECISIONS.md` (guides list by hand with Papycha's agreement of 2026-11-29, search hints), CHANGELOG Unreleased FR/EN/ES one line each.
- [ ] Whole-branch review by a fresh reviewer, fixes.
- [ ] Release per `docs/LIVRAISON.md` as a minor version.
