using System.Globalization;
using DtHub.Core.Localization;
using DtHub.Core.Papycha;

namespace DtHub.Tests.Papycha;

public class QuestSearchTests
{
    [Theory]
    [InlineData("Le dragon d'Astrub", "le dragon d astrub")]
    [InlineData("Complètement givré", "completement givre")]
    [InlineData("Dans les pas du Chevalier de l’Automne", "dans les pas du chevalier de l automne")]
    [InlineData("Un nouveau Dofus ?", "un nouveau dofus")]
    [InlineData("  Étape   1/61  ", "etape 1 61")]
    [InlineData("Cœur brisé", "coeur brise")]
    [InlineData("L’œuf ou la Cawotte ?", "l oeuf ou la cawotte")]
    public void Un_titre_se_reduit_a_une_forme_comparable(string title, string expected)
    {
        // The site's titles carry accents and curly apostrophes;
        // nobody types them that way.
        Assert.Equal(expected, QuestSearch.Normalize(title));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("!?,.")]
    public void Une_saisie_sans_lettre_ne_filtre_rien(string? query)
    {
        Assert.Empty(QuestSearch.Terms(query));
        Assert.True(QuestSearch.Matches("le dragon d astrub", QuestSearch.Terms(query)));
    }

    [Fact]
    public void Les_mots_se_cherchent_dans_n_importe_quel_ordre()
    {
        var key = QuestSearch.Normalize("Le dragon d'Astrub");

        Assert.True(QuestSearch.Matches(key, QuestSearch.Terms("dragon astrub")));
        Assert.True(QuestSearch.Matches(key, QuestSearch.Terms("astrub dragon")));
        Assert.False(QuestSearch.Matches(key, QuestSearch.Terms("dragon bouftou")));
    }

    [Fact]
    public void Un_titre_qui_commence_par_la_recherche_passe_devant()
    {
        // We read left to right: the start of a title weighs more
        // than its middle.
        QuestSummary Quete(string title) => new()
        {
            Title = title,
            SearchKey = QuestSearch.Normalize(title),
        };

        var resultats = QuestSearch.Filter(
            [Quete("Un nouveau Dofus ?"), Quete("Dofus Cawotte")],
            "dofus");

        Assert.Equal("Dofus Cawotte", resultats[0].Title);
    }

    [Fact]
    public void Le_nombre_de_resultats_est_borne()
    {
        var quetes = Enumerable.Range(0, 200).Select(i => new QuestSummary
        {
            Title = $"Quête {i}",
            SearchKey = QuestSearch.Normalize($"Quête {i}"),
        });

        Assert.Equal(10, QuestSearch.Filter(quetes, "quete", limit: 10).Count);
    }

    [Fact]
    public void Une_quete_ne_se_trouve_plus_par_le_nom_de_sa_zone()
    {
        // It used to be found there, and that is what flooded the
        // search: "frigost" returned 177 quests, 173 of them through
        // the section alone. That intent is now served by the zones
        // group, which did not exist when the section was added here.
        var quete = new QuestSummary
        {
            Title = "Complètement givré",
            SearchKey = QuestSearch.Normalize("Complètement givré"),
        };

        Assert.Single(QuestSearch.Filter([quete], "givre"));
        Assert.Empty(QuestSearch.Filter([quete], "frigost"));
    }

    [Fact]
    public void Ce_qui_commence_par_le_mot_cherche_passe_devant()
    {
        // French titles often start with an article: without this
        // ranking, "Dragon Cochon" would get lost behind "Le dragon
        // d'Astrub".
        QuestSummary Quete(string title) => new()
        {
            Title = title,
            SearchKey = QuestSearch.Normalize(title),
        };

        var resultats = QuestSearch.Filter(
            [
                Quete("Le dragon d'Astrub"),
                Quete("Dragon Cochon"),
                Quete("Antre du Dragon"),
            ],
            "dragon");

        Assert.Equal(3, resultats.Count);
        Assert.Equal("Dragon Cochon", resultats[0].Title);
    }

