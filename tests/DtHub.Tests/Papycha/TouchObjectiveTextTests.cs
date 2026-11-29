using DtHub.Core.Papycha;

namespace DtHub.Tests.Papycha;

public class TouchObjectiveTextTests
{
    private static string? Name(TouchHole kind, int id) => (kind, id) switch
    {
        (TouchHole.Npc, 447) or (TouchHole.Npc, 119) => "Invented NPC",
        (TouchHole.Item, 1746) => "Invented item",
        (TouchHole.Text, 662825) => "Free text",
        (TouchHole.Monster, 31) => "Invented monster",
        _ => null,
    };

    [Fact]
    public void Aller_voir_prend_le_nom_du_PNJ() =>
        Assert.Equal("Talk to Invented NPC", TouchObjectiveText.Fill("Talk to #1", 1, [447], Name));

    [Fact]
    public void Ramener_des_objets_remplit_les_trois_trous() =>
        Assert.Equal(
            "Take 2 Invented item to Invented NPC",
            TouchObjectiveText.Fill("Take #3 #2 to #1", 3, [119, 1746, 2], Name));

    [Fact]
    public void Un_texte_libre_vient_des_textes() =>
        Assert.Equal("Free text", TouchObjectiveText.Fill("#1", 0, [662825], Name));

    [Fact]
    public void Vaincre_en_un_combat_nomme_le_monstre_du_premier_trou() =>
        Assert.Equal(
            "Defeat 3 Invented monster in a single fight.",
            TouchObjectiveText.Fill("Defeat #2 #1 in a single fight.", 6, [31, 3], Name));

    [Fact]
    public void Un_nom_manquant_laisse_le_numero() =>
        Assert.Equal("Talk to 5", TouchObjectiveText.Fill("Talk to #1", 1, [5], Name));

    [Fact]
    public void Les_noms_d_un_objectif_suivent_ses_trous()
    {
        Dictionary<int, string> monstres = new() { [2960] = "Jorbak", [7] = "Faux monstre" };
        Dictionary<int, string> objets = new() { [55] = "Clef du Donjon Kanniboul" };

        Assert.Equal(["Jorbak"], TouchObjectiveText.Names(new TouchObjective(45, [2960], 55), monstres, objets));
        Assert.Equal(["Jorbak"], TouchObjectiveText.Names(new TouchObjective(6, [2960, 1], 55), monstres, objets));
        Assert.Empty(TouchObjectiveText.Names(new TouchObjective(7, [7], 55), monstres, objets));
        Assert.Equal(["Clef du Donjon Kanniboul"], TouchObjectiveText.Names(new TouchObjective(3, [99, 55, 1], 55), monstres, objets));
        Assert.Equal(["Donjon Kanniboul"], TouchObjectiveText.Names(new TouchObjective(4, [55586], 55, "Donjon Kanniboul"), monstres, objets));
    }
}
