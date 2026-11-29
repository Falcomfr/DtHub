using System.Net;
using System.Text;

using DtHub.Core.Papycha;
using DtHub.Infrastructure.Papycha;

using Microsoft.Extensions.Logging.Abstractions;

namespace DtHub.Tests.Papycha;

public class PapychaClientTests
{
    /// <summary>
    /// Answers by path and query, relative to the API's root. An unknown
    /// address answers 404, as the site would.
    /// </summary>
    private sealed class Routes(Dictionary<string, string> answers) : HttpMessageHandler
    {
        public List<string> Asked { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var key = request.RequestUri!.PathAndQuery.Replace("/wp-json/papycha-public/v1/", string.Empty, StringComparison.Ordinal);
            Asked.Add(key);

            return Task.FromResult(answers.TryGetValue(key, out var body)
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") }
                : new HttpResponseMessage(HttpStatusCode.NotFound));
        }
    }

    private static (PapychaClient Client, Routes Routes) Create(Dictionary<string, string> answers)
    {
        var routes = new Routes(answers);

        return (new PapychaClient(new HttpClient(routes), NullLogger<PapychaClient>.Instance), routes);
    }

    private const string Naufrages = """
        {"id":47974,"slug":"lile-des-naufrages","name":"L’île des naufragés","url":"https://papycha.fr/lile-des-naufrages/",
         "level":null,"zone":[{"id":1560,"slug":"sufokia","name":"Sufokia"}],"section":[{"id":724,"slug":"a-classer","name":"[A classer]"}],
         "start_coordinates":"[15,28]","start_npc":null,"access_conditions":["- Alignement bontarien 40 minimum."],
         "previous_quests":[{"id":3692,"slug":"quete-le-nouveau-monde","name":"Le nouveau monde","url":"https://papycha.fr/quete-le-nouveau-monde/"}],
         "next_quests":[]}
        """;

    private const string Chaines = """
        {"id":14099,"name":"A chacun ses chaînes.","url":"https://papycha.fr/quete-a-chacun-ses-chaines/","level":52,
         "zone":[],"section":[{"id":668,"name":"Île d'Orado"},{"id":7,"name":"[Quêtes]"}],
         "start_coordinates":null,"access_conditions":[],"previous_quests":[],"next_quests":[]}
        """;

    [Fact]
    public async Task Les_quetes_sont_lues_page_par_page_et_converties()
    {
        var (client, routes) = Create(new()
        {
            ["quests?per_page=100&page=1"] = $$"""{"items":[{{Naufrages}}],"page":1,"per_page":100,"total":2,"total_pages":2}""",
            ["quests?per_page=100&page=2"] = $$"""{"items":[{{Chaines}}],"page":2,"per_page":100,"total":2,"total_pages":2}""",
        });
        List<QuestIndexingProgress> seen = [];

        var quests = await client.GetQuestsAsync(new SynchronousProgress(seen.Add));

        Assert.Equal(2, quests.Count);
        var first = quests[0];
        Assert.Equal(47974, first.Id);
        Assert.Equal("L’île des naufragés", first.Title);
        Assert.Equal(QuestSearch.Normalize("L’île des naufragés"), first.SearchKey);
        Assert.Equal("https://papycha.fr/lile-des-naufrages/", first.Url);
        Assert.Equal(0, first.Level);
        Assert.Equal([724, 1560], first.Categories);
        Assert.Equal("[15,28]", first.StartPosition);
        Assert.Equal(["Alignement bontarien 40 minimum.", "Le nouveau monde"], first.Prerequisites);
        Assert.Equal(52, quests[1].Level);
        Assert.Equal([668, 7], quests[1].Categories);
        Assert.Equal(string.Empty, quests[1].StartPosition);
        Assert.Equal(["quests?per_page=100&page=1", "quests?per_page=100&page=2"], routes.Asked);
        Assert.Equal(new QuestIndexingProgress(2, 2, QuestIndexingPhase.Quests), seen[^1]);
    }

