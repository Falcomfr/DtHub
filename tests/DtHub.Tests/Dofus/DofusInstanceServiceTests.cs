using DtHub.Core.Adb;
using DtHub.Core.Android;
using DtHub.Core.Devices;
using DtHub.Core.Dofus;
using DtHub.Core.Users;
using DtHub.Tests.Fakes;

namespace DtHub.Tests.Dofus;

public class DofusInstanceServiceTests
{
    /// <summary>
    /// Output captured on the reference phone, a Xiaomi 13T.
    /// </summary>
    private const string RealUsers = """
        Users:
        	UserInfo{0:Alice Martin:4c13} running
        	UserInfo{999:XSpace:801010} running
        """;

    private static AndroidDevice Device(bool connected = true) => new()
    {
        Id = "MATERIEL123",
        Serial = "USB0001",
        State = connected ? AdbDeviceState.Device : AdbDeviceState.Offline,
        Manufacturer = "Xiaomi",
        Model = "23078PND5G",
        MarketName = "Xiaomi 13T",
    };

    private static DofusInstanceService Service(FakeAdbClient adb) =>
        new(adb, new AndroidUserService(adb));

    [Fact]
    public async Task Le_jeu_installe_sur_deux_profils_donne_deux_instances()
    {
        var adb = new FakeAdbClient()
            .WithShell("pm list users", RealUsers)
            .WithShell("pm list packages", "package:com.ankama.dofustouch")
            .WithShell("resolve-activity", "com.ankama.dofustouch/.MainActivity");

        var instances = await Service(adb).DiscoverOnDeviceAsync(Device(), CancellationToken.None);

        Assert.Equal(2, instances.Count);
        Assert.Equal([0, 999], instances.Select(i => i.UserId));
        Assert.All(instances, i => Assert.Equal(
            "com.ankama.dofustouch/com.ankama.dofustouch.MainActivity", i.LaunchComponent));
    }

    [Fact]
    public async Task Chaque_instance_porte_le_nom_de_son_profil_android()
    {
        var adb = new FakeAdbClient()
            .WithShell("pm list users", RealUsers)
            .WithShell("pm list packages", "package:com.ankama.dofustouch")
            .WithShell("resolve-activity", "com.ankama.dofustouch/.MainActivity");

        var instances = await Service(adb).DiscoverOnDeviceAsync(Device(), CancellationToken.None);

        // The editable name only carries the Android profile; the
        // product name is added to the window title, not here.
        Assert.Equal("Principal", instances.Single(i => i.UserId == 0).DisplayName);
        Assert.Equal("XSpace", instances.Single(i => i.UserId == 999).DisplayName);
    }

    [Fact]
    public async Task Un_profil_sans_le_jeu_ne_produit_pas_d_instance()
    {
        var adb = new StatefulAdb();

        var instances = await new DofusInstanceService(adb, new AndroidUserService(adb))
            .DiscoverOnDeviceAsync(Device(), CancellationToken.None);

        Assert.Equal(999, Assert.Single(instances).UserId);
    }

