using System.Globalization;

using DtHub.Core.Adb;
using DtHub.Core.Android;
using DtHub.Core.Devices;
using DtHub.Core.Localization;
using DtHub.Core.Users;

namespace DtHub.Core.Dofus;

/// <summary>
/// Finds the game's instances on the connected phones: one per Android profile
/// where the package is installed. This is all the application needs to know
/// about installed applications; it keeps no catalogue of its own.
/// </summary>
public sealed class DofusInstanceService
{
    private readonly IAdbClient _adb;
    private readonly AndroidUserService _users;

    public DofusInstanceService(IAdbClient adb, AndroidUserService users)
    {
        _adb = adb;
        _users = users;
    }

    /// <summary>
    /// The package being sought. Adjustable to survive a change on the
    /// publisher's side, but the application is designed for this one.
    /// </summary>
    public string PackageName { get; set; } = DofusPackages.DofusTouch;

    /// <summary>
    /// Applications the user asked to see besides the game, on given
    /// profiles. The sweep reports each one the phone says it has, as an
    /// instance like the game's.
    /// </summary>
    public IReadOnlyList<ShownApp> ShownApps { get; set; } = [];

    /// <summary>
    /// A package scan can drag on when a phone is under load.
    /// </summary>
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(45);

    private readonly List<string> _warnings = [];

    /// <summary>
    /// The profiles that have answered at least once since startup. Kept
    /// across scans: a Secure Folder seen open is one the PC may reach, so
    /// its later refusal can only be its lock.
    /// </summary>
    private readonly HashSet<(string DeviceId, int UserId)> _reached = [];

    /// <summary>
    /// The profiles whose last refusal was Android's "Shell does not have
    /// permission to access user", by serial: the profile forbids
    /// debugging, which Knox sets on the Secure Folder. Unlike a lock,
    /// nothing done on the phone lifts it.
    /// </summary>
    private readonly HashSet<(string Serial, int UserId)> _forbidden = [];

    /// <summary>
    /// Non-blocking issues from the last scan. A device whose profile list
    /// could not be read still yields an instance, that of the main profile:
    /// without a word about it, nothing distinguishes this case from a device
    /// that genuinely has only one profile, and the second account seems to
    /// have disappeared.
    /// </summary>
    public IReadOnlyList<string> Warnings => _warnings;

    private readonly Dictionary<string, IReadOnlyList<int>> _profiles = new(StringComparer.Ordinal);

    /// <summary>
    /// The Android profiles found on each phone, by device identifier, from
    /// the last scan.
    ///
    /// Only the phones whose list was actually read: a device that did not
    /// respond does not appear here, and nothing will therefore be concluded
    /// from its absence. This is what makes it possible to tell "this profile
    /// has disappeared" apart from "we could not look".
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyList<int>> ScannedProfiles => _profiles;

    /// <summary>
    /// Profiles that responded and do not have the game, by device.
    ///
    /// Responded is the word that matters. Asking a profile for its packages
    /// can fail, and until now the failure returned an empty list, exactly
    /// like a response saying "nothing". The two were therefore
    /// indistinguishable, and that is why nothing could be concluded from an
    /// absence: erasing an account on that basis would have lost it at ADB's
    /// first hiccup.
    ///
    /// This record only keeps the profiles whose question succeeded. A profile
    /// that refused to answer does not appear here, and nothing will therefore
    /// be concluded from its silence. Same caution as
    /// <see cref="ScannedProfiles" />, for the same reason.
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyList<int>> ProfilesWithoutGame => _without;

    /// <summary>
    /// Instances present on the given phones. An offline phone is not queried:
    /// its remembered instances are reinjected by the caller.
    /// </summary>
    private readonly Dictionary<string, IReadOnlyList<int>> _without = new(StringComparer.Ordinal);

    /// <summary>
    /// The game's packages in each profile that answered, by device then
    /// profile. A copy missing here while its profile keeps another one was
    /// uninstalled: <see cref="ProfilesWithoutGame" /> only sees a profile
    /// left with none.
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyDictionary<int, IReadOnlyList<string>>> GamesByProfile => _games;