    [Fact]
    public async Task Le_rythme_d_une_quete_vient_de_l_api()
    {
        var (client, _) = Create(new()
        {
            ["quests?per_page=100&page=1"] = """
                {"items":[
                  {"id":1,"name":"a","url":"u","recurrence":"daily"},
                  {"id":2,"name":"b","url":"u","recurrence":"weekly"},
                  {"id":3,"name":"c","url":"u","recurrence":"repeatable"},
                  {"id":4,"name":"d","url":"u","recurrence":"seasonal"},
                  {"id":5,"name":"e","url":"u","recurrence":"once"},
                  {"id":6,"name":"f","url":"u","recurrence":null},
                  {"id":7,"name":"g","url":"u","recurrence":"monthly"}
                ],"total":7,"total_pages":1}
                """,
        });

        var quests = await client.GetQuestsAsync();

        Assert.Equal(
            [
                QuestRecurrence.Daily,
                QuestRecurrence.Weekly,
                QuestRecurrence.Repeatable,
                QuestRecurrence.Seasonal,
                QuestRecurrence.Once,
                QuestRecurrence.Unknown,
                QuestRecurrence.Unknown,
            ],
            quests.Select(q => q.Recurrence));
    }

    [Fact]
    public async Task Un_nom_avec_des_entites_html_est_decode()
    {
        var (client, _) = Create(new()
        {
            ["quests?per_page=100&page=1"] = """{"items":[{"id":1,"name":"Bonta &amp; Cania, l&rsquo;union","url":"u","section":[],"zone":[]}],"total":1,"total_pages":1}""",
        });

        var quest = Assert.Single(await client.GetQuestsAsync());

        Assert.Equal("Bonta & Cania, l’union", quest.Title);
        Assert.Equal(QuestSearch.Normalize("Bonta & Cania, l’union"), quest.SearchKey);
    }

    [Fact]
    public async Task Une_reponse_sans_nombre_de_pages_s_arrete_a_la_premiere()
    {
        var (client, routes) = Create(new()
        {
            ["quests?per_page=100&page=1"] = """{"items":[{"id":1,"name":"Seule","url":"u"}]}""",
        });

        var quests = await client.GetQuestsAsync();

        Assert.Single(quests);
        Assert.Single(routes.Asked);
    }

