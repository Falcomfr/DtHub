namespace DtHub.Core.Papycha;

/// <summary>
/// Something a search may find a row by besides its title: a quest's NPC or
/// objective, a dungeon's boss, a guide's heading. <paramref name="Label"/> is
/// already localised, and names the field in the row's reason.
/// </summary>
public sealed record SearchHint(string Label, string Text)
{
    /// <summary>Normalized once: the search reads it on every keystroke.</summary>
    public string Key { get; } = QuestSearch.Normalize(Text);
}