    private readonly Dictionary<string, IReadOnlyDictionary<int, IReadOnlyList<string>>> _games = new(StringComparer.Ordinal);

    /// <summary>
    /// Applications shown by request that their profile answered it no
    /// longer has: uninstalled, so their row must go.
    /// </summary>
    public IReadOnlyList<ShownApp> MissingShownApps => _missingShown;

    private readonly List<ShownApp> _missingShown = [];

    /// <summary>
    /// The devices one of whose profiles could not be asked, or was stopped
    /// or paused: finding no account on them does not say the game is
    /// missing. It may sit in that profile, a locked Secure Folder for one,
    /// and the phone was shown "game not installed".
    ///
    /// A copy swapped whole at the end of each phone: the list reads it on
    /// the UI thread while the next search may be filling the set.
    /// </summary>
    public IReadOnlySet<string> DevicesNotFullyRead { get; private set; } =
        System.Collections.Frozen.FrozenSet<string>.Empty;

    private readonly HashSet<string> _unread = new(StringComparer.Ordinal);

    public async Task<IReadOnlyList<DofusInstance>> DiscoverAsync(
        IEnumerable<AndroidDevice> devices,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(devices);

        List<DofusInstance> instances = [];
        _warnings.Clear();
        _profiles.Clear();
        _without.Clear();
        _games.Clear();
        _missingShown.Clear();
        _unread.Clear();

        foreach (var device in devices.Where(d => d.IsConnected))
        {
            cancellationToken.ThrowIfCancellationRequested();

            instances.AddRange(
                await DiscoverOnDeviceAsync(device, cancellationToken).ConfigureAwait(false));
        }

        return instances;
    }

    /// <summary>Instances present on a specific phone.</summary>
    public async Task<IReadOnlyList<DofusInstance>> DiscoverOnDeviceAsync(
        AndroidDevice device,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(device);

        List<DofusInstance> instances = [];

        // Re-read on every scan, and not taken from cache: a profile deleted
        // on the phone would otherwise stay known indefinitely, and its line
        // would never leave the list. The command is light compared to the
        // rest of the scan, which queries the packages of each profile.
        var users = await _users.GetUsersAsync(device.Serial, refresh: true, cancellationToken)
            .ConfigureAwait(false);

        _ = _unread.Remove(device.Id);

        if (AndroidUserService.IsFallback(users))
        {
            _ = _unread.Add(device.Id);
            _warnings.Add(
                Strings.Format("ProfileListUnreadable", device.DisplayName));
        }
        else
        {
            // Read for real: we will be able to say that a profile has
            // disappeared, and not merely that we did not see it.
            _profiles[device.Id] = [.. users.Select(u => u.Id)];
        }

        List<int> sansJeu = [];
        Dictionary<int, IReadOnlyList<string>> games = [];
        (int UserId, string Text)? secureFolder = null;

        foreach (var user in users)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var packages = await TryListInstalledAsync(device.Serial, user.Id, cancellationToken)
                .ConfigureAwait(false);

            // Null means "could not ask", and not "found nothing". Only an
            // empty response allows saying that this profile does not have the
            // game.
            //
            // And only from a profile that is in a state to answer. A stopped
            // or paused profile says nothing about the game, it says something
            // about itself; taken as a verdict, it had the account removed and
            // put back elsewhere in the list, stripped of the name the user had
            // given it.
            if (packages is { Count: 0 } && user is { IsRunning: true, IsPaused: false })
            {
                sansJeu.Add(user.Id);
            }

            if (packages is not null && user is { IsRunning: true, IsPaused: false })
            {
                games[user.Id] = packages;
            }

            if (packages is null || user is not { IsRunning: true, IsPaused: false })
            {
                _ = _unread.Add(device.Id);
            }

            if (packages is not null)
            {
                _ = _reached.Add((device.Id, user.Id));
            }
            else if (IsSecureFolder(device, user)
                     && await HoldsGameAsync(device.Serial, user.Id, cancellationToken).ConfigureAwait(false))
            {
                secureFolder = (user.Id, SecureFolderWarning(
                    device,
                    _reached.Contains((device.Id, user.Id)),
                    _forbidden.Contains((device.Serial, user.Id))));
            }

            foreach (var package in packages ?? [])
            {
                var component = await ResolveComponentAsync(
                    device.Serial, user.Id, package, cancellationToken).ConfigureAwait(false);

                instances.Add(new DofusInstance
                {
                    DeviceId = device.Id,
                    DeviceName = device.DisplayName,
                    UserId = user.Id,
                    UserName = user.DisplayName,
                    PackageName = package,
                    LaunchComponent = component?.Value,
                    IsDeviceConnected = true,
                });
            }

            instances.AddRange(await DiscoverShownAppsAsync(
                device, user, packages ?? [], cancellationToken).ConfigureAwait(false));
        }

