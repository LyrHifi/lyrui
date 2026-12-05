namespace LyrHifi.Ui.Services;

/// <summary>Who may open a page; a page without <see cref="PageAccessAttribute"/> is <see cref="Session"/>.</summary>
public enum PageAccess
{
    /// <summary>A session with the first-start procedure completed; otherwise the login, or the first start.</summary>
    Session,

    /// <summary>A session with the first-start procedure still to complete; otherwise the players, or the login.</summary>
    Setup,

    /// <summary>No session; otherwise the first start, or the players.</summary>
    SignedOut,
}

/// <summary>Declares who may open a page; the router sends everyone else where <see cref="PageAccess"/> says.</summary>
/// <param name="access">Who may open the page.</param>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class PageAccessAttribute(PageAccess access) : Attribute
{
    /// <summary>Who may open the page.</summary>
    public PageAccess Access { get; } = access;
}
