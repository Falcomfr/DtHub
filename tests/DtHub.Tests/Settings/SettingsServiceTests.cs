using DtHub.Core.Dofus;
using DtHub.Core.Hotkeys;
using DtHub.Core.Papycha;
using DtHub.Core.Scrcpy;
using DtHub.Core.Settings;
using DtHub.Core.Windows;
using DtHub.Infrastructure.Storage;

using Microsoft.Extensions.Logging.Abstractions;

namespace DtHub.Tests.Settings;

public sealed class SettingsServiceTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(), "dthub-settings-" + Guid.NewGuid().ToString("N"));

    private readonly JsonDocumentStore<AppSettingsDocument> _store;
    private readonly SettingsService _service;

    public SettingsServiceTests()
    {
        _store = new JsonDocumentStore<AppSettingsDocument>(
            Path.Combine(_directory, "settings.json"), NullLogger.Instance);

        _service = new SettingsService(_store);
    }

    // Named sessions

    private static StoredInstance Compte(int user) => new()
    {
        DeviceId = "phone",
        UserId = user,
        PackageName = "com.ankama.dofustouch",
        UserName = $"Profil {user}",
    };

    [Fact]
    public async Task Une_session_enregistree_se_relit()
    {
        var xspace = Compte(999);

        await _service.UpdateAsync(s => s.Instances.Add(xspace));

        Assert.True(await _service.SaveLaunchProfileAsync("Solo", [xspace.Key]));

        var profils = await _service.GetLaunchProfilesAsync();

        Assert.Single(profils);
        Assert.Equal("Solo", profils[0].Name);
        Assert.Equal([xspace.Key], profils[0].InstanceKeys);
    }

    [Fact]
    public async Task Une_session_sans_nom_est_refusee()
    {
        Assert.False(await _service.SaveLaunchProfileAsync("   ", ["x"]));
        Assert.Empty(await _service.GetLaunchProfilesAsync());
    }

    [Fact]
    public async Task Enregistrer_deux_fois_le_meme_nom_remplace()
    {
        // The natural way to fix a profile is to save it again. Refusing that
        // would force deleting it first.
        await _service.SaveLaunchProfileAsync("Duo", ["a"]);
        await _service.SaveLaunchProfileAsync("duo", ["b", "c"]);

        var profils = await _service.GetLaunchProfilesAsync();

        Assert.Single(profils);
        Assert.Equal(["b", "c"], profils[0].InstanceKeys);
    }

    [Fact]
    public async Task Mettre_a_jour_un_profil_lui_garde_sa_place()
    {
        // Updated in place: a profile that jumped to the bottom of the list
        // each time looked like a new one.
        await _service.SaveLaunchProfileAsync("Duo", ["a"]);
        await _service.SaveLaunchProfileAsync("Trio", ["b"]);
        await _service.SaveLaunchProfileAsync("Duo", ["c"]);

        var profils = await _service.GetLaunchProfilesAsync();

        Assert.Equal(["Duo", "Trio"], profils.Select(p => p.Name));
        Assert.Equal(["c"], profils[0].InstanceKeys);
    }

    [Fact]
    public async Task Appliquer_une_session_coche_les_siens_et_decoche_les_autres()
    {
        var principal = Compte(0);
        var xspace = Compte(999);

        await _service.UpdateAsync(s =>
        {
            s.Instances.Add(principal);
            s.Instances.Add(xspace);
            s.Instances.ForEach(i => i.IsEnabled = true);
        });

        await _service.SaveLaunchProfileAsync("Solo", [xspace.Key]);

        Assert.Equal([xspace.Key], await _service.ApplyLaunchProfileAsync("Solo"));

        var document = await _service.GetAsync();

        Assert.False(document.Instances.Find(i => i.Key == principal.Key)!.IsEnabled);
        Assert.True(document.Instances.Find(i => i.Key == xspace.Key)!.IsEnabled);
    }

    [Fact]
    public async Task Un_profil_liste_ses_comptes_dans_l_ordre_du_rangement()
    {
        var premier = Compte(0);
        var second = Compte(999);

        await _service.UpdateAsync(s =>
        {
            s.Instances.Add(premier);
            s.Instances.Add(second);
            premier.Order = 0;
            second.Order = 1;
        });

        // The caller passes them out of order: the rank is what counts, since
        // it is what the list shows and what the tabs follow.
        await _service.SaveLaunchProfileAsync("Duo", [second.Key, premier.Key]);

        Assert.Equal(
            [premier.Key, second.Key],
            (await _service.GetLaunchProfilesAsync()).Single().InstanceKeys);
    }

    [Fact]
    public async Task Ouvrir_un_profil_ne_derange_pas_l_ordre_des_comptes()
    {
        var premier = Compte(0);
        var second = Compte(999);

        await _service.UpdateAsync(s =>
        {
            s.Instances.Add(premier);
            s.Instances.Add(second);
            premier.Order = 0;
            second.Order = 1;
        });

        await _service.SaveLaunchProfileAsync("Duo", [premier.Key, second.Key]);

        // Reordering with the mouse happens after the profile is saved.
        await _service.MoveInstanceAsync(second.Key, premier.Key, above: true);

        await _service.ApplyLaunchProfileAsync("Duo");

        // The profile must not undo it: order is a general setting, and since
        // the startup profile opens on its own, it would have undone it on
        // every launch.
        var rangs = await _service.GetInstanceRanksAsync();

        Assert.Equal(0, rangs[second.Key]);
        Assert.Equal(1, rangs[premier.Key]);
    }

    [Fact]
    public async Task Un_profil_retient_le_son_et_le_presse_papiers()
    {
        var xspace = Compte(999);

        await _service.UpdateAsync(s =>
        {
            s.Instances.Add(xspace);
            s.AudioEnabled = true;
            s.ClipboardSyncEnabled = false;
        });

        await _service.SaveLaunchProfileAsync("Solo", [xspace.Key]);

        // Settings change after the save: the profile must restore the state
        // at the moment of saving, not the last one known.
        await _service.UpdateAsync(s =>
        {
            s.AudioEnabled = false;
            s.ClipboardSyncEnabled = true;
        });

        await _service.ApplyLaunchProfileAsync("Solo");

        var document = await _service.GetAsync();

        Assert.True(document.AudioEnabled);
        Assert.False(document.ClipboardSyncEnabled);
    }

    [Fact]
    public async Task Un_profil_en_onglets_retient_la_place_du_cadre()
    {
        var xspace = Compte(999);

        await _service.UpdateAsync(s =>
        {
            s.Instances.Add(xspace);
            xspace.IsTabbed = true;
            s.WindowPlacements[SettingsService.TabsPlacementKey] =
                new WindowPlacement { Left = 40, Top = 60, Right = 1240, Bottom = 735 };
        });

        await _service.SaveLaunchProfileAsync("Duo", [xspace.Key]);

        await _service.UpdateAsync(s =>
            s.WindowPlacements[SettingsService.TabsPlacementKey] =
                new WindowPlacement { Left = 0, Top = 0, Right = 800, Bottom = 500 });

        await _service.ApplyLaunchProfileAsync("Duo");

        var cadre = (await _service.GetAsync())
            .WindowPlacements[SettingsService.TabsPlacementKey];

        Assert.Equal(40, cadre.Left);
        Assert.Equal(1240, cadre.Right);
    }

    [Fact]
    public async Task Un_profil_sans_onglets_laisse_le_cadre_ou_il_est()
    {
        // Remembering the frame's position on a profile that hosts nothing
        // would move the frame of another profile when opening it.
        var xspace = Compte(999);

        await _service.UpdateAsync(s =>
        {
            s.Instances.Add(xspace);
            s.WindowPlacements[SettingsService.TabsPlacementKey] =
                new WindowPlacement { Left = 40, Top = 60, Right = 1240, Bottom = 735 };
        });

        await _service.SaveLaunchProfileAsync("Libre", [xspace.Key]);

        Assert.Null(
            (await _service.GetLaunchProfilesAsync())
                .Single(p => p.Name == "Libre").TabsWindow);

        await _service.UpdateAsync(s =>
            s.WindowPlacements[SettingsService.TabsPlacementKey] =
                new WindowPlacement { Left = 5, Top = 5, Right = 805, Bottom = 505 });

        await _service.ApplyLaunchProfileAsync("Libre");

        Assert.Equal(
            5,
            (await _service.GetAsync()).WindowPlacements[SettingsService.TabsPlacementKey].Left);
    }

    [Fact]
    public async Task Une_session_inconnue_ne_touche_a_rien()
    {
        var principal = Compte(0);

        await _service.UpdateAsync(s =>
        {
            s.Instances.Add(principal);
            principal.IsEnabled = true;
        });

        Assert.Empty(await _service.ApplyLaunchProfileAsync("Fantôme"));

        Assert.True((await _service.GetAsync()).Instances[0].IsEnabled);
    }

    [Fact]
    public async Task Supprimer_la_session_du_demarrage_remet_a_aucun()
    {
        // Leaving a default that points to nothing would give a startup that
        // does not open what is expected, with nothing to explain why.
        await _service.SaveLaunchProfileAsync("Solo", ["a"]);
        await _service.SetDefaultLaunchProfileAsync("Solo");

        Assert.Equal("Solo", await _service.GetDefaultLaunchProfileAsync());

        await _service.DeleteLaunchProfileAsync("Solo");

        Assert.Empty(await _service.GetLaunchProfilesAsync());
        Assert.Null(await _service.GetDefaultLaunchProfileAsync());
    }

    [Fact]
    public async Task Supprimer_une_autre_session_laisse_le_demarrage_en_place()
    {
        await _service.SaveLaunchProfileAsync("Solo", ["a"]);
        await _service.SaveLaunchProfileAsync("Duo", ["a", "b"]);
        await _service.SetDefaultLaunchProfileAsync("Solo");

        await _service.DeleteLaunchProfileAsync("Duo");

        Assert.Equal("Solo", await _service.GetDefaultLaunchProfileAsync());
    }

    [Fact]
    public async Task Ne_rien_ouvrir_au_demarrage_se_retient_et_par_defaut_on_rouvre()
    {
        Assert.False((await _service.GetAsync()).OpenNothingAtStartup);

        await _service.SetOpenNothingAtStartupAsync();

        Assert.True((await _service.GetAsync()).OpenNothingAtStartup);
    }

    [Fact]
    public async Task Ne_rien_ouvrir_oublie_la_team_du_demarrage()
    {
        await _service.SaveLaunchProfileAsync("Solo", ["a"]);
        await _service.SetDefaultLaunchProfileAsync("Solo");

        await _service.SetOpenNothingAtStartupAsync();

        Assert.Null(await _service.GetDefaultLaunchProfileAsync());
    }

    [Fact]
    public async Task Choisir_une_team_ou_rouvrir_efface_ne_rien_ouvrir()
    {
        await _service.SaveLaunchProfileAsync("Solo", ["a"]);

        await _service.SetOpenNothingAtStartupAsync();
        await _service.SetDefaultLaunchProfileAsync("Solo");
        Assert.False((await _service.GetAsync()).OpenNothingAtStartup);
        Assert.Equal("Solo", await _service.GetDefaultLaunchProfileAsync());

        await _service.SetOpenNothingAtStartupAsync();
        await _service.SetDefaultLaunchProfileAsync(null);
        Assert.False((await _service.GetAsync()).OpenNothingAtStartup);
    }

    [Fact]
    public async Task Ne_rien_ouvrir_ne_fait_suivre_aucune_team()
    {
        await _service.SaveLaunchProfileAsync("Solo", ["a"]);
        await _service.SetOpenNothingAtStartupAsync();

        await _service.UpdateAsync(s => s.Quality = StreamQuality.Low);

        var team = Assert.Single(await _service.GetLaunchProfilesAsync());
        Assert.NotEqual(StreamQuality.Low, team.Quality);
    }

    [Fact]
    public async Task Le_demarrage_se_remet_a_aucun()
    {
        await _service.SaveLaunchProfileAsync("Solo", ["a"]);
        await _service.SetDefaultLaunchProfileAsync("Solo");

        await _service.SetDefaultLaunchProfileAsync(null);

        Assert.Null(await _service.GetDefaultLaunchProfileAsync());
    }

    [Fact]
    public async Task Un_demarrage_qui_designe_une_session_absente_vaut_aucun()
    {
        // A file edited by hand can name anything.
        await _service.UpdateAsync(s => s.DefaultLaunchProfile = "Disparue");

        await _service.SetDefaultLaunchProfileAsync("Disparue");

        Assert.Null(await _service.GetDefaultLaunchProfileAsync());
    }

    [Fact]
    public async Task Un_profil_retient_les_positions_et_les_reglages()
    {
        var xspace = Compte(999);

        await _service.UpdateAsync(s =>
        {
            s.Instances.Add(xspace);
            xspace.Window = new StoredWindowRect { X = 40, Y = 50, Width = 1280, Height = 720 };
            s.Quality = StreamQuality.Maximum;
            s.GameZoom = GameZoom.Close;
            s.GameAnchor = WindowAnchor.BottomRight;
            s.CustomSizePercent = 85;
        });

        await _service.SaveLaunchProfileAsync("Solo donjon", [xspace.Key]);

        var profil = (await _service.GetLaunchProfilesAsync())[0];

        Assert.Equal(1280, profil.Windows[xspace.Key].Width);
        Assert.Equal(40, profil.Windows[xspace.Key].X);
        Assert.Equal(StreamQuality.Maximum, profil.Quality);
        Assert.Equal(GameZoom.Close, profil.GameZoom);
        Assert.Equal(WindowAnchor.BottomRight, profil.GameAnchor);
        Assert.Equal(85, profil.CustomSizePercent);
    }

    [Fact]
    public async Task Ouvrir_un_profil_restitue_positions_et_reglages()
    {
        var xspace = Compte(999);

        await _service.UpdateAsync(s =>
        {
            s.Instances.Add(xspace);
            xspace.Window = new StoredWindowRect { X = 40, Y = 50, Width = 1280, Height = 720 };
            s.Quality = StreamQuality.Maximum;
            s.GameZoom = GameZoom.Close;
        });

        await _service.SaveLaunchProfileAsync("Solo donjon", [xspace.Key]);

        // Everything is disturbed, as another game session would do.
        await _service.UpdateAsync(s =>
        {
            s.Instances[0].Window = new StoredWindowRect { X = 900, Y = 900, Width = 640, Height = 360 };
            s.Quality = StreamQuality.Low;
            s.GameZoom = GameZoom.Widest;
        });

        await _service.ApplyLaunchProfileAsync("Solo donjon");

        var document = await _service.GetAsync();

        Assert.Equal(1280, document.Instances[0].Window!.Width);
        Assert.Equal(40, document.Instances[0].Window!.X);
        Assert.Equal(StreamQuality.Maximum, document.Quality);
        Assert.Equal(GameZoom.Close, document.GameZoom);
    }

    // The startup team follows the player's changes

    private async Task DeuxTeamsDontUneAuDemarrageAsync()
    {
        var xspace = Compte(999);
        await _service.UpdateAsync(s => s.Instances.Add(xspace));
        await _service.SaveLaunchProfileAsync("Demarrage", [xspace.Key]);
        await _service.SaveLaunchProfileAsync("Autre", [xspace.Key]);
        await _service.SetDefaultLaunchProfileAsync("Demarrage");
    }

    [Fact]
    public async Task Changer_la_qualite_met_a_jour_la_team_de_demarrage()
    {
        await DeuxTeamsDontUneAuDemarrageAsync();

        await _service.SetQualityAsync(StreamQuality.Maximum);
        await _service.UpdateAsync(s => s.Quality = StreamQuality.Low);
        await _service.ApplyLaunchProfileAsync("Demarrage");

        Assert.Equal(StreamQuality.Low, (await _service.GetAsync()).Quality);
    }

    [Fact]
    public async Task Changer_la_qualite_ne_touche_pas_une_team_qui_n_est_pas_au_demarrage()
    {
        await DeuxTeamsDontUneAuDemarrageAsync();
        var avant = (await _service.GetLaunchProfilesAsync()).Single(p => p.Name == "Autre").Quality;

        await _service.SetQualityAsync(avant == StreamQuality.Low ? StreamQuality.Maximum : StreamQuality.Low);

        var autre = (await _service.GetLaunchProfilesAsync()).Single(p => p.Name == "Autre");
        Assert.Equal(avant, autre.Quality);
    }

    [Fact]
    public async Task Sans_team_au_demarrage_aucune_team_ne_change()
    {
        await DeuxTeamsDontUneAuDemarrageAsync();
        await _service.SetDefaultLaunchProfileAsync(null);
        var avant = (await _service.GetLaunchProfilesAsync()).Select(p => p.Quality).ToList();
        var autre = avant[0] == StreamQuality.Low ? StreamQuality.Maximum : StreamQuality.Low;

        await _service.SetQualityAsync(autre);

        Assert.Equal(avant, (await _service.GetLaunchProfilesAsync()).Select(p => p.Quality));
    }

    [Fact]
    public async Task Changer_le_son_ou_le_zoom_met_a_jour_la_team_de_demarrage()
    {
        await DeuxTeamsDontUneAuDemarrageAsync();
        var audio = !(await _service.GetAsync()).AudioEnabled;

        await _service.SetAudioEnabledAsync(audio);
        await _service.SetZoomAsync(GameZoom.Widest);

        var profils = await _service.GetLaunchProfilesAsync();
        var demarrage = profils.Single(p => p.Name == "Demarrage");
        Assert.Equal(audio, demarrage.AudioEnabled);
        Assert.Equal(GameZoom.Widest, demarrage.GameZoom);
        Assert.NotEqual(GameZoom.Widest, profils.Single(p => p.Name == "Autre").GameZoom);
    }

    [Fact]
    public async Task Ouvrir_une_team_a_la_main_ne_recopie_pas_ses_reglages_dans_celle_du_demarrage()
    {
        await DeuxTeamsDontUneAuDemarrageAsync();
        await _service.SetZoomAsync(GameZoom.Close);
        await _service.SaveLaunchProfileAsync("Autre", [(await _service.GetAsync()).Instances[0].Key]);
        await _service.SetZoomAsync(GameZoom.Widest);

        await _service.ApplyLaunchProfileAsync("Autre");

        var demarrage = (await _service.GetLaunchProfilesAsync()).Single(p => p.Name == "Demarrage");
        Assert.Equal(GameZoom.Widest, demarrage.GameZoom);
    }

    [Fact]
    public async Task Un_profil_qui_ne_place_pas_un_compte_lui_laisse_sa_position()
    {
        // This is the case of a profile saved before profiles carried
        // positions: it must open its accounts, not send them all back to the
        // anchor.
        var xspace = Compte(999);
        var place = new StoredWindowRect { X = 7, Y = 8, Width = 640, Height = 360 };

        await _service.UpdateAsync(s =>
        {
            s.Instances.Add(xspace);
            xspace.Window = place;
            s.LaunchProfiles.Add(new StoredLaunchProfile
            {
                Name = "Ancien",
                InstanceKeys = [xspace.Key],
            });
        });

        await _service.ApplyLaunchProfileAsync("Ancien");

        var document = await _service.GetAsync();

        Assert.True(document.Instances[0].IsEnabled);
        Assert.Equal(7, document.Instances[0].Window!.X);
    }

    [Fact]
    public async Task Le_resume_dit_la_qualite_quand_elle_sort_de_l_ordinaire()
    {
        var xspace = Compte(999);

        await _service.UpdateAsync(s =>
        {
            s.Instances.Add(xspace);
            s.Quality = StreamQuality.Maximum;
        });

        await _service.SaveLaunchProfileAsync("Solo", [xspace.Key]);

        var document = await _service.GetAsync();
        var resume = LaunchProfiles.Describe(document.LaunchProfiles[0], document.Instances);

        Assert.Contains("qualité très haute", resume, StringComparison.Ordinal);
    }

    public void Dispose()
    {
        _service.Dispose();
        _store.Dispose();

        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private static DofusInstance Instance(int userId, string deviceId = "MATERIEL123") => new()
    {
        DeviceId = deviceId,
        DeviceName = "Xiaomi 13T",
        UserId = userId,
        UserName = userId == 0 ? "Alice Martin" : "XSpace",
        PackageName = DofusPackages.DofusTouch,
        LaunchComponent = "com.ankama.dofustouch/.MainActivity",
        IsDeviceConnected = true,
    };

    [Fact]
    public async Task Les_reglages_font_l_aller_retour_sans_rien_perdre()
    {
        await _service.MergeInstancesAsync([Instance(0), Instance(999)], CancellationToken.None);
        await _service.SetInstanceQualityAsync(Instance(999).Key, StreamQuality.Low, CancellationToken.None);
        await _service.SetQualityAsync(StreamQuality.Maximum, CancellationToken.None);

        var emporte = await _service.ExportAsync(CancellationToken.None);

        // Everything is wiped, as on a fresh machine.
        await _service.UpdateAsync(s => { s.Instances.Clear(); s.Quality = StreamQuality.Medium; }, CancellationToken.None);

        Assert.Equal(BackupVerdict.Usable, await _service.ImportAsync(emporte, CancellationToken.None));

        var settings = await _service.GetAsync(CancellationToken.None);

        Assert.Equal(2, settings.Instances.Count);
        Assert.Equal(StreamQuality.Maximum, settings.Quality);

        var mule = settings.Instances.Single(i => i.UserId == 999);

        Assert.Equal(StreamQuality.Low, mule.Quality);
    }

    [Fact]
    public async Task Un_fichier_qu_on_ne_sait_pas_lire_ne_touche_a_rien()
    {
        await _service.MergeInstancesAsync([Instance(999)], CancellationToken.None);

        foreach (var (contenu, attendu) in new (string, BackupVerdict)[]
                 {
                     ("pas du json", BackupVerdict.Unreadable),
                     ("""{ "quelque": "chose" }""", BackupVerdict.Foreign),
                     ($$"""{ "schemaVersion": {{AppSettingsDocument.CurrentSchemaVersion + 5}}, "instances": [] }""",
                         BackupVerdict.TooNew),
                 })
        {
            Assert.Equal(attendu, await _service.ImportAsync(contenu, CancellationToken.None));
        }

        var settings = await _service.GetAsync(CancellationToken.None);

        Assert.Single(settings.Instances);
    }

    [Fact]
    public async Task Le_temps_de_jeu_s_accumule_et_se_relit()
    {
        await _service.MergeInstancesAsync([Instance(999)], CancellationToken.None);

        var mule = Instance(999).Key;

        await _service.AddPlaytimeAsync(mule, 600, CancellationToken.None);
        await _service.AddPlaytimeAsync(mule, 900, CancellationToken.None);

        var apres = await _service.MergeInstancesAsync([Instance(999)], CancellationToken.None);

        Assert.Equal(1500, Assert.Single(apres).PlayedThisWeek);
    }

    [Fact]
    public async Task Une_session_d_une_poignee_de_secondes_ne_compte_pas()
    {
        // Opening and immediately closing again is not play time, and writing
        // it would cause a needless file write.
        await _service.MergeInstancesAsync([Instance(999)], CancellationToken.None);

        await _service.AddPlaytimeAsync(Instance(999).Key, 5, CancellationToken.None);

        var settings = await _service.GetAsync(CancellationToken.None);

        Assert.Empty(Assert.Single(settings.Instances).Playtime);
    }

    [Fact]
    public async Task Un_compte_sans_palier_prend_le_commun()
    {
        await _service.MergeInstancesAsync([Instance(0), Instance(999)], CancellationToken.None);
        await _service.SetQualityAsync(StreamQuality.Maximum, CancellationToken.None);

        var qualities = await _service.GetInstanceQualitiesAsync(CancellationToken.None);

        Assert.Equal(2, qualities.Count);
        Assert.All(qualities.Values, q => Assert.Equal(QualityProfile.For(StreamQuality.Maximum), q));
    }

    [Fact]
    public async Task Le_palier_d_un_compte_l_emporte_et_se_relit()
    {
        await _service.MergeInstancesAsync([Instance(0), Instance(999)], CancellationToken.None);
        await _service.SetQualityAsync(StreamQuality.Maximum, CancellationToken.None);

        var mule = Instance(999).Key;

        await _service.SetInstanceQualityAsync(mule, StreamQuality.Low, CancellationToken.None);
        _service.Invalidate();

        var qualities = await _service.GetInstanceQualitiesAsync(CancellationToken.None);

        Assert.Equal(QualityProfile.For(StreamQuality.Low), qualities[mule]);
        Assert.Equal(QualityProfile.For(StreamQuality.Maximum), qualities[Instance(0).Key]);
    }

    [Fact]
    public async Task Rendre_un_compte_au_commun_efface_son_palier()
    {
        await _service.MergeInstancesAsync([Instance(999)], CancellationToken.None);

        var mule = Instance(999).Key;

        await _service.SetInstanceQualityAsync(mule, StreamQuality.Low, CancellationToken.None);
        await _service.SetInstanceQualityAsync(mule, null, CancellationToken.None);

        var settings = await _service.GetAsync(CancellationToken.None);

        Assert.Null(Assert.Single(settings.Instances).Quality);
    }

    [Fact]
    public async Task Le_palier_d_un_compte_survit_a_un_rebalayage()
    {
        // Rediscovery only copies the device name, the profile name and the
        // component: everything else belongs to the user and must survive a
        // rescan without a scratch.
        await _service.MergeInstancesAsync([Instance(999)], CancellationToken.None);

        var mule = Instance(999).Key;

        await _service.SetInstanceQualityAsync(mule, StreamQuality.Low, CancellationToken.None);

        await _service.MergeInstancesAsync([Instance(999)], CancellationToken.None);

        var settings = await _service.GetAsync(CancellationToken.None);

        Assert.Equal(StreamQuality.Low, Assert.Single(settings.Instances).Quality);
    }

    [Fact]
    public async Task La_distance_d_un_compte_l_emporte_et_se_relit()
    {
        await _service.MergeInstancesAsync([Instance(0), Instance(999)], CancellationToken.None);
        await _service.SetZoomAsync(GameZoom.Close, CancellationToken.None);

        var mule = Instance(999).Key;

        await _service.SetInstanceZoomAsync(mule, GameZoom.Widest, CancellationToken.None);
        _service.Invalidate();

        var zooms = await _service.GetInstanceZoomsAsync(CancellationToken.None);

        Assert.Equal(GameZoom.Widest, zooms[mule]);
        Assert.Equal(GameZoom.Close, zooms[Instance(0).Key]);
    }

    [Fact]
    public async Task Rendre_un_compte_au_commun_efface_sa_distance()
    {
        await _service.MergeInstancesAsync([Instance(999)], CancellationToken.None);

        var mule = Instance(999).Key;

        await _service.SetInstanceZoomAsync(mule, GameZoom.Widest, CancellationToken.None);
        await _service.SetInstanceZoomAsync(mule, null, CancellationToken.None);

        var settings = await _service.GetAsync(CancellationToken.None);

        Assert.Null(Assert.Single(settings.Instances).GameZoom);
    }

    [Fact]
    public async Task La_distance_d_un_compte_survit_a_un_rebalayage()
    {
        // Same requirement as for the tier: rediscovery only copies what the
        // phone reports, and what the user chose must survive it without a
        // scratch.
        await _service.MergeInstancesAsync([Instance(999)], CancellationToken.None);

        var mule = Instance(999).Key;

        await _service.SetInstanceZoomAsync(mule, GameZoom.Widest, CancellationToken.None);

        await _service.MergeInstancesAsync([Instance(999)], CancellationToken.None);

        var settings = await _service.GetAsync(CancellationToken.None);

        Assert.Equal(GameZoom.Widest, Assert.Single(settings.Instances).GameZoom);
    }

    [Fact]
    public async Task Seuls_les_comptes_coches_prennent_le_format_du_telephone()
    {
        // The screen's ratio by default, as before 0.8.10: a player lost his
        // full screen when the game took his phone's. The phone's ratio is a
        // choice per account, for devices drawn wrong at the screen's, like
        // a Galaxy Tab S10 Ultra on a 21:9 screen.
        await _service.MergeInstancesAsync([Instance(0), Instance(999)], CancellationToken.None);

        var tablet = Instance(999).Key;

        await _service.SetInstancePhoneFormatAsync(tablet, true, CancellationToken.None);

        Assert.Equal([tablet], await _service.GetAccountsWithPhoneFormatAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Le_format_du_telephone_se_decoche_et_se_relit_sur_le_compte()
    {
        await _service.MergeInstancesAsync([Instance(0)], CancellationToken.None);
        var key = Instance(0).Key;

        await _service.SetInstancePhoneFormatAsync(key, true, CancellationToken.None);
        Assert.True(Assert.Single(await _service.MergeInstancesAsync([Instance(0)], CancellationToken.None)).PhoneFormat);

        await _service.SetInstancePhoneFormatAsync(key, false, CancellationToken.None);
        Assert.Empty(await _service.GetAccountsWithPhoneFormatAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Un_compte_peut_ne_plus_etre_prevenu_d_une_image_reduite()
    {
        // A player who keeps Game Booster's performance mode on purpose.
        await _service.MergeInstancesAsync([Instance(0)], CancellationToken.None);
        var key = Instance(0).Key;

        await _service.SetInstanceQuietReducedRenderAsync(key, true, CancellationToken.None);
        Assert.True(Assert.Single(await _service.MergeInstancesAsync([Instance(0)], CancellationToken.None)).QuietReducedRender);

        await _service.SetInstanceQuietReducedRenderAsync(key, false, CancellationToken.None);
        Assert.False(Assert.Single(await _service.MergeInstancesAsync([Instance(0)], CancellationToken.None)).QuietReducedRender);
    }

    [Fact]
    public async Task Seuls_les_comptes_qui_ont_choisi_leur_distance_en_ont_une_propre()
    {
        // The launcher let the custom density give way to an account's own
        // distance, and asked the effective map whether the account had
        // one: every account is in it, so the density was never applied.
        // Measured on 11/10/2026, 128 ppp chosen, 160 sent to scrcpy.
        await _service.MergeInstancesAsync([Instance(0), Instance(999)], CancellationToken.None);
        await _service.SetZoomAsync(GameZoom.Close, CancellationToken.None);

        var mule = Instance(999).Key;

        await _service.SetInstanceZoomAsync(mule, GameZoom.Widest, CancellationToken.None);

        var own = await _service.GetAccountsWithOwnZoomAsync(CancellationToken.None);

        Assert.Equal([mule], own);
    }

    [Fact]
    public async Task Un_compte_sans_distance_propre_suit_le_commun()
    {
        await _service.MergeInstancesAsync([Instance(0)], CancellationToken.None);
        await _service.SetZoomAsync(GameZoom.Wide, CancellationToken.None);

        var zooms = await _service.GetInstanceZoomsAsync(CancellationToken.None);

        Assert.Equal(GameZoom.Wide, zooms[Instance(0).Key]);
    }

    [Fact]
    public async Task Poser_deux_fois_le_meme_palier_n_ecrit_pas_le_fichier()
    {
        await _service.MergeInstancesAsync([Instance(999)], CancellationToken.None);

        var mule = Instance(999).Key;

        await _service.SetInstanceQualityAsync(mule, StreamQuality.Low, CancellationToken.None);

        var avant = File.GetLastWriteTimeUtc(_store.FilePath);

        await Task.Delay(20, CancellationToken.None);
        await _service.SetInstanceQualityAsync(mule, StreamQuality.Low, CancellationToken.None);

        Assert.Equal(avant, File.GetLastWriteTimeUtc(_store.FilePath));
    }

    [Fact]
    public async Task Un_palier_pose_sur_un_compte_inconnu_ne_fait_rien()
    {
        await _service.MergeInstancesAsync([Instance(999)], CancellationToken.None);

        await _service.SetInstanceQualityAsync(
            "personne|1|rien", StreamQuality.Low, CancellationToken.None);

        var settings = await _service.GetAsync(CancellationToken.None);

        Assert.Null(Assert.Single(settings.Instances).Quality);
    }

    [Fact]
    public async Task Les_valeurs_par_defaut_correspondent_a_ce_qui_est_annonce()
    {
        var settings = await _service.GetAsync(CancellationToken.None);

        Assert.Empty(settings.Instances);
        Assert.Equal(WindowAnchor.MiddleLeft, settings.GameAnchor);
        Assert.Equal([40, 60, 80, 100], settings.SizePercentages);
        Assert.Equal(1, settings.SizeIndex);
        Assert.Equal(StreamQuality.Medium, settings.Quality);
        Assert.False(settings.AudioEnabled);
        Assert.False(settings.SharpImage);
        Assert.True(settings.ClipboardSyncEnabled);
        Assert.Equal("com.ankama.dofustouch", settings.PackageName);
    }

    [Fact]
    public async Task L_image_plus_nette_est_retenue()
    {
        await _service.SetSharpImageAsync(true, CancellationToken.None);

        Assert.True((await _service.GetAsync(CancellationToken.None)).SharpImage);
    }

    [Fact]
    public async Task L_image_HD_et_ses_appareils_filtres_sont_gardes()
    {
        await _service.SetIosHdPictureAsync(true, ["USB\\VID_05AC&PID_12A8"], CancellationToken.None);
        _service.Invalidate();
        var on = await _service.GetAsync(CancellationToken.None);
        Assert.True(on.IosHdPicture);
        Assert.Equal(["USB\\VID_05AC&PID_12A8"], on.IosHdFilteredDevices);

        await _service.SetIosHdPictureAsync(false, [], CancellationToken.None);
        _service.Invalidate();
        var off = await _service.GetAsync(CancellationToken.None);
        Assert.False(off.IosHdPicture);
        Assert.Empty(off.IosHdFilteredDevices);
    }

    [Fact]
    public async Task Un_fichier_sans_image_HD_la_laisse_eteinte()
    {
        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(_store.FilePath, """{ "schemaVersion": 2 }""", CancellationToken.None);

        _service.Invalidate();
        var settings = await _service.GetAsync(CancellationToken.None);

        Assert.False(settings.IosHdPicture);
        Assert.Empty(settings.IosHdFilteredDevices);
    }

    [Fact]
    public async Task L_ecran_virtuel_par_defaut_est_en_paysage()
    {
        // The game displays in landscape: a portrait screen would shrink it to
        // a band in the middle of the window.
        var settings = await _service.GetAsync(CancellationToken.None);

        Assert.True(settings.VirtualDisplayWidth > settings.VirtualDisplayHeight);
        Assert.Equal(1920, settings.VirtualDisplayWidth);
        Assert.Equal(1080, settings.VirtualDisplayHeight);
    }

    [Fact]
    public async Task Un_fichier_d_une_version_anterieure_bascule_en_paysage()
    {
        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(
            _store.FilePath,
            """{ "schemaVersion": 2, "virtualDisplayWidth": 1080, "virtualDisplayHeight": 1920, "virtualDisplayDpi": 320 }""",
            CancellationToken.None);

        _service.Invalidate();
        var settings = await _service.GetAsync(CancellationToken.None);

        Assert.Equal(1920, settings.VirtualDisplayWidth);
        Assert.Equal(1080, settings.VirtualDisplayHeight);
        Assert.Equal(AppSettingsDocument.CurrentSchemaVersion, settings.SchemaVersion);
    }

    [Fact]
    public async Task Une_definition_choisie_par_l_utilisateur_n_est_pas_ecrasee()
    {
        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(
            _store.FilePath,
            """{ "schemaVersion": 2, "virtualDisplayWidth": 1440, "virtualDisplayHeight": 2560, "virtualDisplayDpi": 400 }""",
            CancellationToken.None);

        _service.Invalidate();
        var settings = await _service.GetAsync(CancellationToken.None);

        Assert.Equal(1440, settings.VirtualDisplayWidth);
        Assert.Equal(2560, settings.VirtualDisplayHeight);
    }

    [Fact]
    public async Task Une_modification_est_ecrite_immediatement()
    {
        await _service.UpdateAsync(s => s.SizeIndex = 3, CancellationToken.None);
        _service.Invalidate();

        Assert.Equal(3, (await _service.GetAsync(CancellationToken.None)).SizeIndex);
    }

    [Fact]
    public async Task Chaque_ecriture_est_signalee()
    {
        var notifications = 0;
        _service.Changed += (_, _) => notifications++;

        await _service.UpdateAsync(s => s.PackageName = "com.exemple", CancellationToken.None);
        await _service.UpdateAsync(s => s.AudioEnabled = true, CancellationToken.None);

        Assert.Equal(2, notifications);
    }

    [Fact]
    public async Task Les_instances_decouvertes_sont_memorisees_decochees()
    {
        var merged = await _service.MergeInstancesAsync(
            [Instance(0), Instance(999)], CancellationToken.None);

        Assert.Equal(2, merged.Count);
        Assert.All(merged, i => Assert.False(i.IsEnabled));
        Assert.All(merged, i => Assert.True(i.IsDeviceConnected));
    }

    [Fact]
    public async Task Une_instance_cochee_le_reste_apres_redecouverte()
    {
        await _service.MergeInstancesAsync([Instance(0), Instance(999)], CancellationToken.None);

        var key = Instance(999).Key;
        await _service.SetInstanceEnabledAsync(key, true, CancellationToken.None);

        var merged = await _service.MergeInstancesAsync([Instance(0), Instance(999)], CancellationToken.None);

        Assert.True(merged.Single(i => i.Key == key).IsEnabled);
    }

    [Fact]
    public async Task Le_nom_choisi_survit_a_une_redecouverte()
    {
        await _service.MergeInstancesAsync([Instance(999)], CancellationToken.None);

        var key = Instance(999).Key;
        await _service.RenameInstanceAsync(key, "Enutrof", CancellationToken.None);

        var merged = await _service.MergeInstancesAsync([Instance(999)], CancellationToken.None);

        Assert.Equal("Enutrof", merged.Single().CustomName);
        Assert.Equal("Enutrof", merged.Single().DisplayName);
    }

    [Fact]
    public async Task Un_nom_vide_retablit_le_nom_du_profil_android()
    {
        await _service.MergeInstancesAsync([Instance(999)], CancellationToken.None);

        var key = Instance(999).Key;
        await _service.RenameInstanceAsync(key, "Enutrof", CancellationToken.None);
        await _service.RenameInstanceAsync(key, "   ", CancellationToken.None);

        var merged = await _service.MergeInstancesAsync([Instance(999)], CancellationToken.None);

        Assert.Null(merged.Single().CustomName);
        Assert.Equal("XSpace", merged.Single().DisplayName);
    }

    [Fact]
    public async Task Une_instance_dont_le_telephone_est_absent_reste_listee_hors_ligne()
    {
        await _service.MergeInstancesAsync([Instance(0), Instance(999)], CancellationToken.None);

        // On the next scan, the phone is no longer there.
        var merged = await _service.MergeInstancesAsync([], CancellationToken.None);

        Assert.Equal(2, merged.Count);
        Assert.All(merged, i => Assert.False(i.IsDeviceConnected));
    }

    [Fact]
    public async Task L_ordre_de_decouverte_est_conserve()
    {
        await _service.MergeInstancesAsync([Instance(0), Instance(999)], CancellationToken.None);
        var merged = await _service.MergeInstancesAsync([Instance(999), Instance(0)], CancellationToken.None);

        Assert.Equal([0, 999], merged.Select(i => i.UserId));
    }

    [Fact]
    public async Task Oublier_un_telephone_retire_toutes_ses_instances()
    {
        await _service.MergeInstancesAsync(
            [Instance(0), Instance(999), Instance(0, "AUTRE")], CancellationToken.None);

        await _service.ForgetDeviceAsync("MATERIEL123", CancellationToken.None);

        var merged = await _service.MergeInstancesAsync([], CancellationToken.None);

        Assert.Equal("AUTRE", Assert.Single(merged).DeviceId);
    }

    [Fact]
    public async Task Les_reglages_de_mirroring_derivent_des_preferences()
    {
        await _service.UpdateAsync(s =>
        {
            s.AudioEnabled = true;
            s.ClipboardSyncEnabled = false;
        }, cancellationToken: CancellationToken.None);

        var options = await _service.GetScrcpyOptionsAsync(CancellationToken.None);

        Assert.True(options.AudioEnabled);
        Assert.False(options.ClipboardSyncEnabled);
    }

    [Fact]
    public async Task Le_clavier_passe_par_l_api_android_par_defaut()
    {
        // The simulated physical mode reads keys according to the layout set
        // in Android: forcing it would make an AZERTY keyboard type as QWERTY,
        // for someone who does not even have the flaw it is meant to fix.
        var options = await _service.GetScrcpyOptionsAsync(CancellationToken.None);

        Assert.Equal(ScrcpyKeyboardMode.Sdk, options.KeyboardMode);
    }

    [Fact]
    public async Task Le_clavier_physique_simule_se_demande_et_arrive_jusqu_a_scrcpy()
    {
        // The mode had existed in the code all along, and nothing could reach
        // it. This is the fix for the keyboard that types nothing.
        await _service.SetSimulatedPhysicalKeyboardAsync(true, CancellationToken.None);

        var options = await _service.GetScrcpyOptionsAsync(CancellationToken.None);

        Assert.Equal(ScrcpyKeyboardMode.Uhid, options.KeyboardMode);

        var arguments = ScrcpyCommandBuilder.BuildMirrorArguments("SERIE", "titre", options);

        Assert.Contains("--keyboard=uhid", arguments, StringComparer.Ordinal);
    }

    [Fact]
    public async Task L_ecran_eteint_se_demande_et_arrive_jusqu_aux_sessions()
    {
        var before = await _service.GetScrcpyOptionsAsync(CancellationToken.None);

        Assert.False(before.TurnScreenOff);

        await _service.SetTurnScreenOffAsync(true, CancellationToken.None);

        var options = await _service.GetScrcpyOptionsAsync(CancellationToken.None);

        Assert.True(options.TurnScreenOff);
    }

    [Fact]
    public async Task Les_images_par_seconde_et_le_debit_viennent_de_la_qualite()
    {
        // Two sources for the same setting would eventually have diverged:
        // quality is the only one.
        await _service.SetQualityAsync(StreamQuality.Maximum, CancellationToken.None);

        var options = await _service.GetScrcpyOptionsAsync(CancellationToken.None);

        // Sixty frames: more is offered by the custom tier only, see
        // QualityProfile.For.
        Assert.Equal(60, options.MaxFps);

        // Bitrate follows the resolution: 0.11 bit per pixel per frame at
        // 1920x1080 and 60 frames per second.
        Assert.Equal(13686, options.VideoBitrateKbps);
    }

    [Fact]
    public async Task Le_palier_personnalise_laisse_passer_cent_vingt_images()
    {
        // One account on a 13T Pro renders about a hundred frames on the
        // virtual display (D194): nothing between the stored setting and
        // --max-fps may bring it back to sixty.
        await _service.SetCustomQualityAsync(new CustomQuality { MaxFps = 120 }, CancellationToken.None);
        await _service.SetQualityAsync(StreamQuality.Custom, CancellationToken.None);

        var options = await _service.GetScrcpyOptionsAsync(CancellationToken.None);

        Assert.Equal(120, options.MaxFps);

        // 0.09 bit per pixel per frame at 1920x1080 and 120 frames, under
        // the 25 Mb/s ceiling.
        Assert.Equal(22395, options.VideoBitrateKbps);
    }

    [Fact]
    public async Task Sans_raccourci_enregistre_les_valeurs_par_defaut_sont_rendues()
    {
        var hotkeys = await _service.GetHotkeysAsync(CancellationToken.None);

        Assert.Equal("Ctrl + P", hotkeys.For(HotkeyAction.ToggleConfigurator)!.DisplayText);
    }

    [Fact]
    public async Task Les_raccourcis_modifies_sont_relus_a_l_identique()
    {
        var modified = HotkeySet.Default.With(HotkeyAction.Rearrange, VirtualKeys.F9, HotkeyModifiers.Control);

        await _service.SaveHotkeysAsync(modified, CancellationToken.None);
        _service.Invalidate();

        var reloaded = await _service.GetHotkeysAsync(CancellationToken.None);

        Assert.Equal("Ctrl + F9", reloaded.For(HotkeyAction.Rearrange)!.DisplayText);
        Assert.Equal("Ctrl + Tab", reloaded.For(HotkeyAction.NextInstance)!.DisplayText);
    }

    [Fact]
    public async Task Des_reglages_illisibles_au_demarrage_sont_relus_des_qu_ils_le_redeviennent()
    {
        // Held at startup, the file gave the defaults, which must not replace
        // it; but the service kept them for the whole session, and every
        // change after that was dropped without a word.
        await _service.UpdateAsync(s => s.Language = "es", CancellationToken.None);

        var path = Path.Combine(_directory, "settings.json");
        var service = new SettingsService(new JsonDocumentStore<AppSettingsDocument>(path, NullLogger.Instance))
        {
            UnreadRetryDelay = TimeSpan.Zero,
        };

        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.NotEqual("es", (await service.GetAsync(CancellationToken.None)).Language);
        }

        Assert.Equal("es", (await service.GetAsync(CancellationToken.None)).Language);

        await service.UpdateAsync(s => s.StopAppOnClose = true, CancellationToken.None);

        var written = await File.ReadAllTextAsync(path);
        Assert.Contains("\"es\"", written, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Les_nouveautes_au_demarrage_restent_affichees_sauf_si_on_les_masque()
    {
        // A settings file from before the option has no such key: its player
        // keeps seeing what an update brings.
        var path = Path.Combine(_directory, "settings.json");
        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(path, "{}");
        var service = new SettingsService(new JsonDocumentStore<AppSettingsDocument>(path, NullLogger.Instance));

        Assert.True((await service.GetAsync(CancellationToken.None)).ShowNotesAtStartup);

        await service.UpdateAsync(s => s.ShowNotesAtStartup = false, CancellationToken.None);
        service.Invalidate();

        Assert.False((await service.GetAsync(CancellationToken.None)).ShowNotesAtStartup);
    }

    [Fact]
    public async Task Un_raccourci_a_deux_modificateurs_les_garde_tous_les_deux()
    {
        // Control | Shift has no member of its own: read back as nothing,
        // Ctrl+Shift+Tab became a bare Tab grabbed from every window.
        var modified = HotkeySet.Default.With(
            HotkeyAction.Rearrange, VirtualKeys.F9, HotkeyModifiers.Control | HotkeyModifiers.Alt);

        await _service.SaveHotkeysAsync(modified, CancellationToken.None);
        _service.Invalidate();

        var reloaded = await _service.GetHotkeysAsync(CancellationToken.None);

        Assert.Equal(
            HotkeyModifiers.Control | HotkeyModifiers.Alt,
            reloaded.For(HotkeyAction.Rearrange)!.Modifiers);
        Assert.Equal(
            HotkeyModifiers.Control | HotkeyModifiers.Shift,
            reloaded.For(HotkeyAction.PreviousInstance)!.Modifiers);
    }

    [Fact]
    public async Task Une_action_inconnue_dans_le_fichier_est_ignoree_sans_tout_perdre()
    {
        await _service.UpdateAsync(s => s.Hotkeys =
        [
            new StoredHotkey { Action = "ActionDUneAutreVersion", VirtualKey = 0x41, Modifiers = HotkeyModifiers.Control },
            new StoredHotkey { Action = "Rearrange", VirtualKey = VirtualKeys.F9, Modifiers = HotkeyModifiers.Control },
        ], CancellationToken.None);

        var hotkeys = await _service.GetHotkeysAsync(CancellationToken.None);

        Assert.Equal("Ctrl + F9", hotkeys.For(HotkeyAction.Rearrange)!.DisplayText);
        Assert.Equal("Ctrl + Tab", hotkeys.For(HotkeyAction.NextInstance)!.DisplayText);
    }

    [Fact]
    public async Task Un_fichier_de_reglages_corrompu_donne_une_configuration_valide()
    {
        await _service.UpdateAsync(s => s.PackageName = "com.exemple", CancellationToken.None);
        await File.WriteAllTextAsync(_store.FilePath, "{ pas du json", CancellationToken.None);

        _service.Invalidate();

        Assert.Equal("com.ankama.dofustouch", (await _service.GetAsync(CancellationToken.None)).PackageName);
    }

    [Fact]
    public async Task Un_fichier_partiel_complete_les_valeurs_manquantes()
    {
        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(
            _store.FilePath, """{ "virtualDisplayDpi": 320 }""", CancellationToken.None);

        _service.Invalidate();
        var settings = await _service.GetAsync(CancellationToken.None);

        Assert.Equal(320, settings.VirtualDisplayDpi);
        Assert.Equal(StreamQuality.Medium, settings.Quality);
        Assert.Equal([40, 60, 80, 100], settings.SizePercentages);
    }

    [Fact]
    public async Task Les_tailles_sont_proportionnelles_a_l_ecran_et_assainies()
    {
        await _service.UpdateAsync(s => s.SizePercentages = [95, 50, 50, 500], CancellationToken.None);

        var presets = await _service.GetSizePresetsAsync(CancellationToken.None);

        Assert.Equal([50, 95, 100], presets.Percentages);
        Assert.True(presets.IsFullscreen(presets.FullscreenIndex));
    }

    [Fact]
    public async Task Les_enumerations_sont_ecrites_en_clair_dans_le_fichier()
    {
        await _service.UpdateAsync(s => s.GameAnchor = WindowAnchor.BottomRight, CancellationToken.None);

        var json = await File.ReadAllTextAsync(_store.FilePath, CancellationToken.None);

        Assert.Contains("\"gameAnchor\": \"BottomRight\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public async Task L_ordre_choisi_survit_a_une_redecouverte()
    {
        await _service.MergeInstancesAsync([Instance(0), Instance(999)], CancellationToken.None);

        Assert.True(await _service.MoveInstanceAsync(
            "MATERIEL123|0|" + DofusPackages.DofusTouch,
            "MATERIEL123|999|" + DofusPackages.DofusTouch,
            above: false,
            CancellationToken.None));

        var merged = await _service.MergeInstancesAsync([Instance(0), Instance(999)], CancellationToken.None);

        Assert.Equal([999, 0], [.. merged.Select(i => i.UserId)]);
    }

    [Fact]
    public async Task Une_instance_nouvellement_decouverte_se_place_en_fin_de_son_appareil()
    {
        await _service.MergeInstancesAsync(
            [Instance(0, "PHONE-A"), Instance(0, "PHONE-B")], CancellationToken.None);

        var merged = await _service.MergeInstancesAsync(
            [Instance(0, "PHONE-A"), Instance(999, "PHONE-A"), Instance(0, "PHONE-B")],
            CancellationToken.None);

        Assert.Equal(
            ["PHONE-A/0", "PHONE-A/999", "PHONE-B/0"],
            [.. merged.Select(i => $"{i.DeviceId}/{i.UserId}")]);
    }

    [Fact]
    public async Task Oublier_un_appareil_resserre_les_rangs_restants()
    {
        await _service.MergeInstancesAsync(
            [Instance(0, "PHONE-A"), Instance(0, "PHONE-B")], CancellationToken.None);

        await _service.ForgetDeviceAsync("PHONE-A", CancellationToken.None);

        var settings = await _service.GetAsync(CancellationToken.None);

        Assert.Equal(["PHONE-B"], [.. settings.Instances.Select(i => i.DeviceId)]);
        Assert.Equal([0], [.. settings.Instances.Select(i => i.Order)]);
    }

    [Fact]
    public async Task Une_instance_deplacee_entre_deux_appareils_garde_sa_place()
    {
        // Order is global: it must survive a rediscovery, which re-merges
        // every instance.
        await _service.MergeInstancesAsync(
            [Instance(0, "PHONE-A"), Instance(999, "PHONE-A"), Instance(0, "PHONE-B")],
            CancellationToken.None);

        await _service.MoveInstanceAsync(
            "PHONE-B|0|" + DofusPackages.DofusTouch,
            "PHONE-A|999|" + DofusPackages.DofusTouch,
            above: true,
            CancellationToken.None);

        var merged = await _service.MergeInstancesAsync(
            [Instance(0, "PHONE-A"), Instance(999, "PHONE-A"), Instance(0, "PHONE-B")],
            CancellationToken.None);

        Assert.Equal(
            ["PHONE-A/0", "PHONE-B/0", "PHONE-A/999"],
            [.. merged.Select(i => $"{i.DeviceId}/{i.UserId}")]);
    }

    [Fact]
    public async Task La_qualite_basse_allege_l_image()
    {
        await _service.SetQualityAsync(StreamQuality.Low, CancellationToken.None);

        var options = await _service.GetScrcpyOptionsAsync(CancellationToken.None);

        Assert.Equal(30, options.MaxFps);

        // Height is capped at 720 by the tier, and bitrate follows.
        Assert.Equal(3318, options.VideoBitrateKbps);
    }

    [Fact]
    public async Task Une_fenetre_mise_de_cote_sort_des_placements_automatiques()
    {
        await _service.MergeInstancesAsync([Instance(0), Instance(999)], CancellationToken.None);

        var principal = "MATERIEL123|0|" + DofusPackages.DofusTouch;

        await _service.SetInstanceManagedAsync(principal, managed: false, CancellationToken.None);

        var unmanaged = await _service.GetUnmanagedKeysAsync(CancellationToken.None);

        Assert.Equal([principal], unmanaged);
    }

    [Fact]
    public async Task Une_fenetre_suit_les_placements_par_defaut()
    {
        await _service.MergeInstancesAsync([Instance(0)], CancellationToken.None);

        Assert.Empty(await _service.GetUnmanagedKeysAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Une_geometrie_enregistree_est_relue_a_l_identique()
    {
        await _service.MergeInstancesAsync([Instance(0)], CancellationToken.None);

        var key = "MATERIEL123|0|" + DofusPackages.DofusTouch;
        var monitor = new MonitorInfo
        {
            DeviceName = @"\\.\DISPLAY1",
            Bounds = new ScreenRect(0, 0, 3840, 2160),
            WorkArea = new ScreenRect(0, 0, 3840, 2088),
            IsPrimary = true,
        };

        await _service.SaveWindowRectsAsync(
            new Dictionary<string, StoredWindowRect>
            {
                [key] = StoredWindowRect.From(new ScreenRect(300, 200, 900, 900), monitor),
            },
            CancellationToken.None);

        var rects = await _service.GetWindowRectsAsync(CancellationToken.None);

        Assert.Equal(new ScreenRect(300, 200, 900, 900), rects[key].Bounds);
        Assert.Equal(new ScreenRect(0, 0, 3840, 2160), rects[key].Monitor);
    }

    [Fact]
    public async Task Enregistrer_une_geometrie_n_efface_pas_celle_des_autres_instances()
    {
        await _service.MergeInstancesAsync([Instance(0), Instance(999)], CancellationToken.None);

        var monitor = new MonitorInfo
        {
            DeviceName = @"\\.\DISPLAY1",
            Bounds = new ScreenRect(0, 0, 1920, 1080),
            WorkArea = new ScreenRect(0, 0, 1920, 1040),
            IsPrimary = true,
        };

        var principal = "MATERIEL123|0|" + DofusPackages.DofusTouch;
        var clone = "MATERIEL123|999|" + DofusPackages.DofusTouch;

        await _service.SaveWindowRectsAsync(
            new Dictionary<string, StoredWindowRect>
            {
                [principal] = StoredWindowRect.From(new ScreenRect(0, 0, 800, 600), monitor),
            },
            CancellationToken.None);

        await _service.SaveWindowRectsAsync(
            new Dictionary<string, StoredWindowRect>
            {
                [clone] = StoredWindowRect.From(new ScreenRect(10, 10, 400, 300), monitor),
            },
            CancellationToken.None);

        var rects = await _service.GetWindowRectsAsync(CancellationToken.None);

        Assert.Equal(2, rects.Count);
        Assert.Equal(new ScreenRect(0, 0, 800, 600), rects[principal].Bounds);
    }

    [Fact]
    public async Task Une_instance_lancee_est_cochee_pour_le_lancement_suivant()
    {
        await _service.MergeInstancesAsync([Instance(0), Instance(999)], CancellationToken.None);

        var principal = "MATERIEL123|0|" + DofusPackages.DofusTouch;

        await _service.SetInstancesEnabledAsync([principal], enabled: true, CancellationToken.None);

        var settings = await _service.GetAsync(CancellationToken.None);

        Assert.True(settings.Instances.Find(i => i.Key == principal)!.IsEnabled);
        Assert.False(settings.Instances.Find(i => i.Key != principal)!.IsEnabled);
    }

    [Fact]
    public async Task Fermer_une_instance_la_retire_du_lancement_suivant()
    {
        // This is the only action that removes it: closing the game window by
        // hand leaves it in the set, and it will reopen.
        await _service.MergeInstancesAsync([Instance(0)], CancellationToken.None);

        var key = "MATERIEL123|0|" + DofusPackages.DofusTouch;

        await _service.SetInstancesEnabledAsync([key], enabled: true, CancellationToken.None);
        await _service.SetInstancesEnabledAsync([key], enabled: false, CancellationToken.None);

        var settings = await _service.GetAsync(CancellationToken.None);

        Assert.False(settings.Instances.Find(i => i.Key == key)!.IsEnabled);
    }

    [Fact]
    public async Task Cocher_une_instance_deja_cochee_n_ecrit_pas_le_fichier()
    {
        // Every launch reaffirms the state: without this safeguard, the file
        // would be rewritten and everyone notified for nothing.
        await _service.MergeInstancesAsync([Instance(0)], CancellationToken.None);

        var key = "MATERIEL123|0|" + DofusPackages.DofusTouch;

        await _service.SetInstancesEnabledAsync([key], enabled: true, CancellationToken.None);

        var writes = 0;
        _service.Changed += (_, _) => writes++;

        await _service.SetInstancesEnabledAsync([key], enabled: true, CancellationToken.None);

        Assert.Equal(0, writes);
    }

    [Fact]
    public async Task La_visibilite_du_configurateur_est_relue_a_l_identique()
    {
        await _service.SetConfiguratorVisibleAsync(visible: false, CancellationToken.None);

        _service.Invalidate();

        Assert.False((await _service.GetAsync(CancellationToken.None)).ConfiguratorVisible);
    }

    [Fact]
    public async Task Un_ancien_nom_d_action_garde_sa_combinaison()
    {
        // "Tout fermer" ("Close All") became "Quitter" ("Quit"). A file
        // written before the rename must not lose the chosen shortcut.
        Directory.CreateDirectory(_directory);

        await File.WriteAllTextAsync(
            _store.FilePath,
            """
            { "schemaVersion": 4,
              "hotkeys": [ { "action": "CloseAll", "virtualKey": 75, "modifiers": "Control" } ] }
            """,
            CancellationToken.None);

        _service.Invalidate();

        var hotkeys = await _service.GetHotkeysAsync(CancellationToken.None);

        Assert.Equal("Ctrl + K", hotkeys.For(HotkeyAction.Quit)!.DisplayText);
    }

    /// <summary>
    /// A profile deleted on the phone left its row in the list forever: the
    /// stored entry outlived the profile, and no button could remove it.
    /// </summary>
    [Fact]
    public async Task Un_profil_disparu_du_telephone_est_oublie()
    {
        await _service.MergeInstancesAsync([Instance(0), Instance(999)], CancellationToken.None);

        var oubliees = await _service.ForgetMissingProfilesAsync(
            new Dictionary<string, IReadOnlyList<int>>(StringComparer.Ordinal)
            {
                ["MATERIEL123"] = [0],
            }, cancellationToken: CancellationToken.None);

        Assert.Equal(1, oubliees);

        var merged = await _service.MergeInstancesAsync([Instance(0)], CancellationToken.None);

        Assert.Equal([0], merged.Select(i => i.UserId));
    }

    /// <summary>
    /// Nothing is concluded about a phone that could not be read: its
    /// instances remain, like those of an unplugged device.
    /// </summary>
    [Fact]
    public async Task Un_telephone_absent_du_releve_garde_ses_instances()
    {
        await _service.MergeInstancesAsync([Instance(0), Instance(999)], CancellationToken.None);

        var oubliees = await _service.ForgetMissingProfilesAsync(
            new Dictionary<string, IReadOnlyList<int>>(StringComparer.Ordinal)
            {
                ["UN-AUTRE-TELEPHONE"] = [0],
            }, cancellationToken: CancellationToken.None);

        Assert.Equal(0, oubliees);

        var merged = await _service.MergeInstancesAsync([], CancellationToken.None);

        Assert.Equal(2, merged.Count);
    }

    [Fact]
    public async Task Un_releve_vide_n_oublie_rien()
    {
        await _service.MergeInstancesAsync([Instance(0), Instance(999)], CancellationToken.None);

        Assert.Equal(
            0,
            await _service.ForgetMissingProfilesAsync(
                new Dictionary<string, IReadOnlyList<int>>(StringComparer.Ordinal),
                cancellationToken: CancellationToken.None));
    }

    /// <summary>
    /// All the profiles are still there: nothing is forgotten.
    /// </summary>
    [Fact]
    public async Task Un_profil_toujours_la_n_est_pas_touche()
    {
        await _service.MergeInstancesAsync([Instance(0), Instance(999)], CancellationToken.None);

        var oubliees = await _service.ForgetMissingProfilesAsync(
            new Dictionary<string, IReadOnlyList<int>>(StringComparer.Ordinal)
            {
                ["MATERIEL123"] = [0, 999],
            }, cancellationToken: CancellationToken.None);

        Assert.Equal(0, oubliees);

        var merged = await _service.MergeInstancesAsync([], CancellationToken.None);

        Assert.Equal(2, merged.Count);
    }

    /// <summary>
    /// The game was uninstalled from a profile that remains: the account must
    /// be dropped too.
    ///
    /// This is the case reported from the field. The Android profile still
    /// exists, so forgetting by profile disappearance did not apply, and the
    /// stored entry kept being carried over indefinitely, even across
    /// restarts.
    /// </summary>
    [Fact]
    public async Task Un_profil_qui_a_perdu_le_jeu_est_oublie()
    {
        await _service.MergeInstancesAsync([Instance(0), Instance(999)], CancellationToken.None);

        var oubliees = await _service.ForgetMissingProfilesAsync(
            new Dictionary<string, IReadOnlyList<int>>(StringComparer.Ordinal)
            {
                ["MATERIEL123"] = [0, 999],
            },
            new Dictionary<string, IReadOnlyList<int>>(StringComparer.Ordinal)
            {
                ["MATERIEL123"] = [999],
            },
            cancellationToken: CancellationToken.None);

        Assert.Equal(1, oubliees);

        var merged = await _service.MergeInstancesAsync([Instance(0)], CancellationToken.None);

        Assert.Equal([0], merged.Select(i => i.UserId));
    }

    /// <summary>
    /// A copy of the game uninstalled from a profile that keeps another one
    /// stayed listed, and launching it opened a black window (Discord,
    /// 13/12/2026). The profile still had the game, so the rule above missed it.
    /// </summary>
    [Fact]
    public async Task Une_copie_desinstallee_d_un_profil_qui_garde_le_jeu_est_oubliee()
    {
        var clone = Instance(999) with { PackageName = "com.ankama.dofustouch.clone2" };
        await _service.SetShownAppsAsync("MATERIEL123", [Player], CancellationToken.None);
        await _service.MergeInstancesAsync([Instance(0), Instance(999), clone, PlayerInstance()], CancellationToken.None);

        var oubliees = await _service.ForgetMissingProfilesAsync(
            new Dictionary<string, IReadOnlyList<int>>(StringComparer.Ordinal)
            {
                ["MATERIEL123"] = [0, 999],
            },
            gamesByProfile: new Dictionary<string, IReadOnlyDictionary<int, IReadOnlyList<string>>>(StringComparer.Ordinal)
            {
                // Profile 0 did not answer: its account stays.
                ["MATERIEL123"] = new Dictionary<int, IReadOnlyList<string>> { [999] = [DofusPackages.DofusTouch] },
            },
            cancellationToken: CancellationToken.None);

        Assert.Equal(1, oubliees);

        var merged = await _service.MergeInstancesAsync([], CancellationToken.None);

        Assert.DoesNotContain(merged, i => i.PackageName == clone.PackageName);
        Assert.Equal(3, merged.Count);
    }

    private static readonly ShownApp Player = new("MATERIEL123", 999, "com.aimp.player", "AIMP");

    private static DofusInstance PlayerInstance() => Instance(999) with
    {
        PackageName = "com.aimp.player",
        LaunchComponent = "com.aimp.player/.MainActivity",
        AppLabel = "AIMP",
    };

    [Fact]
    public async Task Une_application_choisie_prend_son_nom_a_la_premiere_decouverte()
    {
        await _service.SetShownAppsAsync("MATERIEL123", [Player], CancellationToken.None);

        var merged = await _service.MergeInstancesAsync([Instance(0), PlayerInstance()], CancellationToken.None);

        Assert.Equal("AIMP", merged.Single(i => i.PackageName == "com.aimp.player").DisplayName);

        // The game keeps its profile's name.
        Assert.Equal("Alice Martin", merged.Single(i => i.UserId == 0).DisplayName);
    }

    [Fact]
    public async Task Seules_les_applications_choisies_portent_leur_libelle_meme_hors_ligne()
    {
        // What lets the list offer the bin on a row, and never on the game's.
        await _service.SetShownAppsAsync("MATERIEL123", [Player], CancellationToken.None);
        await _service.MergeInstancesAsync([Instance(0), PlayerInstance()], CancellationToken.None);

        var offline = await _service.MergeInstancesAsync([], CancellationToken.None);

        Assert.Equal("AIMP", offline.Single(i => i.PackageName == "com.aimp.player").AppLabel);
        Assert.Null(offline.Single(i => i.UserId == 0).AppLabel);
    }

    [Fact]
    public async Task Une_application_choisie_survit_a_un_profil_sans_le_jeu()
    {
        // The player lives on a profile the game was removed from: that
        // absence concerns the game's row, not the player's.
        await _service.SetShownAppsAsync("MATERIEL123", [Player], CancellationToken.None);
        await _service.MergeInstancesAsync([Instance(999), PlayerInstance()], CancellationToken.None);

        var oubliees = await _service.ForgetMissingProfilesAsync(
            new Dictionary<string, IReadOnlyList<int>>(StringComparer.Ordinal)
            {
                ["MATERIEL123"] = [0, 999],
            },
            new Dictionary<string, IReadOnlyList<int>>(StringComparer.Ordinal)
            {
                ["MATERIEL123"] = [999],
            },
            cancellationToken: CancellationToken.None);

        Assert.Equal(1, oubliees);

        var merged = await _service.MergeInstancesAsync([], CancellationToken.None);

        Assert.Equal("com.aimp.player", Assert.Single(merged).PackageName);
    }

    [Fact]
    public async Task Decocher_une_application_la_retire_de_la_liste_sans_toucher_au_jeu()
    {
        await _service.SetShownAppsAsync("MATERIEL123", [Player], CancellationToken.None);
        await _service.MergeInstancesAsync([Instance(0), PlayerInstance()], CancellationToken.None);

        Assert.True(await _service.SetShownAppsAsync("MATERIEL123", [], CancellationToken.None));

        var merged = await _service.MergeInstancesAsync([], CancellationToken.None);

        Assert.Equal(DofusPackages.DofusTouch, Assert.Single(merged).PackageName);
        Assert.Empty(await _service.GetShownAppsAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Le_choix_d_un_telephone_ne_touche_pas_celui_d_un_autre()
    {
        var other = new ShownApp("AUTRE", 0, "com.aimp.player", "AIMP");

        await _service.SetShownAppsAsync("AUTRE", [other], CancellationToken.None);
        await _service.SetShownAppsAsync("MATERIEL123", [Player], CancellationToken.None);
        await _service.SetShownAppsAsync("MATERIEL123", [], CancellationToken.None);

        Assert.Equal(other, Assert.Single(await _service.GetShownAppsAsync(CancellationToken.None)));
    }

    [Fact]
    public async Task Le_meme_choix_n_ecrit_rien()
    {
        await _service.SetShownAppsAsync("MATERIEL123", [Player], CancellationToken.None);

        Assert.False(await _service.SetShownAppsAsync("MATERIEL123", [Player], CancellationToken.None));
    }

    /// <summary>
    /// A profile whose query did not complete proves nothing.
    ///
    /// This is the whole caution behind this cleanup: querying a profile's
    /// packages can fail, and mistaking that failure for an empty answer would
    /// erase accounts at the first hiccup from ADB. A profile that did not
    /// answer is not declared empty, so it does not enter this list.
    /// </summary>
    [Fact]
    public async Task Un_profil_qui_n_a_pas_repondu_garde_son_compte()
    {
        await _service.MergeInstancesAsync([Instance(0), Instance(999)], CancellationToken.None);

        var oubliees = await _service.ForgetMissingProfilesAsync(
            new Dictionary<string, IReadOnlyList<int>>(StringComparer.Ordinal)
            {
                ["MATERIEL123"] = [0, 999],
            },
            new Dictionary<string, IReadOnlyList<int>>(StringComparer.Ordinal)
            {
                ["MATERIEL123"] = [],
            },
            cancellationToken: CancellationToken.None);

        Assert.Equal(0, oubliees);
    }

    /// <summary>
    /// Without a list of profiles missing the game, nothing changes: this is
    /// the previous behavior, and callers that do not supply it keep it.
    /// </summary>
    [Fact]
    public async Task Sans_releve_des_profils_vides_rien_n_est_oublie_de_plus()
    {
        await _service.MergeInstancesAsync([Instance(0), Instance(999)], CancellationToken.None);

        var oubliees = await _service.ForgetMissingProfilesAsync(
            new Dictionary<string, IReadOnlyList<int>>(StringComparer.Ordinal)
            {
                ["MATERIEL123"] = [0, 999],
            },
            cancellationToken: CancellationToken.None);

        Assert.Equal(0, oubliees);
    }

    [Fact]
    public async Task Masquer_une_alerte_batterie_ne_vaut_que_pour_cet_appareil_et_cette_app()
    {
        // A Galaxy Tab without the setting: its game alert goes, the same
        // game's alert on the other phone and the tool's on this one stay.
        Assert.True(await _service.MuteBatteryAlertAsync("TAB11", "DOFUS Touch", CancellationToken.None));

        Assert.True(await _service.IsBatteryAlertMutedAsync("TAB11", "DOFUS Touch", CancellationToken.None));
        Assert.False(await _service.IsBatteryAlertMutedAsync("XIAOMI", "DOFUS Touch", CancellationToken.None));
        Assert.False(await _service.IsBatteryAlertMutedAsync("TAB11", "DTStuff", CancellationToken.None));
    }

    [Fact]
    public async Task Reafficher_les_alertes_batterie_les_rend_toutes()
    {
        await _service.MuteBatteryAlertAsync("TAB11", "DOFUS Touch", CancellationToken.None);
        await _service.MuteBatteryAlertAsync("TAB11", "DTStuff", CancellationToken.None);

        Assert.True(await _service.UnmuteBatteryAlertsAsync(CancellationToken.None));

        Assert.False(await _service.IsBatteryAlertMutedAsync("TAB11", "DOFUS Touch", CancellationToken.None));
        Assert.False(await _service.UnmuteBatteryAlertsAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Le_personnage_Papycha_choisi_se_relit()
    {
        Assert.Equal(string.Empty, (await _service.GetAsync()).PapychaCharacterId);

        await _service.SetPapychaCharacterAsync("perso-42");

        Assert.Equal("perso-42", (await _service.GetAsync()).PapychaCharacterId);
    }

    [Fact]
    public async Task Les_personnages_ecartes_de_l_equipe_se_relisent()
    {
        // Vide par défaut : toute l'équipe est cochée.
        Assert.Empty((await _service.GetAsync()).PapychaTeamLeftOut);

        await _service.SetPapychaTeamLeftOutAsync(["perso-2", "perso-3"]);
        Assert.Equal(["perso-2", "perso-3"], (await _service.GetAsync()).PapychaTeamLeftOut);

        await _service.SetPapychaTeamLeftOutAsync([]);
        Assert.Empty((await _service.GetAsync()).PapychaTeamLeftOut);
    }

    [Fact]
    public async Task Le_niveau_et_le_bonus_dXP_se_relisent_et_une_valeur_inchangee_nenregistre_pas()
    {
        var document = await _service.GetAsync();

        Assert.Equal(0, document.RewardLevel);
        Assert.Equal(0, document.RewardXpBonus);

        await _service.SetRewardLevelAsync(87);
        await _service.SetRewardXpBonusAsync(50);

        document = await _service.GetAsync();

        Assert.Equal(87, document.RewardLevel);
        Assert.Equal(50, document.RewardXpBonus);

        var writes = 0;
        _service.Changed += (_, _) => writes++;

        await _service.SetRewardLevelAsync(87);
        await _service.SetRewardXpBonusAsync(50);

        Assert.Equal(0, writes);
    }

    [Fact]
    public async Task Le_filtre_faisables_se_relit()
    {
        Assert.False((await _service.GetAsync()).QuestFilterDoable);

        await _service.SetQuestFilterAsync(doable: true);

        Assert.True((await _service.GetAsync()).QuestFilterDoable);
    }

    [Theory]
    [InlineData("""{ "questFilterToDo": true, "questFilterAvailable": true }""", true)]
    [InlineData("""{ "questFilterToDo": false, "questFilterAvailable": true }""", true)]
    [InlineData("""{ "questFilterToDo": true, "questFilterAvailable": false }""", false)]
    [InlineData("""{ "questFilterToDo": true, "questFilterAvailable": false, "questFilterDoable": true }""", true)]
    public async Task Faisables_reprend_l_ancien_filtre_accessibles(string json, bool doable)
    {
        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(_store.FilePath, json, CancellationToken.None);

        _service.Invalidate();

        Assert.Equal(doable, (await _service.GetAsync(CancellationToken.None)).QuestFilterDoable);
    }

    [Fact]
    public async Task Recommandees_s_ouvre_sur_l_xp_avec_donjons_puis_se_relit()
    {
        var document = await _service.GetAsync();

        Assert.False(document.ProfitKamas);
        Assert.True(document.ProfitDungeons);
        Assert.False(document.ProfitSeries);

        await _service.SetProfitFiltersAsync(kamas: true, dungeons: false, series: true);

        document = await _service.GetAsync();

        Assert.True(document.ProfitKamas);
        Assert.False(document.ProfitDungeons);
        Assert.True(document.ProfitSeries);

        var writes = 0;
        _service.Changed += (_, _) => writes++;

        await _service.SetProfitFiltersAsync(kamas: true, dungeons: false, series: true);

        Assert.Equal(0, writes);
    }

    [Fact]
    public async Task Les_anciens_filtres_de_recommandees_dans_le_fichier_n_empechent_pas_la_lecture()
    {
        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(
            _store.FilePath,
            """{ "virtualDisplayDpi": 320, "profitInProgress": false, "profitNotStarted": true, "profitWithDungeon": true, "profitNoDungeon": false, "profitWithPrerequisites": true }""",
            CancellationToken.None);

        _service.Invalidate();
        var settings = await _service.GetAsync(CancellationToken.None);

        Assert.Equal(320, settings.VirtualDisplayDpi);
        Assert.True(settings.ProfitDungeons);
    }
}