        // Only set if the profile list itself was actually read: without it,
        // we do not even know which profiles we are talking about.
        if (_profiles.ContainsKey(device.Id))
        {
            _without[device.Id] = sansJeu;
        }

        _games[device.Id] = games;

        // A second account already found means the player went around a
        // Secure Folder never opened here: its old copy is no longer news.
        if (secureFolder is { } folder
            && (_reached.Contains((device.Id, folder.UserId)) || instances.Count < 2))
        {
            _warnings.Add(folder.Text);
        }

        DevicesNotFullyRead = System.Collections.Frozen.FrozenSet.ToFrozenSet(_unread, StringComparer.Ordinal);

        return instances;
    }

    /// <summary>
    /// The applications shown by request that this profile has.
    ///
    /// A single question per profile, and only on a profile that has
    /// some: the full package list, once, rather than one command per
    /// application. A profile with none costs nothing more than before.
    /// An application the game search already found is not reported a
    /// second time.
    /// </summary>
    private async Task<IReadOnlyList<DofusInstance>> DiscoverShownAppsAsync(
        AndroidDevice device,
        AndroidUser user,
        IReadOnlyList<string> alreadyFound,
        CancellationToken cancellationToken)
    {
        var wanted = ShownApps
            .Where(a => string.Equals(a.DeviceId, device.Id, StringComparison.Ordinal)
                        && a.UserId == user.Id
                        && !alreadyFound.Contains(a.PackageName, StringComparer.Ordinal))
            .ToList();

        if (wanted.Count == 0)
        {
            return [];
        }

        // Null when the profile did not answer: nothing is shown for it,
        // and its remembered rows stay, offline, as for the game.
        if (await TryListPackagesAsync(device.Serial, user.Id, cancellationToken).ConfigureAwait(false)
            is not { } installed)
        {
            return [];
        }

        // Same guard as the game: a stopped or paused profile proves nothing.
        if (user is { IsRunning: true, IsPaused: false })
        {
            _missingShown.AddRange(wanted.Where(a => !installed.Contains(a.PackageName, StringComparer.Ordinal)));
        }

        List<DofusInstance> found = [];

        foreach (var app in wanted.Where(a => installed.Contains(a.PackageName, StringComparer.Ordinal)))
        {
            var component = await ResolveComponentAsync(
                device.Serial, user.Id, app.PackageName, cancellationToken).ConfigureAwait(false);

            found.Add(new DofusInstance
            {
                DeviceId = device.Id,
                DeviceName = device.DisplayName,
                UserId = user.Id,
                UserName = user.DisplayName,
                PackageName = app.PackageName,
                LaunchComponent = component?.Value,
                IsDeviceConnected = true,
                AppLabel = app.Label,
            });
        }

        return found;
    }

    /// <summary>
    /// The applications a phone can open, profile by profile, with the
    /// names the phone gives them: what the choice window lists.
    ///
    /// Launchable means what the phone's home screen shows, asked of
    /// each profile. The names come from <paramref name="labels" />,
    /// read on the main profile: a clone or work profile holds copies of
    /// the same packages, under the same names. A package the main
    /// profile does not know keeps its package name as its label.
    ///
    /// The game is left out: it is found on its own, and the choice
    /// window offers a separate way to add an account for it.
    /// </summary>
    public async Task<IReadOnlyList<ProfileApps>> ListLaunchableAppsAsync(
        AndroidDevice device,
        IReadOnlyList<DeviceApp> labels,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(device);
        ArgumentNullException.ThrowIfNull(labels);

        var names = labels
            .GroupBy(a => a.PackageName, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

        var users = await _users.GetUsersAsync(device.Serial, refresh: true, cancellationToken)
            .ConfigureAwait(false);

        List<ProfileApps> profiles = [];

        foreach (var user in users)
        {
            cancellationToken.ThrowIfCancellationRequested();

            IReadOnlyList<string> packages;

            try
            {
                var output = await _adb.ShellAsync(
                    device.Serial,
                    [
                        "cmd", "package", "query-activities", "--brief",
                        "--user", Text(user.Id),
                        "-a", "android.intent.action.MAIN",
                        "-c", "android.intent.category.LAUNCHER",
                    ],
                    Timeout,
                    cancellationToken).ConfigureAwait(false);

                packages = [.. PackageParser.ParseComponents(output)
                    .Select(c => c.PackageName)
                    .Distinct(StringComparer.Ordinal)];
            }
            catch (AdbException)
            {
                // A profile that refuses the question is simply not
                // offered: the others remain, and nothing it holds is
                // touched.
                continue;
            }

            // DTStuff and OcrApp have buttons of their own: not offered here.
            List<DeviceApp> apps = [.. packages
                .Where(p => !IsGame(p) && !PartnerApps.IsPartner(p))
                .Select(p => names.TryGetValue(p, out var known)
                    ? known
                    : new DeviceApp(p, p, IsSystem: false))

                // The game's companions first: they are what this list is
                // opened for, more than anything else on the phone.
                .OrderBy(a => !a.PackageName.Contains("dofus", StringComparison.OrdinalIgnoreCase)
                              && !a.Label.Contains("dofus", StringComparison.OrdinalIgnoreCase))
                .ThenBy(a => a.IsSystem)
                .ThenBy(a => a.Label, StringComparer.CurrentCultureIgnoreCase)];

            profiles.Add(new ProfileApps(user.Id, user.DisplayName, user.Type, apps));
        }

        return profiles;
    }

    /// <summary>True for the game's package or one of its renamed copies.</summary>
    private bool IsGame(string package) =>
        string.Equals(package, PackageName, StringComparison.Ordinal) || IsDerived(package);

    /// <summary>
    /// Adds an account: a fresh Android profile, the game inside it, and the
    /// profile started so it can be opened right away.
    ///
    /// This is the mechanism behind Android's multiple accounts, the very one
    /// the phone's overlay uses for its "second space". Nothing is copied or
    /// modified: <c>install-existing</c> hands the new profile the application
    /// that is already there, signed by its publisher. The profile is born,
    /// however, with its own data space, empty: the game will ask it again for
    /// its resources and its connection.
    ///
    /// The room is the phone's per-owner caps, one clone and one work profile,
    /// checked below. Not "pm get-max-users": Android only holds full users to
    /// that maximum, never a profile attached to the owner, and a phone
    /// without multi-user, which states 1, was refused a clone it would take.
    /// </summary>
    public async Task<AccountAddition> AddAccountAsync(
        string serial,
        string name,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(serial);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var existing = await _users.GetUsersAsync(serial, refresh: true, cancellationToken)
            .ConfigureAwait(false);

        // The profile attaches to the main user. No identifier is assumed: it
        // is the phone that says which of its accounts is the main one.
        if (existing.FirstOrDefault(user => user.IsPrimary) is not { } parent)
        {
            return new AccountAddition(
                false,
                Strings.Get("NoPrimaryProfile"));
        }

        // Android caps each profile type at one per main account, found on the
        // reference phone: "mMaxAllowedPerParent: 1" for the cloned as for the
        // work one. Two slots, then, and they are not equal.
        var clone = existing.FirstOrDefault(user => user.Type == AndroidUserType.CloneProfile);
        var managed = existing.FirstOrDefault(user => user.Type == AndroidUserType.ManagedProfile);

        // The cloned profile first, and by far. It is the one overlays use to
        // duplicate an application: the phone installs almost nothing into it,
        // and its icons carry no particular mark.
        //
        // The work one, meanwhile, is made for a company phone: Android fills
        // it in on its own with its full environment. Found on the reference
        // phone, 359 packages against 22 for the cloned one, and about fifteen
        // briefcase icons appeared on the home screen without anyone asking
        // for them.
        if (clone is null
            && await _users
                .TryCreateUserAsync(serial, name, parent.Id, AndroidUserType.CloneProfile, cancellationToken)
                .ConfigureAwait(false) is { } cloned)
        {
            return await FillProfileAsync(
                serial,
                cloned,
                Strings.Format("AccountAdded", name.Trim()),
                cancellationToken).ConfigureAwait(false);
        }

        // The fallback. It works, but it does not happen silently: what it
        // changes is visible on the home screen, and nobody would guess why.
        if (managed is null
            && await _users
                .TryCreateUserAsync(serial, name, parent.Id, AndroidUserType.ManagedProfile, cancellationToken)
                .ConfigureAwait(false) is { } worked)
        {
            return await FillProfileAsync(
                serial,
                worked,
                Strings.Format("AccountAddedAsWorkProfile", name.Trim()),
                cancellationToken).ConfigureAwait(false);
        }

        // A slot remained free and creation nonetheless failed: it is the
        // phone that refused, and saying so is better than working around it.
        if (clone is null || managed is null)
        {
            return new AccountAddition(false, Strings.Get("ProfileCreationRefused"));
        }

        // Both slots are taken. There remains the case of a profile that
        // occupies one without carrying anything: its game was uninstalled, it
        // no longer serves any purpose, and refusing would leave no recourse.
        // It is then reclaimed.
        //
        // Never while a slot is free: creating a profile is better than
        // commandeering someone else's, a Second Space often existing for
        // entirely different reasons than ours.
        foreach (var idle in new[] { clone, managed })
        {
            if (!await IsInstalledAsync(serial, idle.Id, cancellationToken).ConfigureAwait(false))
            {
                return await FillProfileAsync(
                    serial,
                    idle.Id,
                    Strings.Format("ProfileReused", idle.Name),
                    cancellationToken).ConfigureAwait(false);
            }
        }

        return new AccountAddition(false, Strings.Get("ProfileSlotsFull"));
    }

    /// <summary>
    /// Installs the game on a profile and starts it.
    ///
    /// Shared by the profile just created and by the one being reclaimed: both
    /// need exactly the same thing, and keeping them together avoids a reclaim
    /// forgetting the start or the check.
    /// </summary>
    private async Task<AccountAddition> FillProfileAsync(
        string serial,
        int userId,
        string success,
        CancellationToken cancellationToken)
    {
        try
        {
            await _adb.ShellAsync(
                serial,
                [
                    "pm",
                    "install-existing",
                    "--user",
                    userId.ToString(CultureInfo.InvariantCulture),
                    PackageName,
                ],
                Timeout,
                cancellationToken).ConfigureAwait(false);
        }
        catch (AdbException exception)
        {
            // The error propagates: ADB's refusal becomes the message the
            // person reads, "Le profil est créé mais le jeu n'a pas pu y être
            // installé", followed by its reason.
            return new AccountAddition(
                false,
                Strings.Format("ProfileMadeGameNotInstalled", exception.UserMessage),
                userId);
        }

        if (!await IsInstalledAsync(serial, userId, cancellationToken).ConfigureAwait(false))
        {
            return new AccountAddition(
                false,
                Strings.Get("ProfileMadeGameMissing"),
                userId);
        }

        // Started right away: an application does not open on a profile that
        // is not running, and the user has just asked for an account in order
        // to use it.
        await _users.TryStartUserAsync(serial, userId, cancellationToken).ConfigureAwait(false);

        return new AccountAddition(true, success, userId);
    }

    public async Task<bool> IsInstalledAsync(
        string serial,
        int userId,
        CancellationToken cancellationToken = default) =>
        (await ListInstalledAsync(serial, userId, cancellationToken).ConfigureAwait(false)).Count > 0;

    /// <summary>
    /// Game packages present for this Android profile.
    ///
    /// The exact name first, which by far is the most common case: cloning by
    /// profile, the one the application targets, keeps the package name
    /// intact. But some overlays install their copy under a derived name, and
    /// a strict comparison made them invisible even though the command had
    /// reported them correctly. They are therefore accepted second, provided
    /// the name contains the sought package or its last segment.
    /// </summary>
    public async Task<IReadOnlyList<string>> ListInstalledAsync(
        string serial,
        int userId,
        CancellationToken cancellationToken = default) =>
        await TryListInstalledAsync(serial, userId, cancellationToken).ConfigureAwait(false) ?? [];

    /// <summary>
    /// The game's packages for this profile, or <c>null</c> if the question
    /// did not succeed.
    ///
    /// The distinction is the whole point of this method. An empty list says
    /// "this profile responded, and it does not have the game", from which
    /// something can be concluded. <c>null</c> says "we could not ask", from
    /// which nothing is concluded. Confusing the two amounted to erasing
    /// accounts at ADB's first hiccup, and that is why the game's absence used
    /// to be of no use at all.
    /// </summary>
    public async Task<IReadOnlyList<string>?> TryListInstalledAsync(
        string serial,
        int userId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<string> found;

        try
        {
            // "pm list packages" filters by substring: the last segment brings
            // back the official package as well as its renamed copies.
            var output = await _adb.ShellAsync(
                serial,
                ["pm", "list", "packages", "--user", Text(userId), BaseToken],
                Timeout,
                cancellationToken).ConfigureAwait(false);

            found = PackageParser.ParsePackageList(output);
        }
        catch (AdbException exception)
        {
            // A profile that refuses the question does not make the scan fail,
            // and produces no instance. It is simply not declared as lacking
            // the game: we know nothing about it, except why it refused, which
            // the Secure Folder warning needs. Android's own sentence, raised
            // in UserController.handleIncomingUser for a profile under
            // DISALLOW_DEBUGGING_FEATURES; reported on a Galaxy Z Fold5 and an
            // S24, and on a player's S21 Ultra that stayed empty unlocked.
            if (exception.Details?.Contains("does not have permission to access user", StringComparison.Ordinal) == true)
            {
                _ = _forbidden.Add((serial, userId));
            }

            return null;
        }

        List<string> matches = [];

        if (found.Contains(PackageName, StringComparer.Ordinal))
        {
            matches.Add(PackageName);
        }

        matches.AddRange(found.Where(IsDerived).Order(StringComparer.Ordinal));

        // Nothing matched, so the question becomes whether the profile
        // answered at all. A stopped or paused profile returns an empty
        // list with a zero exit code, which reads exactly like a profile
        // that answered and has no game. Asking again without the filter
        // separates the two: no Android profile owns zero packages, so an
        // empty enumeration is proof the question never reached the
        // package state, whatever the reason.
        //
        // The extra call only happens on a profile that already looked
        // game-less, so at most twice per phone per sweep.
        if (matches.Count == 0
            && await TryListPackagesAsync(serial, userId, cancellationToken).ConfigureAwait(false) is null)
        {
            return null;
        }

        return matches;
    }

    /// <summary>
    /// Every package of a profile, or <c>null</c> when the profile did
    /// not answer. Used to tell an empty answer from an absent one, and by
    /// the sweep that looks for the MakeInTouch apps.
    /// </summary>
    public async Task<IReadOnlyList<string>?> TryListPackagesAsync(
        string serial,
        int userId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var output = await _adb.ShellAsync(
                serial,
                ["pm", "list", "packages", "--user", Text(userId)],
                Timeout,
                cancellationToken).ConfigureAwait(false);

            var all = PackageParser.ParsePackageList(output);

            return all.Count > 0 ? all : null;
        }
        catch (AdbException)
        {
            // Same silence as the filtered listing above, and for the same
            // reason: a profile that refuses the question tells us nothing,
            // and nothing is exactly what must be concluded from it.
            return null;
        }
    }

    /// <summary>
    /// Samsung's Secure Folder, a Knox profile. It locks on its own, and
    /// locked it refuses the shell: the game in it vanished from the list
    /// without a word.
    /// </summary>
    // ponytail: Knox numbers its Secure Folder from 150, as every report
    // of "user 150" shows; read its type from dumpsys if one ever differs.
    private static bool IsSecureFolder(AndroidDevice device, AndroidUser user) =>
        string.Equals(device.Manufacturer, "samsung", StringComparison.OrdinalIgnoreCase)
        && user.Id is >= 150 and < 160;

    /// <summary>
    /// True if the game is installed in a profile that refuses to list its
    /// packages. The main profile's <c>dumpsys package</c> knows every
    /// profile's installs, so the warning only speaks to those who put the
    /// game there.
    /// </summary>
    private async Task<bool> HoldsGameAsync(string serial, int userId, CancellationToken cancellationToken)
    {
        try
        {
            var output = await _adb.ShellAsync(serial, ["dumpsys", "package", PackageName], Timeout, cancellationToken)
                .ConfigureAwait(false);

            return PackageParser.ParseInstalledUsers(output).Contains(userId);
        }
        catch (AdbException)
        {
            // Not knowing is not knowing: no warning rather than a guess.
            return false;
        }
    }

    /// <summary>
    /// What to do, in order, with the settings path of this phone's
    /// version: Samsung moved it with One UI 5, on Android 13.
    /// </summary>
    private static string SecureFolderWarning(AndroidDevice device, bool reachedBefore, bool forbidden) =>
        forbidden
            ? Strings.Format("SecureFolderForbidden", device.DisplayName)
            : Strings.Format(
                reachedBefore ? "SecureFolderLocked" : "SecureFolderUnreachable",
                device.DisplayName,
                Strings.Get(device.SdkVersion is null or >= 33 ? "SecureFolderPathRecent" : "SecureFolderPathOlder"));

    /// <summary>
    /// Resolves the activity to launch for an Android profile.
    /// </summary>
    public async Task<AppComponent?> ResolveComponentAsync(
        string serial,
        int userId,
        CancellationToken cancellationToken = default) =>
        await ResolveComponentAsync(serial, userId, PackageName, cancellationToken)
            .ConfigureAwait(false);

    /// <summary>
    /// Resolves the activity to launch for an Android profile and a specific
    /// package. A renamed copy does not have the reference package's name:
    /// resolving it under that name would give nothing.
    /// </summary>
    public async Task<AppComponent?> ResolveComponentAsync(
        string serial,
        int userId,
        string packageName,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageName);

        try
        {
            var output = await _adb.ShellAsync(
                serial,
                [
                    "cmd", "package", "resolve-activity", "--brief",
                    "--user", Text(userId),
                    "-c", "android.intent.category.LAUNCHER",
                    packageName,
                ],
                Timeout,
                cancellationToken).ConfigureAwait(false);

            return PackageParser.ParseComponents(output)
                .FirstOrDefault(c => string.Equals(c.PackageName, packageName, StringComparison.Ordinal));
        }
        catch (AdbException)
        {
            // Silence assumed: the launch component is a convenience, and the
            // absence of a response is treated as the absence of a component.
            // The caller has its own message to say so.
            return null;
        }
    }

    /// <summary>
    /// Last segment of the package name, the one that identifies the game
    /// without the publisher. Used as a filter for the command and as a mark
    /// of the copies.
    /// </summary>
    private string BaseToken
    {
        get
        {
            var index = PackageName.LastIndexOf('.');

            return index >= 0 && index < PackageName.Length - 1
                ? PackageName[(index + 1)..]
                : PackageName;
        }
    }

    /// <summary>
    /// True for a copy of the game installed under a derived name.
    /// </summary>
    private bool IsDerived(string package) =>
        !string.Equals(package, PackageName, StringComparison.Ordinal)
        && (package.Contains(PackageName, StringComparison.Ordinal)
            || package.Contains(BaseToken, StringComparison.Ordinal));

    private static string Text(int value) => value.ToString(CultureInfo.InvariantCulture);
}

/// <summary>Game packages.</summary>
public static class DofusPackages
{
    /// <summary>Official package of DOFUS Touch.</summary>
    public const string DofusTouch = "com.ankama.dofustouch";

    /// <summary>
    /// The game's name, the same in every language, as the help's menu
    /// paths write it.
    /// </summary>
    public const string GameName = "DOFUS Touch";
}
