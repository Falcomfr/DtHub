# Papycha guides in DT Hub, and a search that looks past titles

On 2026-11-29 a player told the user that DT Hub "misses the Kanniboul quest",
and the user could not find the île de Moon in the guides window. Nothing was
missing from the catalogue: all 730 quests of the Papycha API are in the
cache, and all 819 quests and 89 dungeons of the game data have their page.
The Kanniboul quest is « T'as les boules » (Destinations Aventure, Hanniboul
Smisse in Astrub), whose game objectives go through the île de Moon to the
Kanniboul dungeon. The search only reads titles, so "kanniboul" and "moon"
never reach it.

What is really missing is the site's other pages. The player had in mind
https://papycha.fr/guide-comment-obtenir-un-masque-kanniboul/, a guide. The
API publishes 22 paths, two of them guides (« Obtenir le sort Cawotte »,
« Restat sur Otomaï »), and none of the site's other guides, tutorials, job
pages or legendary weapons. Comparing the site map with everything DT Hub knows
leaves 183 unknown addresses: about a hundred useful pages, five quest pages
(« La fête aux tire-fesses », « La source des sentiments », « Troubles à
Bonta », « Troubles à Brâkmar », « Vols à la charrette », absent from the API
and from the game data), and the rest news, contests, riddles, legal pages and
index pages.

The user wants everything added and properly filed, and a search wide enough
to find things by more than their exact title.

## Goals

- Every useful Papycha page is reachable from the guides window, filed under a
  heading a player would look in.
- Typing a place, a monster, an NPC, a dungeon boss or a guide's subject finds
  what is about it: "kanniboul" finds « T'as les boules », the Kanniboul
  dungeon and the masque guide.
- Results whose title matches still come first, so a search by name reads as
  it does today.

## Non-goals

- No reading of the site at run time: the guide list ships with DT Hub and
  changes with a release.
- No guide content in DT Hub: a guide opens its page, as a path does today.
- No translation of guide titles: they stay in French, as Papycha writes them.
- News, contests, riddles, interviews, legal and index pages stay out.

## Anti-goals

- A search drowned in loose matches, as when quests matched by their zone made
  "frigost" return 177 rows (the reason QuestSearch went back to titles only).
- Shipping without Papycha's agreement (see Constraints).

## Constraints

- **Papycha's usage policy** (https://papycha.fr/utilisation-contenus-api/)
  forbids rebuilding from the site what the API does not publish. The user
  confirmed on 2026-11-29 that Papycha agrees to this list; it is recorded in
  docs/DECISIONS.md with the new decision. Only titles, addresses, a heading
  and, for the five quests, the post id are taken, never page content, in one
  pass over the pages.
- Attribution stays as today: every page opens on papycha.fr itself.
- The Mac and Linux build shares QuestViewModel (linked from DtHub.App), so
  every view change is made once and shows on both.
- Search runs on every keystroke over about 800 quests: the widened keys are
  built with the catalogue view and built again when the game facts arrive
  (`QuestViewModel.ReadFactsAsync`, minutes after the view on a stale cache),
  never on each search. Until the facts are there, quests are searched on
  title and starting NPC only.
- No new request to Ankama's server: the search uses only the game names DT
  Hub already caches (`TouchLanguageNames`). There, objective text exists for
  types 0, 4 and 10, monsters for dungeon bosses, items for dungeon keys and
  steps already opened. Kill and fetch objectives naming anything else add
  nothing, and that is accepted (my call). The figures under « The wider
  search » were measured on that same cache, so they hold as test targets.

## Approaches

1. **A list filed by hand, shipped in assets (chosen by the user).** Pulled
   once from the site map, titles read once, filed by hand, reviewed by the
   user. Clean headings, nothing read at run time. A guide published later
   only appears with the next DT Hub version.
2. Reading the site map at each start. New guides arrive on their own, but the
   filing comes from rules on addresses ("monter-son-metier-…", "guide-…")
   that will misfile some pages, and news and contests need more brittle rules
   to stay out. Also more reading of the site than the agreement needs.
3. Both: the hand list as a base, the site map adding unknown pages under
   "Other guides", as the API merge does for quests. The most complete, and
   the most code, for pages that change a few times a year. Can follow later
   if guides start to be missed.

## Design

### The guide list

- `assets/papycha-guides.json`, embedded like `papycha-catalog.json`: one
  entry per page with its title (as the page names it, without the site's
  « | Papycha » suffix), its address, and its heading.
- Headings, to be confirmed by the user on the filed list: Starting out,
  Characteristics and spells, Jobs, Legendary weapons, Dofus and items,
  Achievements, Events, Mounts and pets, Game interface. The builder files the
  pages and shows the list to the user before wiring it in.
- The two API paths that are guides (titles starting with « [Guide] ») move
  under Guides instead of Paths. The API stays their source: the hand list does
  not repeat them.
- The five missing quest pages go into the list as quests, filed in the quest
  zone or event heading where the site files them, with the site's post id as
  their id so that the Papycha tracker can mark them (the tracker writes by
  that id: to verify on one of them first, otherwise they are listed without
  tracking). They merge like any quest the API adds: by id, never removing.

### The guides window

- A fifth branch at the root, « Guides », after Lairs, with its count. Opening
  it lists the headings, and each heading lists its pages by title, as the
  Paths branch lists its paths. A page opens in the window like a path does.
- The search gets a « Guides » group, after Paths.

### The wider search

What each kind is searched on, the title always included:

| Kind | Added to the title |
|---|---|
| Quests | starting NPC; game objectives: their text, monsters, items, dungeons |
| Dungeons, raids, lairs | NPC, key, boss (from the API's `boss`, filled for all 90) |
| Paths | nothing: their destination label repeats the title |
| Guides | their heading |
| Zones, achievements | unchanged (name) |

- A quest's zone does not make it match: the zone shows in the results itself
  (the anti-goal above). The achievement name is not added to a quest's key:
  achievements keep their own group, which lists their quests, unchanged.
- Game objectives are searched in the interface language only: facts are read
  per language, and French ones for an English or Spanish player would cost a
  second weekly read (my call).
- A query's words may match different fields of the same row, as they may
  match anywhere in a title today: "boules moon" finds « T'as les boules ». A
  row counts as a title match only when every word is in the title; otherwise
  the reason names the field holding the first word the title lacks (my call).
- In each group, the rows whose title matches come first, in today's order.
  Then come the others, each with the reason in the row's muted suffix
  (`QuestNode.Suffix`): « objectif : Donjon Kanniboul », « PNJ : Hanniboul
  Smisse », « boss : Jorbak », « clef : Clef du Donjon des Kannibouls ». The
  reason names the first field that matched, in the table's order.
- The per-group limit stays at 60.

Expected on the 2026-11-29 cache: "kanniboul" adds « T'as les boules » to the
dungeon and the guide; "moon" adds 5 quests to 2; "hanniboul" finds 4 quests
instead of none; "frigost" adds 16 quests to 4, all below the 4 title matches.

## Left to the builder

- Where the widened keys live (a second key on the summaries, or a lookup the
  catalogue view keeps) and the cache schema bump for the dungeon boss.
- Whether a guide is a new summary type or a path with a heading, as long as
  it is not filed under Paths.
- Localising the « Guides » branch, the heading names and the reason words in
  French, English and Spanish.