    [Fact]
    public async Task Une_liste_refusee_est_une_panne()
    {
        var (client, _) = Create([]);

        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetQuestsAsync());
    }

    [Fact]
    public async Task Les_donjons_perdent_leur_prefixe_et_gardent_clef_et_pierre()
    {
        var (client, _) = Create(new()
        {
            ["dungeons?per_page=100&page=1"] = """
                {"items":[
                  {"id":1452,"name":"[Donjon] Abraknydes","url":"https://papycha.fr/donjon-des-abraknydes/","kind":"dungeon","level":90,
                   "entrance_coordinates":"[-9,-14]","contact_npc":"Tronkny Baussope","key":{"id":1175,"name":"Clef des Abraknydes"},"soul_stone_size":"Moyenne","boss":"Abraknyde Ancestral"},
                  {"id":9,"name":"[Tanière] Arakne","url":"https://papycha.fr/taniere-arakne/","kind":"den","level":null,"key":null,"boss":null},
                  {"id":8,"name":"[Raid] Belladone","url":"https://papycha.fr/raid/","kind":"raid","level":200}
                ],"total":3,"total_pages":1}
                """,
        });

        var dungeons = await client.GetDungeonsAsync();

        var abra = dungeons[0];
        Assert.Equal(DungeonKind.Dungeon, abra.Kind);
        Assert.Equal("Abraknydes", abra.Title);
        Assert.Equal(QuestSearch.Normalize("Abraknydes"), abra.SearchKey);
        Assert.Equal(90, abra.Level);
        Assert.Equal("[-9,-14]", abra.Position);
        Assert.Equal("Tronkny Baussope", abra.Person);
        Assert.Equal("Clef des Abraknydes", abra.Key);
        Assert.Equal("Moyenne", abra.SoulStone);
        Assert.Equal("Abraknyde Ancestral", abra.Boss);
        Assert.Equal(string.Empty, dungeons[1].Boss);
        Assert.Equal(DungeonKind.Lair, dungeons[1].Kind);
        Assert.Equal("Arakne", dungeons[1].Title);
        Assert.Equal(string.Empty, dungeons[1].Key);
        Assert.Equal(0, dungeons[1].Level);
        Assert.Equal(DungeonKind.Raid, dungeons[2].Kind);
    }

    [Fact]
    public async Task Une_quete_servie_parmi_les_donjons_n_y_entre_pas()
    {
        // Seen on 2026-11-05: the 32 "On recherche…" quests came back from
        // /dungeons, kind "dungeon", still named "[Quête]" and still quests
        // on the site. The catalog keeps them as quests.
        var (client, _) = Create(new()
        {
            ["dungeons?per_page=100&page=1"] = """
                {"items":[
                  {"id":1452,"name":"[Donjon] Abraknydes","kind":"dungeon"},
                  {"id":10886,"name":"[Quête] On recherche Aermyne ‘Bracos’ Scalptaras","kind":"dungeon","entrance_coordinates":"[1,-17]"}
                ],"total":2,"total_pages":1}
                """,
        });

        var dungeon = Assert.Single(await client.GetDungeonsAsync());

        Assert.Equal(1452, dungeon.Id);
    }

    [Fact]
    public async Task La_pierre_d_ame_donnee_en_niveau_se_lit_comme_sa_taille()
    {
        // Seen on 2026-10-19: the API sends the level the stone captures
        // up to, 200, where it sent "Gigantesque", and the whole catalog
        // refresh failed on the first dungeon.
        var (client, _) = Create(new()
        {
            ["dungeons?per_page=100&page=1"] = """
                {"items":[
                  {"id":1,"name":"[Donjon] A","kind":"dungeon","soul_stone_size":50},
                  {"id":2,"name":"[Donjon] B","kind":"dungeon","soul_stone_size":100},
                  {"id":3,"name":"[Donjon] C","kind":"dungeon","soul_stone_size":150},
                  {"id":4,"name":"[Donjon] D","kind":"dungeon","soul_stone_size":200},
                  {"id":5,"name":"[Donjon] E","kind":"dungeon","soul_stone_size":75},
                  {"id":6,"name":"[Donjon] F","kind":"dungeon","soul_stone_size":null}
                ],"total":6,"total_pages":1}
                """,
        });

        var stones = (await client.GetDungeonsAsync()).Select(d => d.SoulStone);

        Assert.Equal(["Petite", "Moyenne", "Grande", "Gigantesque", "", ""], stones);
    }

    [Fact]
    public async Task Les_chemins_perdent_leur_prefixe()
    {
        var (client, _) = Create(new()
        {
            ["paths?per_page=100&page=1"] = """{"items":[{"id":3711,"name":"[Chemin] Aller sur l’Île d’Otomaï","url":"https://papycha.fr/aller-sur-lile-dotomai/"}],"total":1,"total_pages":1}""",
        });

        var path = Assert.Single(await client.GetPathsAsync());

        Assert.Equal(3711, path.Id);
        Assert.Equal("Aller sur l’Île d’Otomaï", path.Title);
        Assert.Equal("https://papycha.fr/aller-sur-lile-dotomai/", path.Url);
    }

    [Fact]
    public async Task Le_tampon_vient_du_statut()
    {
        var (client, _) = Create(new()
        {
            ["status"] = """{"name":"Papycha Public Content API","version":"0.1.6","enabled":true,"last_updated":"2026-10-15T19:00:06+00:00"}""",
        });

        var stamp = await client.GetStampAsync();

        Assert.Equal(new DateTimeOffset(2026, 10, 15, 19, 0, 6, TimeSpan.Zero), stamp?.Modified);
    }

    [Fact]
    public async Task Un_statut_illisible_rend_null()
    {
        var (missing, _) = Create([]);
        var (garbled, _) = Create(new() { ["status"] = "<html>maintenance</html>" });

        Assert.Null(await missing.GetStampAsync());
        Assert.Null(await garbled.GetStampAsync());
    }

    private sealed class SynchronousProgress(Action<QuestIndexingProgress> report) : IProgress<QuestIndexingProgress>
    {
        public void Report(QuestIndexingProgress value) => report(value);
    }
}
