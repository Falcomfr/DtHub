using DtHub.Core.Localization;
using DtHub.Core.Papycha;
using DtHub.Infrastructure.Papycha;

using Microsoft.Extensions.Logging.Abstractions;

namespace DtHub.Tests.Papycha;

public class PapychaGuidesTests
{
    private static readonly PapychaGuideList Liste = new()
    {
        Guides =
        [
            new GuideEntry("Comment obtenir un Masque Kanniboul", "https://papycha.fr/guide-comment-obtenir-un-masque-kanniboul/", "GuideHeadingDofusItems"),
            new GuideEntry("Obtenir le sort Cawotte", "https://papycha.fr/obtenir-le-sort-cawotte/", "GuideHeadingDofusItems"),
        ],
        Quests = [new QuestSummary { Id = 48734, Title = "Troubles à Bonta", Url = "https://papycha.fr/quete-troubles-a-bonta/", SectionId = 682, SectionIds = [682] }],
    };

    private static QuestCatalogDocument Catalogue() => new()
    {
        Quests = [new QuestSummary { Id = 1, Title = "A" }],
        Paths =
        [
            new PathSummary { Id = 6210, Title = "Obtenir le sort Cawotte", Url = "https://papycha.fr/obtenir-le-sort-cawotte" },
            new PathSummary { Id = 3574, Title = "Aller sur l’île de Moon", Url = "https://papycha.fr/tuto-aller-sur-lile-de-moon/" },
        ],
    };

    [Fact]
    public void Les_guides_s_ajoutent_sous_les_guides_et_le_chemin_de_l_api_s_efface()
    {
        var guide = PapychaGuides.Apply(Catalogue(), Liste);

        var guides = guide.Paths.Where(p => p.Side == PathSide.Guides).ToList();
        Assert.Equal(2, guides.Count);
        Assert.All(guides, g => Assert.True(g.Id < 0));
        Assert.Equal(QuestSearch.Normalize("Comment obtenir un Masque Kanniboul"), guides[0].SearchKey);
        Assert.Equal("GuideHeadingDofusItems", guides[0].Heading);
        Assert.Equal([3574], guide.Paths.Where(p => p.Side != PathSide.Guides).Select(p => p.Id));
    }

    [Fact]
    public void Une_quete_absente_s_ajoute()
    {
        var guide = PapychaGuides.Apply(Catalogue(), Liste);

        var quete = guide.Quests.Single(q => q.Id == 48734);
        Assert.Equal(QuestSearch.Normalize("Troubles à Bonta"), quete.SearchKey);
        Assert.Equal(2, guide.Quests.Count);
    }

    [Fact]
    public void La_quete_de_l_api_l_emporte_sur_la_liste()
    {
        var catalogue = Catalogue();
        catalogue.Quests.Add(new QuestSummary { Id = 48734, Title = "Troubles à Bonta (API)" });

        var guide = PapychaGuides.Apply(catalogue, Liste);

        Assert.Equal("Troubles à Bonta (API)", guide.Quests.Single(q => q.Id == 48734).Title);
    }

    [Fact]
    public void Le_catalogue_d_origine_n_est_pas_touche()
    {
        var catalogue = Catalogue();

        PapychaGuides.Apply(catalogue, Liste);

        Assert.Equal(2, catalogue.Paths.Count);
        Assert.Single(catalogue.Quests);
    }

    [Fact]
    public void La_liste_embarquee_range_chaque_guide_sous_une_rubrique_connue()
    {
        var liste = new EmbeddedQuestCatalogSnapshot(NullLogger<EmbeddedQuestCatalogSnapshot>.Instance).LoadGuides();

        Assert.Equal(98, liste.Guides.Count);
        Assert.Equal([48734, 48747, 48969, 49416, 49464], liste.Quests.Select(q => q.Id).Order());
        Assert.All(liste.Guides, g =>
        {
            Assert.StartsWith("https://papycha.fr/", g.Url, StringComparison.Ordinal);
            Assert.NotEqual(g.Heading, Strings.Get(g.Heading));
        });
        Assert.Equal(liste.Guides.Count, liste.Guides.Select(g => g.Url).Distinct().Count());
    }
}