    private static QuestSummary Quete(string titre, string succes = "") =>
        new()
        {
            Title = titre,
            SearchKey = QuestSearch.Normalize(titre),
            SuccessName = succes,
        };

    private static QuestSection Rubrique(int id, string nom) =>
        new() { Id = id, Name = nom, SearchKey = QuestSearch.Normalize(nom) };

    [Fact]
    public void La_recherche_trouve_une_rubrique_par_son_nom_anglais()
    {
        Strings.Speak(CultureInfo.GetCultureInfo("en"));

        try
        {
            var trouve = QuestSearch.Search([], [new QuestSection { Id = 135, Name = "Île de Frigost" }], [], [], "frigost island");

            Assert.Single(trouve.Zones);
        }
        finally
        {
            Strings.Speak(null);
        }
    }

    [Fact]
    public void En_anglais_le_nom_francais_d_une_rubrique_la_trouve_encore()
    {
        Strings.Speak(CultureInfo.GetCultureInfo("en"));

        try
        {
            var trouve = QuestSearch.Search([], [new QuestSection { Id = 135, Name = "Île de Frigost" }], [], [], "ile de frigost");

            Assert.Single(trouve.Zones);
        }
        finally
        {
            Strings.Speak(null);
        }
    }

    [Fact]
    public void La_recherche_distingue_les_zones_les_succes_et_les_quetes()
    {
        QuestSummary[] quetes =
        [
            Quete("Bienvenue à Frigost", "Les survivants de Frigost"),
            Quete("Complètement givré", "Les survivants de Frigost"),
            Quete("Le dragon d'Astrub", "Devenir une légende"),
        ];

        QuestSection[] rubriques = [Rubrique(135, "Île de Frigost"), Rubrique(18, "Astrub")];

        var trouve = QuestSearch.Search(quetes, rubriques, [], [], "frigost");

        Assert.Equal("Île de Frigost", Assert.Single(trouve.Zones).Name);
        Assert.Equal("Les survivants de Frigost", Assert.Single(trouve.Successes));

        // "Complètement givré" takes place in Frigost but does not
        // say so in its name: it belongs to the zone, not to the
        // quests group.
        Assert.Equal("Bienvenue à Frigost", Assert.Single(trouve.Quests).Title);
    }

    [Fact]
    public void Un_succes_se_cherche_par_son_nom()
    {
        // Achievements were not searchable by any path, even though
        // the catalog carries more than 100 of them.
        QuestSummary[] quetes =
        [
            Quete("Une quête", "Intérimaire frigostien"),
            Quete("Une autre", "Intérimaire frigostien"),
            Quete("Une troisième", "Objets trouvés"),
        ];

        var trouve = QuestSearch.Search(quetes, [], [], [], "interimaire");

        Assert.Equal("Intérimaire frigostien", Assert.Single(trouve.Successes));
    }

    [Fact]
    public void Une_zone_se_cherche_sous_le_nom_qu_on_affiche()
    {
        // The list shows "Port de Madrestam"; searching for what is
        // displayed must work, even if the catalog names the section
        // differently.
        QuestSection[] rubriques = [Rubrique(-4, "Quêtes du Port de Madrestam")];

        var trouve = QuestSearch.Search([], rubriques, [], [], "madrestam");

        Assert.Single(trouve.Zones);
    }

    [Fact]
    public void Une_recherche_vide_ne_rend_rien()
    {
        // Otherwise the zones list would be replaced by the entire
        // catalog as soon as the field is emptied.
        Assert.True(QuestSearch.Search([Quete("Une quête")], [], [], [], "  ").IsEmpty);
        Assert.True(QuestSearch.Search([Quete("Une quête")], [], [], [], null).IsEmpty);
    }

    [Fact]
    public void Une_cle_d_avant_les_ligatures_se_trouve_aussi()
    {
        // The embedded catalog and the players' caches carry keys built
        // before "œ" became "oe": they must answer without a rebuild.
        Assert.True(QuestSearch.Matches("cœur brise", QuestSearch.Terms("coeur")));
    }

