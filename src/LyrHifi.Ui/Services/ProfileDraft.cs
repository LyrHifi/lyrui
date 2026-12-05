using System.Text.Json;
using LyrHifi.Ui.Models;

namespace LyrHifi.Ui.Services;

/// <summary>
/// Hands a new or imported profile to the editor and keeps the editor's draft while the user visits the FIR library.
/// While the kept draft has unsaved changes, leaving the page asks for a confirmation.
/// </summary>
/// <param name="page">The page, for the confirmation on leaving.</param>
public sealed class ProfileDraft(PageScript page)
{
    private Kept? kept;

    /// <summary>
    /// Set by the open editor: whether it may be left, asking to discard its unsaved changes; once it allows, its draft is dropped. An action that
    /// leaves the pages without a navigation, as signing out, asks it through <see cref="LeaveEditorAsync"/>.
    /// </summary>
    public Func<Task<bool>>? EditorLeave { get; set; }

    /// <summary>Whether the open editor may be left, after its confirmation; with no editor open, it may.</summary>
    /// <returns>Whether the editor may be left.</returns>
    public Task<bool> LeaveEditorAsync() => EditorLeave?.Invoke() ?? Task.FromResult(true);

    /// <summary>The draft kept for <paramref name="key"/>, as a copy the caller may change.</summary>
    /// <param name="key">The id of the profile, or <c>new</c> for an unsaved one.</param>
    /// <returns>The draft, or <see langword="null"/> when the kept draft is of another profile or none is kept.</returns>
    public ProfileEditorDraft? Read(string key) =>
        kept is { } draft && draft.Key == key
            ? new ProfileEditorDraft(
                draft.Key,
                JsonSerializer.Deserialize(draft.Document, UiJson.Info<ProfileDocument>())!,
                draft.Profile is null ? null : JsonSerializer.Deserialize(draft.Profile, UiJson.Info<AudioProfile>()),
                draft.Baseline,
                draft.Dirty)
            : null;

    /// <summary>Keeps a copy of <paramref name="draft"/> in place of the kept one and tells the page whether leaving needs a confirmation.</summary>
    /// <param name="draft">The draft.</param>
    /// <returns>A task that completes when the page knows whether leaving needs a confirmation.</returns>
    public async Task StoreAsync(ProfileEditorDraft draft)
    {
        Keep(draft);
        await page.GuardUnloadAsync(draft.Dirty);
    }

    /// <summary>
    /// Keeps a copy of <paramref name="draft"/> in place of the kept one and leaves the confirmation on leaving as it is:
    /// an editor being disposed keeps its draft this way, as the page it ran in may already be gone.
    /// </summary>
    /// <param name="draft">The draft.</param>
    public void Keep(ProfileEditorDraft draft) =>
        kept = new Kept(
            draft.Key,
            JsonSerializer.Serialize(draft.Document, UiJson.Info<ProfileDocument>()),
            draft.Profile is null ? null : JsonSerializer.Serialize(draft.Profile, UiJson.Info<AudioProfile>()),
            draft.Baseline,
            draft.Dirty);

    /// <summary>Drops the kept draft.</summary>
    /// <returns>A task that completes when the page no longer asks for a confirmation on leaving.</returns>
    public async Task ClearAsync()
    {
        kept = null;
        await page.GuardUnloadAsync(false);
    }

    /// <summary>A draft as JSON, so that no caller shares its objects.</summary>
    private sealed record Kept(string Key, string Document, string? Profile, string Baseline, bool Dirty);
}

/// <summary>A draft of the profile editor.</summary>
/// <param name="Key">The id of the profile, or <c>new</c> for an unsaved one.</param>
/// <param name="Document">The document being edited.</param>
/// <param name="Profile">The saved profile the document was edited from.</param>
/// <param name="Baseline">The saved document as JSON.</param>
/// <param name="Dirty">The document has changes that are not saved.</param>
public sealed record ProfileEditorDraft(string Key, ProfileDocument Document, AudioProfile? Profile, string Baseline, bool Dirty);