    [Fact]
    public async Task Les_cles_d_instance_sont_distinctes_par_profil()
    {
        var adb = new FakeAdbClient()
            .WithShell("pm list users", RealUsers)
            .WithShell("pm list packages", "package:com.ankama.dofustouch")
            .WithShell("resolve-activity", "com.ankama.dofustouch/.MainActivity");

        var instances = await Service(adb).DiscoverOnDeviceAsync(Device(), CancellationToken.None);

        Assert.Equal(2, instances.Select(i => i.Key).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal("MATERIEL123|999|com.ankama.dofustouch", instances.Single(i => i.UserId == 999).Key);
    }

    [Fact]
    public async Task Un_telephone_hors_ligne_n_est_pas_interroge()
    {
        var adb = new FakeAdbClient()
            .WithShell("pm list users", RealUsers)
            .WithShell("pm list packages", "package:com.ankama.dofustouch");

        var instances = await Service(adb).DiscoverAsync([Device(connected: false)], CancellationToken.None);

        Assert.Empty(instances);
        Assert.Empty(adb.ShellCalls);
    }

    [Fact]
    public async Task Un_telephone_muet_ne_fait_pas_echouer_le_balayage()
    {
        var adb = new FakeAdbClient()
            .FailShell("pm list users", AdbErrorKind.DeviceOffline)
            .FailShell("pm list packages", AdbErrorKind.DeviceOffline);

        // Without readable profiles, the service falls back to the
        // main user, who does not have the game according to ADB: no
        // instance.
        Assert.Empty(await Service(adb).DiscoverOnDeviceAsync(Device(), CancellationToken.None));
    }

    [Fact]
    public async Task Un_paquet_absent_du_profil_est_correctement_detecte()
    {
        var adb = new FakeAdbClient()
            .WithShell("pm list users", RealUsers)
            .WithShell("pm list packages", "");

        Assert.False(await Service(adb).IsInstalledAsync("USB0001", 0, CancellationToken.None));
    }

    [Fact]
    public async Task Le_paquet_recherche_est_reglable()
    {
        var adb = new FakeAdbClient()
            .WithShell("pm list users", RealUsers)
            .WithShell("pm list packages", "package:com.exemple.autre")
            .WithShell("resolve-activity", "com.exemple.autre/.Main");

        var service = Service(adb);
        service.PackageName = "com.exemple.autre";

        var instances = await service.DiscoverOnDeviceAsync(Device(), CancellationToken.None);

        Assert.Equal(2, instances.Count);
        Assert.All(instances, i => Assert.Equal("com.exemple.autre", i.PackageName));
    }

    [Fact]
    public async Task Le_profil_android_est_transmis_a_chaque_commande()
    {
        var adb = new FakeAdbClient()
            .WithShell("pm list users", RealUsers)
            .WithShell("pm list packages", "package:com.ankama.dofustouch")
            .WithShell("resolve-activity", "com.ankama.dofustouch/.MainActivity");

        await Service(adb).DiscoverOnDeviceAsync(Device(), CancellationToken.None);

        Assert.Contains(adb.ShellCalls, c => c.Contains("--user 999", StringComparison.Ordinal));
        Assert.Contains(adb.ShellCalls, c => c.Contains("--user 0", StringComparison.Ordinal));
    }

    /// <summary>
    /// Fake ADB where the game is only installed on profile 999.
    /// </summary>
    private sealed class StatefulAdb : FakeAdbClientBase
    {
        /// <summary>
        /// What an unfiltered enumeration gives back. Every Android profile
        /// owns packages: answering nothing here would make a profile that
        /// answered look like one that could not, which is the very
        /// distinction the service draws on.
        /// </summary>
        private const string Paquets = "package:android\npackage:com.android.settings";

        public override string Shell(string joined) => joined switch
        {
            var c when c.StartsWith("pm list users", StringComparison.Ordinal) => RealUsers,
            var c when c.StartsWith("pm list packages", StringComparison.Ordinal)
                       && !c.EndsWith("dofustouch", StringComparison.Ordinal) => Paquets,
            var c when c.Contains("--user 999", StringComparison.Ordinal)
                       && c.StartsWith("pm list packages", StringComparison.Ordinal) =>
                "package:com.ankama.dofustouch",
            var c when c.Contains("resolve-activity", StringComparison.Ordinal) =>
                "com.ankama.dofustouch/.MainActivity",
            _ => string.Empty,
        };
    }

    [Fact]
    public async Task Une_copie_installee_sous_un_nom_derive_est_trouvee_aussi()
    {
        // Per-profile cloning, the one the application targets, keeps
        // the package name intact. Some vendor overlays install their
        // copy under a derived name, which the strict comparison used
        // to make invisible even though the command had reported it
        // correctly.
        var adb = new FakeAdbClient()
            .WithShell("pm list users", RealUsers)
            .WithShell(
                "pm list packages",
                "package:com.ankama.dofustouch\npackage:com.ankama.dofustouch.clone2")
            .WithShell("resolve-activity", "com.ankama.dofustouch/.MainActivity");

        var instances = await Service(adb).DiscoverOnDeviceAsync(Device(), CancellationToken.None);

        Assert.Equal(4, instances.Count);
        Assert.Contains(instances, i => i.PackageName == "com.ankama.dofustouch.clone2");

        // The reference package stays first: that is the common case.
        Assert.Equal("com.ankama.dofustouch", instances[0].PackageName);
    }

    [Fact]
    public async Task Les_copies_du_jeu_de_chaque_profil_qui_a_repondu_sont_relevees()
    {
        // What lets an uninstalled copy leave the list while its profile
        // keeps another one (Discord, 13/12/2026).
        var adb = new StatefulAdb();
        var service = new DofusInstanceService(adb, new AndroidUserService(adb));

        _ = await service.DiscoverOnDeviceAsync(Device(), CancellationToken.None);

        Assert.Equal(["com.ankama.dofustouch"], service.GamesByProfile["MATERIEL123"][999]);
        Assert.Empty(service.GamesByProfile["MATERIEL123"][0]);
    }

    [Fact]
    public async Task Un_profil_arrete_ne_releve_pas_ses_copies()
    {
        var adb = new ProfilsAdb("""
            Users:
            	UserInfo{0:Alice Martin:4c13} running
            	UserInfo{999:XSpace:801010}
            """);

        var service = new DofusInstanceService(adb, new AndroidUserService(adb));

        _ = await service.DiscoverOnDeviceAsync(Device(), CancellationToken.None);

        Assert.DoesNotContain(999, service.GamesByProfile["MATERIEL123"].Keys);
    }

    [Fact]
    public async Task Un_paquet_sans_rapport_n_est_pas_pris_pour_une_copie()
    {
        var adb = new FakeAdbClient()
            .WithShell("pm list users", RealUsers)
            .WithShell(
                "pm list packages",
                "package:com.ankama.dofustouch\npackage:com.example.autrejeu")
            .WithShell("resolve-activity", "com.ankama.dofustouch/.MainActivity");

        var instances = await Service(adb).DiscoverOnDeviceAsync(Device(), CancellationToken.None);

        Assert.Equal(2, instances.Count);
        Assert.All(instances, i => Assert.Equal("com.ankama.dofustouch", i.PackageName));
    }

    [Fact]
    public async Task Une_liste_de_profils_illisible_est_dite_et_non_tue()
    {
        // Without this word, a device whose overlay restricts "pm
        // list users" returns a single instance and looks exactly
        // like a device that really has only one profile. The second
        // account seems to have vanished.
        var adb = new FakeAdbClient()
            .FailShell("pm list users")
            .WithShell("pm list packages", "package:com.ankama.dofustouch")
            .WithShell("resolve-activity", "com.ankama.dofustouch/.MainActivity");

        var service = Service(adb);
        var instances = await service.DiscoverAsync([Device()], CancellationToken.None);

        Assert.Single(instances);
        Assert.Single(service.Warnings);
        Assert.Contains("profils", service.Warnings[0], StringComparison.Ordinal);
    }

    [Fact]
    public async Task Une_liste_de_profils_lue_ne_produit_aucun_avertissement()
    {
        var adb = new FakeAdbClient()
            .WithShell("pm list users", RealUsers)
            .WithShell("pm list packages", "package:com.ankama.dofustouch")
            .WithShell("resolve-activity", "com.ankama.dofustouch/.MainActivity");

        var service = Service(adb);
        await service.DiscoverAsync([Device()], CancellationToken.None);

        Assert.Empty(service.Warnings);
    }

    /// <summary>
    /// Fake ADB whose profile list is given, where no profile has the game
    /// and where an unfiltered enumeration answers normally.
    /// </summary>
    private sealed class ProfilsAdb(string users) : FakeAdbClientBase
    {
        public override string Shell(string joined) => joined switch
        {
            var c when c.StartsWith("pm list users", StringComparison.Ordinal) => users,
            var c when c.StartsWith("pm list packages", StringComparison.Ordinal)
                       && !c.EndsWith("dofustouch", StringComparison.Ordinal) =>
                "package:android",
            _ => string.Empty,
        };
    }

    [Fact]
    public async Task Un_profil_arrete_ne_declare_pas_l_absence_du_jeu()
    {
        // A stopped profile answers an empty package list with a zero exit
        // code, which reads exactly like a profile that answered and has no
        // game. Taken as a verdict, it had the account removed and put back
        // elsewhere in the list, without the name the user had given it.
        var adb = new ProfilsAdb("""
            Users:
            	UserInfo{0:Alice Martin:4c13} running
            	UserInfo{999:XSpace:801010}
            """);

        var service = new DofusInstanceService(adb, new AndroidUserService(adb));

        _ = await service.DiscoverOnDeviceAsync(Device(), CancellationToken.None);

        Assert.DoesNotContain(999, service.ProfilesWithoutGame["MATERIEL123"]);
    }

    [Fact]
    public async Task Un_profil_en_pause_ne_declare_pas_l_absence_du_jeu()
    {
        // Quiet mode, the 0x80 flag. The profile exists and is running, and
        // still says nothing about its packages.
        var adb = new ProfilsAdb("""
            Users:
            	UserInfo{0:Alice Martin:4c13} running
            	UserInfo{999:XSpace:801090} running
            """);

        var service = new DofusInstanceService(adb, new AndroidUserService(adb));

        _ = await service.DiscoverOnDeviceAsync(Device(), CancellationToken.None);

        Assert.DoesNotContain(999, service.ProfilesWithoutGame["MATERIEL123"]);
    }

    [Fact]
    public async Task Un_profil_dont_aucun_paquet_ne_repond_n_est_pas_declare_vide()
    {
        // No Android profile owns zero packages. An empty unfiltered
        // enumeration is proof the question never reached the package state,
        // whatever the reason, so nothing can be concluded from it.
        var adb = new FakeAdbClient()
            .WithShell("pm list users", RealUsers)
            .WithShell("pm list packages", string.Empty);

        var service = Service(adb);

        _ = await service.DiscoverOnDeviceAsync(Device(), CancellationToken.None);

        Assert.Empty(service.ProfilesWithoutGame["MATERIEL123"]);

        // Nor can the phone be said to lack the game.
        Assert.Contains("MATERIEL123", service.DevicesNotFullyRead);
    }

    [Fact]
    public async Task Un_profil_qui_repond_sans_le_jeu_est_releve_comme_tel()
    {
        // The record is used to forget the matching account. It must
        // only contain profiles that really answered.
        var adb = new StatefulAdb();
        var service = new DofusInstanceService(adb, new AndroidUserService(adb));

        _ = await service.DiscoverOnDeviceAsync(Device(), CancellationToken.None);

        Assert.Equal([0], service.ProfilesWithoutGame["MATERIEL123"]);
        Assert.DoesNotContain("MATERIEL123", service.DevicesNotFullyRead);
    }

    [Fact]
    public async Task Un_profil_qui_n_a_pas_su_repondre_n_est_pas_declare_vide()
    {
        // All the caution lies right there. The failure used to
        // return an empty list, indistinguishable from a response
        // saying "nothing": relying on it to erase an account would
        // have lost it at the first hiccup from ADB.
        var adb = new FakeAdbClient()
            .FailShell("pm list packages")
            .WithShell("pm list users", RealUsers);

        var service = Service(adb);

        var instances = await service.DiscoverOnDeviceAsync(Device(), CancellationToken.None);

        Assert.Empty(instances);
        Assert.Empty(service.ProfilesWithoutGame["MATERIEL123"]);
    }

    [Fact]
    public async Task Une_liste_de_profils_illisible_ne_releve_aucun_profil_vide()
    {
        // Without the profile list, we do not even know which
        // profiles we would be talking about: the device does not
        // enter the record at all.
        var adb = new FakeAdbClient()
            .WithShell("pm list users", "Error: could not access users")
            .WithShell("pm list packages", string.Empty);

        var service = Service(adb);

        _ = await service.DiscoverOnDeviceAsync(Device(), CancellationToken.None);

        Assert.DoesNotContain("MATERIEL123", service.ProfilesWithoutGame.Keys);
    }

    /// <summary>
    /// The main profile holds the game and a music player, the clone
    /// holds the game only. Most specific rules first: the fake answers
    /// with the first one contained in the command.
    /// </summary>
    private static FakeAdbClient PhoneWithPlayer() => new FakeAdbClient()
        .WithShell("pm list users", RealUsers)
        .WithShell("pm list packages --user 0 dofustouch", "package:com.ankama.dofustouch")
        .WithShell("pm list packages --user 999 dofustouch", "package:com.ankama.dofustouch")
        .WithShell("pm list packages --user 0", "package:com.ankama.dofustouch\npackage:com.aimp.player")
        .WithShell("pm list packages --user 999", "package:com.ankama.dofustouch")
        .WithShell("resolve-activity --brief --user 0 -c android.intent.category.LAUNCHER com.aimp.player",
            "com.aimp.player/.MainActivity")
        .WithShell("resolve-activity", "com.ankama.dofustouch/.MainActivity");

    private static readonly ShownApp Player = new("MATERIEL123", 0, "com.aimp.player", "AIMP");

    [Fact]
    public async Task Une_application_choisie_est_trouvee_sur_son_profil_avec_son_nom()
    {
        var service = Service(PhoneWithPlayer());
        service.ShownApps = [Player];

        var instances = await service.DiscoverOnDeviceAsync(Device(), CancellationToken.None);

        var player = Assert.Single(instances, i => i.PackageName == "com.aimp.player");
        Assert.Equal(0, player.UserId);
        Assert.Equal("AIMP", player.AppLabel);
        Assert.Equal("com.aimp.player/com.aimp.player.MainActivity", player.LaunchComponent);

        // The game is still found beside it, on both profiles.
        Assert.Equal(2, instances.Count(i => i.PackageName == "com.ankama.dofustouch"));
    }

    [Fact]
    public async Task Une_application_choisie_absente_de_son_profil_ne_donne_rien()
    {
        var service = Service(PhoneWithPlayer());
        service.ShownApps = [Player with { UserId = 999 }];

        var instances = await service.DiscoverOnDeviceAsync(Device(), CancellationToken.None);

        Assert.DoesNotContain(instances, i => i.PackageName == "com.aimp.player");
    }

    [Fact]
    public async Task Une_application_choisie_desinstallee_est_relevee_pour_etre_oubliee()
    {
        // A DTCloner copy, renamed and added by "+", stayed listed once
        // uninstalled and opened a black window (Discord, 13/12/2026).
        var service = Service(PhoneWithPlayer());
        service.ShownApps = [Player, Player with { UserId = 999 }];

        _ = await service.DiscoverOnDeviceAsync(Device(), CancellationToken.None);

        Assert.Equal([Player with { UserId = 999 }], service.MissingShownApps);
    }

    [Fact]
    public async Task Une_application_choisie_d_un_profil_muet_n_est_pas_relevee()
    {
        var adb = new FakeAdbClient()
            .FailShell("pm list packages")
            .WithShell("pm list users", RealUsers);
        var service = Service(adb);
        service.ShownApps = [Player];

        _ = await service.DiscoverOnDeviceAsync(Device(), CancellationToken.None);

        Assert.Empty(service.MissingShownApps);
    }

    [Fact]
    public async Task Sans_application_choisie_le_balayage_ne_pose_aucune_question_de_plus()
    {
        var adb = PhoneWithPlayer();

        _ = await Service(adb).DiscoverOnDeviceAsync(Device(), CancellationToken.None);

        // The full list is only asked of a profile that needs it.
        Assert.DoesNotContain("pm list packages --user 0", adb.ShellCalls);
        Assert.DoesNotContain("pm list packages --user 999", adb.ShellCalls);
    }

    [Fact]
    public async Task La_liste_a_choisir_donne_les_applications_de_chaque_profil_sans_le_jeu()
    {
        var adb = new FakeAdbClient()
            .WithShell("pm list users", RealUsers)
            .WithShell("query-activities --brief --user 0",
                """
                3 activities found:
                  Activity #0:
                    priority=0 preferredOrder=0 match=0x108000 specificIndex=-1 isDefault=true
                    com.ankama.dofustouch/.MainActivity
                  Activity #1:
                    priority=0 preferredOrder=0 match=0x108000 specificIndex=-1 isDefault=true
                    com.aimp.player/.MainActivity
                  Activity #2:
                    priority=0 preferredOrder=0 match=0x108000 specificIndex=-1 isDefault=true
                    com.inconnu.app/.Main
                """)
            .WithShell("query-activities --brief --user 999",
                """
                1 activities found:
                  Activity #0:
                    com.ankama.dofustouch/.MainActivity
                """);

        var profiles = await Service(adb).ListLaunchableAppsAsync(
            Device(),
            [new DeviceApp("AIMP", "com.aimp.player", false)],
            CancellationToken.None);

        var main = profiles.Single(p => p.UserId == 0);

        Assert.Equal(["AIMP", "com.inconnu.app"], main.Apps.Select(a => a.Label));
        Assert.Empty(profiles.Single(p => p.UserId == 999).Apps);
    }

    /// <summary>
    /// Whoever opens this list comes for something to play alongside the
    /// game: its companions come before the alphabet. DTStuff and OcrApp are
    /// not offered at all, they have their own buttons.
    /// </summary>
    [Fact]
    public async Task La_liste_a_choisir_met_les_applications_de_dofus_en_tete()
    {
        var adb = new FakeAdbClient()
            .WithShell("pm list users", RealUsers)
            .WithShell("query-activities --brief --user 0",
                """
                4 activities found:
                    com.aimp.player/.MainActivity
                    com.makeintouch.dtstuff/.MainActivity
                    fr.fan.dofusmap/.Main
                    com.bank.app/.Main
                """);

        var profiles = await Service(adb).ListLaunchableAppsAsync(
            Device(),
            [
                new DeviceApp("AIMP", "com.aimp.player", false),
                new DeviceApp("DTStuff", "com.makeintouch.dtstuff", false),
                new DeviceApp("Carte", "fr.fan.dofusmap", false),
                new DeviceApp("Banque", "com.bank.app", false),
            ],
            CancellationToken.None);

        Assert.Equal(
            ["Carte", "AIMP", "Banque"],
            profiles.Single(p => p.UserId == 0).Apps.Select(a => a.Label));
    }

    private const string SamsungUsers = """
        Users:
        	UserInfo{0:Propriétaire:c13} running
        	UserInfo{150:Dossier sécurisé:1030} running
        """;

    private static AndroidDevice Samsung(int sdk = 34) => new()
    {
        Id = "R5CW",
        Serial = "R5CW",
        State = AdbDeviceState.Device,
        Manufacturer = "samsung",
        Model = "SM-S911B",
        MarketName = "Galaxy S23",
        SdkVersion = sdk,
    };

    private static string InstalledIn(params int[] users) =>
        "Package [com.ankama.dofustouch] (1):\n"
        + string.Concat(users.Select(u => $"    User {u}: ceDataInode=0 installed=true hidden=false\n"));

    [Fact]
    public async Task Un_dossier_securise_qui_garde_le_jeu_le_dit()
    {
        var adb = new FakeAdbClient()
            .WithShell("pm list users", SamsungUsers)
            .FailShell("--user 150", AdbErrorKind.PermissionDenied)
            .WithShell("pm list packages", "package:com.android.chrome")
            .WithShell("dumpsys package", InstalledIn(150));

        var service = Service(adb);
        await service.DiscoverAsync([Samsung()], CancellationToken.None);

        var warning = Assert.Single(service.Warnings);
        Assert.Contains("Dossier sécurisé", warning, StringComparison.Ordinal);
        Assert.StartsWith("Galaxy S23 : déverrouillez le Dossier sécurisé", warning, StringComparison.Ordinal);
        Assert.Contains("Sécurité et confidentialité", warning, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Un_dossier_securise_ferme_au_pc_par_samsung_le_dit_sans_demander_de_deverrouiller()
    {
        // Reported on a Galaxy S21 Ultra on 11/10/2026, unlocked, game
        // inside, nothing listed. The refusal Android writes when the
        // profile forbids debugging, as relayed by the ADB client: it is
        // not the lock, so unlocking is not the remedy.
        var adb = new FakeAdbClient()
            .WithShell("pm list users", SamsungUsers)
            .WithShell("--user 150", () => throw new AdbException(
                AdbErrorKind.PermissionDenied,
                "refus",
                "shell pm list packages --user 150 dofustouch (code 255) : Exception occurred while executing 'list':\n"
                + "java.lang.SecurityException: Shell does not have permission to access user 150"))
            .WithShell("pm list packages", "package:com.android.chrome")
            .WithShell("dumpsys package", InstalledIn(150));

        var service = Service(adb);
        await service.DiscoverAsync([Samsung()], CancellationToken.None);

        var warning = Assert.Single(service.Warnings);
        Assert.StartsWith("Galaxy S23 : Samsung", warning, StringComparison.Ordinal);
        Assert.Contains("Island", warning, StringComparison.Ordinal);
        Assert.DoesNotContain("déverrouillez", warning, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Un_dossier_securise_contourne_par_un_clone_ne_dit_rien()
    {
        // Reported on a Galaxy S942B on 21/10/2026: the player followed the
        // advice, plays two accounts outside, and the old copy left in the
        // Secure Folder kept the warning up.
        var adb = new FakeAdbClient()
            .WithShell("pm list users", """
                Users:
                	UserInfo{0:Propriétaire:c13} running
                	UserInfo{10:Island:1030} running
                	UserInfo{150:Dossier sécurisé:1030} running
                """)
            .FailShell("--user 150", AdbErrorKind.PermissionDenied)
            .WithShell("pm list packages", "package:com.ankama.dofustouch")
            .WithShell("resolve-activity", "com.ankama.dofustouch/.MainActivity")
            .WithShell("dumpsys package", InstalledIn(0, 10, 150));

        var service = Service(adb);
        await service.DiscoverAsync([Samsung()], CancellationToken.None);

        Assert.Empty(service.Warnings);
    }

    [Fact]
    public async Task Un_dossier_securise_deja_joue_puis_verrouille_le_dit_malgre_un_clone()
    {
        // Played from here before: its account vanished with the lock,
        // and the other accounts do not replace it.
        var calls = 0;
        var adb = new FakeAdbClient()
            .WithShell("pm list users", """
                Users:
                	UserInfo{0:Propriétaire:c13} running
                	UserInfo{10:Island:1030} running
                	UserInfo{150:Dossier sécurisé:1030} running
                """)
            .WithShell("--user 150", () => calls++ < 2
                ? "package:com.ankama.dofustouch"
                : throw new AdbException(AdbErrorKind.PermissionDenied, "refus"))
            .WithShell("pm list packages", "package:com.ankama.dofustouch")
            .WithShell("resolve-activity", "com.ankama.dofustouch/.MainActivity")
            .WithShell("dumpsys package", InstalledIn(0, 10, 150));

        var service = Service(adb);
        await service.DiscoverAsync([Samsung()], CancellationToken.None);
        await service.DiscoverAsync([Samsung()], CancellationToken.None);

        Assert.Contains("verrouillé", Assert.Single(service.Warnings), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Un_dossier_securise_sans_le_jeu_ne_dit_rien()
    {
        // A locked Secure Folder is many Samsung owners' normal state:
        // speaking up without the game in it would be noise.
        var adb = new FakeAdbClient()
            .WithShell("pm list users", SamsungUsers)
            .FailShell("--user 150", AdbErrorKind.PermissionDenied)
            .WithShell("pm list packages", "package:com.ankama.dofustouch")
            .WithShell("resolve-activity", "com.ankama.dofustouch/.MainActivity")
            .WithShell("dumpsys package", InstalledIn(0));

        var service = Service(adb);
        await service.DiscoverAsync([Samsung()], CancellationToken.None);

        Assert.Empty(service.Warnings);
    }

    [Fact]
    public async Task Le_chemin_du_reglage_suit_la_version_d_android()
    {
        var adb = new FakeAdbClient()
            .WithShell("pm list users", SamsungUsers)
            .FailShell("--user 150", AdbErrorKind.PermissionDenied)
            .WithShell("pm list packages", "package:com.android.chrome")
            .WithShell("dumpsys package", InstalledIn(150));

        var service = Service(adb);
        await service.DiscoverAsync([Samsung(sdk: 31)], CancellationToken.None);

        Assert.Contains("Biométrie et sécurité", Assert.Single(service.Warnings), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Un_dossier_deja_lu_puis_refuse_est_dit_verrouille()
    {
        // Seen open earlier: the PC can reach it, so the only remedy left
        // is unlocking, and the sentence about Samsung blocking it goes.
        var calls = 0;
        var adb = new FakeAdbClient()
            .WithShell("pm list users", SamsungUsers)
            .WithShell("--user 150", () => calls++ < 2
                ? "package:com.ankama.dofustouch"
                : throw new AdbException(AdbErrorKind.PermissionDenied, "refus"))
            .WithShell("pm list packages", "package:com.android.chrome")
            .WithShell("resolve-activity", "com.ankama.dofustouch/.MainActivity")
            .WithShell("dumpsys package", InstalledIn(150));

        var service = Service(adb);
        await service.DiscoverAsync([Samsung()], CancellationToken.None);
        Assert.Empty(service.Warnings);

        await service.DiscoverAsync([Samsung()], CancellationToken.None);

        var warning = Assert.Single(service.Warnings);
        Assert.Contains("verrouillé", warning, StringComparison.Ordinal);
        Assert.DoesNotContain("bloque", warning, StringComparison.Ordinal);
    }
}