    private static QuestSummary Quete(int id, string titre) =>
        new() { Id = id, Title = titre, Url = $"https://papycha.fr/q{id}/", SearchKey = QuestSearch.Normalize(titre) };

    private static readonly QuestSummary Boules = Quete(4281, "T’as les boules");

    private static IReadOnlyList<SearchHint> Indices(QuestSummary quete) => quete.Id == 4281
        ? [new SearchHint(Strings.Get("HintNpc"), "Hanniboul Smisse"), new SearchHint(Strings.Get("HintObjective"), "Donjon Kanniboul"), new SearchHint(Strings.Get("HintObjective"), "Utiliser le canon pour se rendre sur l'île de Moon")]
        : [];

    [Fact]
    public void Une_quete_se_trouve_par_un_objectif_du_jeu()
    {
        var trouve = QuestSearch.Search([Boules], [], [], [], "kanniboul", questHints: Indices);

        Assert.Equal(Boules, Assert.Single(trouve.Quests));
        Assert.Equal(Strings.Format("HintReason", Strings.Get("HintObjective"), "Donjon Kanniboul"), trouve.Reasons[Boules.Url]);
    }

    [Fact]
    public void Le_titre_passe_avant_un_indice()
    {
        var moon = Quete(1, "Investigations à Moon.");

        var trouve = QuestSearch.Search([Boules, moon], [], [], [], "moon", questHints: Indices);

        Assert.Equal([moon, Boules], trouve.Quests);
        Assert.False(trouve.Reasons.ContainsKey(moon.Url));
    }

    [Fact]
    public void Les_mots_peuvent_se_partager_entre_titre_et_indice()
    {
        var trouve = QuestSearch.Search([Boules], [], [], [], "boules moon", questHints: Indices);

        Assert.Single(trouve.Quests);
        Assert.StartsWith(Strings.Get("HintObjective"), trouve.Reasons[Boules.Url], StringComparison.Ordinal);
    }

    [Fact]
    public void Sans_indices_la_recherche_lit_les_titres()
    {
        Assert.Empty(QuestSearch.Search([Boules], [], [], [], "kanniboul").Quests);
        Assert.Single(QuestSearch.Search([Boules], [], [], [], "boules").Quests);
    }

    [Fact]
    public void Un_donjon_se_trouve_par_son_boss()
    {
        var donjon = new DungeonSummary { Id = 1, Title = "Cimetière des Mastodontes", Url = "https://papycha.fr/d1/", SearchKey = "cimetiere des mastodontes", Boss = "Jorbak", Person = "Grand Oldu" };

        var trouve = QuestSearch.Search([], [], [donjon], [], "jorbak");

        Assert.Single(trouve.Dungeons);
        Assert.Equal(Strings.Format("HintReason", Strings.Get("HintBoss"), "Jorbak"), trouve.Reasons[donjon.Url]);
    }

    [Fact]
    public void Un_guide_se_trouve_par_sa_rubrique_et_reste_hors_des_chemins()
    {
        var guide = new PathSummary { Id = -1, Title = "Monter son métier Mineur", Url = "https://papycha.fr/guide-mineur/", SearchKey = "monter son metier mineur", Side = PathSide.Guides, Heading = "GuideHeadingJobs" };
        var chemin = new PathSummary { Id = 2, Title = "Métiers d'Astrub", Url = "https://papycha.fr/c/", SearchKey = "metiers d astrub" };

        var trouve = QuestSearch.Search([], [], [], [guide, chemin], QuestSearch.Normalize(Strings.Get("GuideHeadingJobs")));

        Assert.Equal(guide, Assert.Single(trouve.Guides));
        Assert.DoesNotContain(guide, trouve.Paths);
    }

    [Fact]
    public void La_zone_d_une_quete_ne_la_fait_pas_trouver()
    {
        var quete = Quete(9, "Le maître des clefs") with { SectionId = 135, SectionIds = [135] };

        var trouve = QuestSearch.Search([quete], [new QuestSection { Id = 135, Name = "Île de Frigost" }], [], [], "frigost", questHints: _ => []);

        Assert.Empty(trouve.Quests);
    }
}
