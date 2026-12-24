using SilverSight.Sim.World;

namespace SilverSight.Sim.Design;

/// <summary>
/// The level being edited, with its history (BRIEF §13). Undo is by whole level: a level is never changed
/// in place, so each step back is one reference to the level as it was, and can't lie about what it restores.
/// </summary>
public sealed class LevelDocument
{
    /// <summary>The most steps back that are kept.</summary>
    public const int MostUndo = 200;

    private readonly List<(LevelDef Level, string What)> _undo = [];
    private readonly List<(LevelDef Level, string What)> _redo = [];
    private LevelDef _saved;

    /// <summary>Starts a document on a level.</summary>
    /// <param name="level">The level as it was opened or begun.</param>
    /// <param name="name">Its file name in the designer's folder, without the ending; null for one that can't be saved (the rig).</param>
    public LevelDocument(LevelDef level, string? name)
    {
        Level = level;
        _saved = level;
        Name = name;
    }

    /// <summary>The level as it stands.</summary>
    public LevelDef Level { get; private set; }

    /// <summary>The file it is saved to, without folder or ending; null if it can't be saved.</summary>
    public string? Name { get; private set; }

    /// <summary>True when the level has changed since it was opened or last saved.</summary>
    public bool Dirty => !ReferenceEquals(Level, _saved);

    /// <summary>How many times the level has changed in any way, undo and redo included: for views that rebuild when it does.</summary>
    public int Revision { get; private set; }

    /// <summary>What the last thing done was called, or what was said about one that was refused.</summary>
    public string LastMessage { get; private set; } = string.Empty;

    /// <summary>True when <see cref="LastMessage"/> is a refusal.</summary>
    public bool LastRefused { get; private set; }

    /// <summary>Whether there is anything to undo, and to redo.</summary>
    public bool CanUndo => _undo.Count > 0;

    /// <inheritdoc cref="CanUndo"/>
    public bool CanRedo => _redo.Count > 0;

    /// <summary>What undo would take back, and what redo would do again; empty if nothing.</summary>
    public string UndoWhat => _undo.Count > 0 ? _undo[^1].What : string.Empty;

    /// <inheritdoc cref="UndoWhat"/>
    public string RedoWhat => _redo.Count > 0 ? _redo[^1].What : string.Empty;

    /// <summary>
    /// Takes an edit: if it was done, the level becomes the edit's and the old one goes on the undo stack; if
    /// it was refused, nothing changes and the reason is kept to show. Returns true if it was done.
    /// </summary>
    /// <param name="what">What to call it in the undo list: "Add room", "Move wall".</param>
    /// <param name="edit">The edit.</param>
    public bool Apply(string what, in Edit edit)
    {
        if (!edit.Ok)
        {
            LastMessage = edit.Problem ?? "That can't be done.";
            LastRefused = true;
            return false;
        }

        LastRefused = false;
        LastMessage = what;
        if (ReferenceEquals(edit.Level, Level))
        {
            return true;
        }

        _undo.Add((Level, what));
        if (_undo.Count > MostUndo)
        {
            _undo.RemoveAt(0);
        }

        _redo.Clear();
        Level = edit.Level;
        Revision++;
        return true;
    }

    /// <summary>
    /// Replaces the level without a step of history: for a drag in progress, which is one edit when it ends.
    /// Call <see cref="Apply"/> or <see cref="CancelPreview"/> to finish.
    /// </summary>
    public void Preview(LevelDef level)
    {
        _previewFrom ??= Level;
        if (!ReferenceEquals(level, Level))
        {
            Level = level;
            Revision++;
        }
    }

    /// <summary>Ends a drag by keeping where it got to, as one step of history.</summary>
    public void CommitPreview(string what)
    {
        if (_previewFrom is not LevelDef from)
        {
            return;
        }

        LevelDef result = Level;
        _previewFrom = null;
        Level = from;
        Apply(what, new Edit(result));
    }

    /// <summary>Ends a drag by putting everything back.</summary>
    public void CancelPreview()
    {
        if (_previewFrom is LevelDef from)
        {
            _previewFrom = null;
            if (!ReferenceEquals(Level, from))
            {
                Level = from;
                Revision++;
            }
        }
    }

    /// <summary>True while a drag is in progress.</summary>
    public bool Previewing => _previewFrom is not null;

    private LevelDef? _previewFrom;

    /// <summary>Takes back the last change. Returns false if there is none.</summary>
    public bool Undo()
    {
        CancelPreview();
        if (_undo.Count == 0)
        {
            return false;
        }

        (LevelDef level, string what) = _undo[^1];
        _undo.RemoveAt(_undo.Count - 1);
        _redo.Add((Level, what));
        Level = level;
        Revision++;
        LastMessage = "Undid: " + what;
        LastRefused = false;
        return true;
    }

    /// <summary>Does again the last change taken back. Returns false if there is none.</summary>
    public bool Redo()
    {
        CancelPreview();
        if (_redo.Count == 0)
        {
            return false;
        }

        (LevelDef level, string what) = _redo[^1];
        _redo.RemoveAt(_redo.Count - 1);
        _undo.Add((Level, what));
        Level = level;
        Revision++;
        LastMessage = "Redid: " + what;
        LastRefused = false;
        return true;
    }

    /// <summary>Notes that the level as it stands is what is on disk, under a name.</summary>
    public void MarkSaved(string name)
    {
        Name = name;
        _saved = Level;
        LastMessage = "Saved " + name;
        LastRefused = false;
    }

    /// <summary>Says something in the status line that isn't an edit: a file that couldn't be read, a hint.</summary>
    public void Say(string message, bool refused = false)
    {
        LastMessage = message;
        LastRefused = refused;
    }
}
