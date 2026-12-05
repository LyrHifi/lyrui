using System.Text.Json.Serialization;
using LyrHifi.Ui.Models.Json;

namespace LyrHifi.Ui.Models;

/// <summary>The state of the control of the server.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<ControlState>))]
public enum ControlState
{
    /// <summary>No control: the connector plays without one.</summary>
    None,

    /// <summary>Connected to the server.</summary>
    Connected,

    /// <summary>The server waits for the user to authorize LyrDSP, as Roon does for a new extension.</summary>
    AwaitingAuthorization,

    /// <summary>The server refused the credentials.</summary>
    CredentialsRejected,

    /// <summary>The server cannot be reached, or the connection broke.</summary>
    Unreachable,
}

/// <summary>A player of the server as the selector lists it: an LMS player or a Roon zone.</summary>
/// <param name="Id">The id of the player on the server.</param>
/// <param name="Name">The name of the player.</param>
/// <param name="Playing">Whether the player plays.</param>
/// <param name="LyrDspPlayerId">
/// The id of the LyrDSP player this player of the server is, the <see cref="PlayerStatus.Id"/> of the player;
/// <see langword="null"/> for the other players of the server.
/// </param>
public sealed record PlayerEntry(
    string Id,
    string Name,
    bool Playing,
    [property: JsonPropertyName("lyrdsp_player_id")] string? LyrDspPlayerId);

/// <summary>The players of the server with their revision, as the live channel sends them.</summary>
/// <param name="Players">The players.</param>
/// <param name="Revision">
/// Grows at every publication of the server, from 1 when the server starts: a client ignores a list or a player whose
/// revision is not above the highest one it has seen.
/// </param>
public sealed record PlayerListLive(List<PlayerEntry> Players, ulong Revision);

/// <summary>The followed player with its revision, as the live channel returns it on request.</summary>
/// <param name="Snapshot">The player; <see langword="null"/> before the server told its state, or without a control.</param>
/// <param name="Revision">The revision, on the same counter as <see cref="PlayerListLive.Revision"/>.</param>
public sealed record PlayerLive(PlayerSnapshot? Snapshot, ulong Revision);

/// <summary>What the followed player shows: its state, the current track and the summary of its queue.</summary>
/// <param name="Player">The state of the player.</param>
/// <param name="NowPlaying">The current track, when there is one.</param>
/// <param name="Queue">The summary of the queue.</param>
public sealed record PlayerSnapshot(ControlPlayer Player, NowPlaying? NowPlaying, QueueSummary Queue);

/// <summary>The state of a player.</summary>
/// <param name="Id">The id of the player on the server.</param>
/// <param name="Name">The name of the player.</param>
/// <param name="State">Playing, paused, loading or stopped.</param>
/// <param name="Commands">The transport commands the player takes now.</param>
/// <param name="Shuffle">Whether the queue plays shuffled.</param>
/// <param name="Repeat">The repeat mode.</param>
/// <param name="Radio">The radio that continues when the queue ends.</param>
/// <param name="Volume">The volume.</param>
public sealed record ControlPlayer(
    string Id,
    string Name,
    PlayState State,
    List<TransportCommand> Commands,
    bool Shuffle,
    RepeatMode Repeat,
    RadioState Radio,
    PlayerVolume Volume);

/// <summary>What a player does.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<PlayState>))]
public enum PlayState
{
    /// <summary>Playing.</summary>
    Playing,

    /// <summary>Paused.</summary>
    Paused,

    /// <summary>Asked to play, waiting for the audio to start.</summary>
    Loading,

    /// <summary>Stopped.</summary>
    Stopped,
}

/// <summary>A transport command a player takes.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<TransportCommand>))]
public enum TransportCommand
{
    /// <summary>Starts playing.</summary>
    Play,

    /// <summary>Pauses.</summary>
    Pause,

    /// <summary>Stops.</summary>
    Stop,

    /// <summary>Goes to the next track.</summary>
    Next,

    /// <summary>Goes to the start of the track or to the previous one.</summary>
    Previous,

    /// <summary>Moves within the current track.</summary>
    Seek,
}

/// <summary>The repeat mode of a player.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<RepeatMode>))]
public enum RepeatMode
{
    /// <summary>No repeat.</summary>
    Off,

    /// <summary>The current track repeats.</summary>
    One,

    /// <summary>The whole queue repeats.</summary>
    All,
}

/// <summary>The radio that continues playing similar music when the queue ends.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<RadioState>))]
public enum RadioState
{
    /// <summary>On.</summary>
    On,

    /// <summary>Off.</summary>
    Off,

    /// <summary>The server has no source for it.</summary>
    Unavailable,
}

/// <summary>The volume of a player, in dB.</summary>
/// <param name="Kind">Absolute on a scale, by steps only, or fixed.</param>
/// <param name="Value">
/// The level in dB, one of <paramref name="Scale"/>, with <see cref="VolumeKind.Absolute"/>; <see langword="null"/> is
/// silence.
/// </param>
/// <param name="Scale">
/// The levels in dB the volume takes, from the lowest position of the control of the server to the highest, with
/// <see cref="VolumeKind.Absolute"/>; <see langword="null"/> is silence. Each level appears once, so a slider moves
/// over their positions.
/// </param>
/// <param name="Muted">Whether the player is muted.</param>
public sealed record PlayerVolume(VolumeKind Kind, double? Value, List<double?>? Scale, bool Muted);

/// <summary>How the volume of a player changes.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<VolumeKind>))]
public enum VolumeKind
{
    /// <summary>To a value of its scale.</summary>
    Absolute,

    /// <summary>Only up or down by steps, without a value.</summary>
    Incremental,

    /// <summary>Not at all.</summary>
    Fixed,
}

/// <summary>The current track of a player.</summary>
/// <param name="Line1">The first line, the title.</param>
/// <param name="Line2">The second line, the artist.</param>
/// <param name="Line3">The third line, the album.</param>
/// <param name="Duration">The duration in seconds, when the track has one.</param>
/// <param name="Position">The position in seconds when the snapshot was taken.</param>
/// <param name="ImageKey">The key of the cover, for <c>/api/images/{key}</c>.</param>
/// <param name="ArtistImageKey">The key of an image of the artist.</param>
/// <param name="Favorite">Whether the track is among the favorites; <see langword="null"/> when it cannot be one.</param>
public sealed record NowPlaying(
    string Line1,
    string? Line2,
    string? Line3,
    double? Duration,
    double? Position,
    string? ImageKey,
    string? ArtistImageKey,
    bool? Favorite);

/// <summary>The summary of the queue of a player; its items come a page at a time.</summary>
/// <param name="Count">The number of items.</param>
/// <param name="CurrentIndex">The index of the current item.</param>
/// <param name="RemainingSeconds">The playing time left in the queue, from the position of the current item.</param>
/// <param name="Version">Changes whenever the items change.</param>
public sealed record QueueSummary(int Count, int? CurrentIndex, double? RemainingSeconds, string Version);

/// <summary>A page of the queue of a player.</summary>
/// <param name="Offset">The index of the first item.</param>
/// <param name="Count">The number of items of the queue.</param>
/// <param name="Version">The version of the queue the items belong to.</param>
/// <param name="Items">The items.</param>
public sealed record QueuePage(int Offset, int Count, string Version, List<QueueItem> Items);

/// <summary>An item of a queue.</summary>
/// <param name="Id">The id that plays the queue from the item.</param>
/// <param name="Line1">The first line, the title.</param>
/// <param name="Line2">The second line, the artist.</param>
/// <param name="Line3">The third line, the album.</param>
/// <param name="Duration">The duration in seconds.</param>
/// <param name="ImageKey">The key of the cover.</param>
public sealed record QueueItem(string Id, string Line1, string? Line2, string? Line3, double? Duration, string? ImageKey);

/// <summary>The control of the server: what it offers beyond the common player, from which the interface decides what to show.</summary>
/// <param name="Kind">The kind of control.</param>
/// <param name="State">The state of the connection to the server.</param>
/// <param name="EditableQueue">The queue can be reordered, its items removed, cleared and saved as a playlist.</param>
/// <param name="Favorites">The server keeps favorites.</param>
/// <param name="PlaylistEditing">The saved playlists can be renamed and deleted, their tracks moved and removed.</param>
/// <param name="LibraryViews">The views of new music and of recently played music.</param>
/// <param name="ArtistImage">The current track has an image of the artist.</param>
/// <param name="Roots">The levels browsing starts from.</param>
public sealed record ControlInfo(
    ControlKind Kind,
    ControlState State,
    bool EditableQueue,
    bool Favorites,
    bool PlaylistEditing,
    bool LibraryViews,
    bool ArtistImage,
    List<BrowseRoot> Roots);

/// <summary>A command to a player.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(Play), "play")]
[JsonDerivedType(typeof(Pause), "pause")]
[JsonDerivedType(typeof(Stop), "stop")]
[JsonDerivedType(typeof(Next), "next")]
[JsonDerivedType(typeof(Previous), "previous")]
[JsonDerivedType(typeof(Seek), "seek")]
[JsonDerivedType(typeof(SetShuffle), "set_shuffle")]
[JsonDerivedType(typeof(SetRepeat), "set_repeat")]
[JsonDerivedType(typeof(SetRadio), "set_radio")]
[JsonDerivedType(typeof(SetVolume), "set_volume")]
[JsonDerivedType(typeof(StepVolume), "step_volume")]
[JsonDerivedType(typeof(SetMute), "set_mute")]
[JsonDerivedType(typeof(PlayFromQueue), "play_from_queue")]
[JsonDerivedType(typeof(MoveInQueue), "move_in_queue")]
[JsonDerivedType(typeof(RemoveFromQueue), "remove_from_queue")]
[JsonDerivedType(typeof(ClearQueue), "clear_queue")]
[JsonDerivedType(typeof(SaveQueue), "save_queue")]
[JsonDerivedType(typeof(AddFavorite), "add_favorite")]
[JsonDerivedType(typeof(RemoveFavorite), "remove_favorite")]
public abstract record PlayerCommand
{
    /// <summary>Starts playing.</summary>
    public sealed record Play : PlayerCommand;

    /// <summary>Pauses.</summary>
    public sealed record Pause : PlayerCommand;

    /// <summary>Stops.</summary>
    public sealed record Stop : PlayerCommand;

    /// <summary>Goes to the next track.</summary>
    public sealed record Next : PlayerCommand;

    /// <summary>Goes to the start of the track or to the previous one.</summary>
    public sealed record Previous : PlayerCommand;

    /// <summary>Moves within the current track.</summary>
    /// <param name="Seconds">The position from the start of the track.</param>
    public sealed record Seek(double Seconds) : PlayerCommand;

    /// <summary>Turns shuffle on or off.</summary>
    /// <param name="On">Whether the queue plays shuffled.</param>
    public sealed record SetShuffle(bool On) : PlayerCommand;

    /// <summary>Sets the repeat mode.</summary>
    /// <param name="Mode">The mode.</param>
    public sealed record SetRepeat(RepeatMode Mode) : PlayerCommand;

    /// <summary>Turns the radio at the end of the queue on or off.</summary>
    /// <param name="On">Whether the radio continues the queue.</param>
    public sealed record SetRadio(bool On) : PlayerCommand;

    /// <summary>Sets the volume, for <see cref="VolumeKind.Absolute"/>.</summary>
    /// <param name="Value">The level in dB, one of <see cref="PlayerVolume.Scale"/>; <see langword="null"/> is silence.</param>
    public sealed record SetVolume(double? Value) : PlayerCommand;

    /// <summary>Changes the volume by steps.</summary>
    /// <param name="Steps">The steps, positive up and negative down.</param>
    public sealed record StepVolume(int Steps) : PlayerCommand;

    /// <summary>Mutes or unmutes.</summary>
    /// <param name="Muted">Whether the player is muted.</param>
    public sealed record SetMute(bool Muted) : PlayerCommand;

    /// <summary>Plays the queue from an item.</summary>
    /// <param name="ItemId">The <see cref="QueueItem.Id"/>.</param>
    public sealed record PlayFromQueue(string ItemId) : PlayerCommand;

    /// <summary>Moves an item of the queue, with <see cref="ControlInfo.EditableQueue"/>.</summary>
    /// <param name="From">The index of the item.</param>
    /// <param name="To">The index it moves to.</param>
    public sealed record MoveInQueue(int From, int To) : PlayerCommand;

    /// <summary>Removes an item of the queue, with <see cref="ControlInfo.EditableQueue"/>.</summary>
    /// <param name="Index">The index of the item.</param>
    public sealed record RemoveFromQueue(int Index) : PlayerCommand;

    /// <summary>Empties the queue, with <see cref="ControlInfo.EditableQueue"/>.</summary>
    public sealed record ClearQueue : PlayerCommand;

    /// <summary>Saves the queue as a playlist, with <see cref="ControlInfo.EditableQueue"/>.</summary>
    /// <param name="Name">The name of the playlist.</param>
    public sealed record SaveQueue(string Name) : PlayerCommand;

    /// <summary>Adds the current track to the favorites, with <see cref="ControlInfo.Favorites"/>.</summary>
    public sealed record AddFavorite : PlayerCommand;

    /// <summary>Removes the current track from the favorites, with <see cref="ControlInfo.Favorites"/>.</summary>
    public sealed record RemoveFavorite : PlayerCommand;
}

/// <summary>A change of a saved playlist, with <see cref="ControlInfo.PlaylistEditing"/>.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(Rename), "rename")]
[JsonDerivedType(typeof(Delete), "delete")]
[JsonDerivedType(typeof(MoveTrack), "move_track")]
[JsonDerivedType(typeof(RemoveTrack), "remove_track")]
public abstract record PlaylistEdit
{
    /// <summary>Renames the playlist.</summary>
    /// <param name="Name">The new name.</param>
    public sealed record Rename(string Name) : PlaylistEdit;

    /// <summary>Deletes the playlist.</summary>
    public sealed record Delete : PlaylistEdit;

    /// <summary>Moves a track of the playlist.</summary>
    /// <param name="From">The index of the track.</param>
    /// <param name="To">The index it moves to.</param>
    public sealed record MoveTrack(int From, int To) : PlaylistEdit;

    /// <summary>Removes a track of the playlist.</summary>
    /// <param name="Index">The index of the track.</param>
    public sealed record RemoveTrack(int Index) : PlaylistEdit;
}

/// <summary>A level browsing starts from.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<BrowseRoot>))]
public enum BrowseRoot
{
    /// <summary>The library.</summary>
    Library,

    /// <summary>The saved playlists.</summary>
    Playlists,

    /// <summary>The radio stations.</summary>
    Radio,

    /// <summary>The online services and apps.</summary>
    Services,

    /// <summary>The favorites.</summary>
    Favorites,

    /// <summary>The albums last added to the library.</summary>
    NewMusic,

    /// <summary>The albums last played.</summary>
    RecentlyPlayed,
}

/// <summary>
/// A step of a browsing session: the session keeps a stack of levels, and each step opens a root, searches, acts on
/// an item of the current level, goes back or reloads the current level. With none of <see cref="Root"/>,
/// <see cref="Search"/>, <see cref="ItemKey"/> and <see cref="Back"/> the current level is loaded again.
/// </summary>
/// <param name="Session">
/// The session, chosen by the client for each page that browses, within its LyrDSP session; a new one starts with a
/// root or a search.
/// </param>
/// <param name="PlayerId">The player that plays what the step chooses.</param>
/// <param name="Root">Opens a root in place of the whole stack.</param>
/// <param name="Search">Searches these words, in place of the whole stack.</param>
/// <param name="ItemKey">The item of the current level to act on.</param>
/// <param name="Action">The action on <see cref="ItemKey"/>; <see cref="BrowseAction.Open"/> when absent.</param>
/// <param name="Input">The text the item asks for.</param>
/// <param name="Back">The number of levels to go back.</param>
public sealed record BrowseStep(
    string Session,
    string PlayerId,
    BrowseRoot? Root = null,
    string? Search = null,
    string? ItemKey = null,
    BrowseAction? Action = null,
    string? Input = null,
    int Back = 0);

/// <summary>What a browsing step leads to.</summary>
/// <param name="Kind">What the client does next.</param>
/// <param name="Level">With <see cref="BrowseOutcomeKind.Level"/>, the current level, whose items load by page.</param>
/// <param name="Message">With <see cref="BrowseOutcomeKind.Message"/>, the message of the server.</param>
/// <param name="IsError">With <see cref="BrowseOutcomeKind.Message"/>, whether the message reports an error.</param>
public sealed record BrowseOutcome(BrowseOutcomeKind Kind, BrowseLevel? Level, string? Message, bool IsError);

/// <summary>What a client does after a browsing step.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<BrowseOutcomeKind>))]
public enum BrowseOutcomeKind
{
    /// <summary>Shows the current level, from its first page.</summary>
    Level,

    /// <summary>Shows the message of the server; the current level stays.</summary>
    Message,

    /// <summary>Nothing: the step was carried out and the current level stays.</summary>
    None,

    /// <summary>Goes to the current track: what was chosen plays.</summary>
    NowPlaying,
}

/// <summary>A level of a browsing session.</summary>
/// <param name="Title">The title of the level.</param>
/// <param name="Subtitle">The subtitle of the level.</param>
/// <param name="Count">The number of items.</param>
/// <param name="Depth">The depth in the session, 0 for a root or a search.</param>
/// <param name="ImageKey">The image of the level.</param>
/// <param name="PlaylistId">The saved playlist whose tracks the level lists, for its editing.</param>
public sealed record BrowseLevel(string Title, string? Subtitle, int Count, int Depth, string? ImageKey, string? PlaylistId);

/// <summary>A page of the current level of a browsing session.</summary>
/// <param name="Offset">The index of the first item.</param>
/// <param name="Level">The level the items belong to.</param>
/// <param name="Items">The items.</param>
public sealed record BrowsePage(int Offset, BrowseLevel Level, List<BrowseItem> Items);

/// <summary>An item of a browse level.</summary>
/// <param name="Key">The key of the item within its level.</param>
/// <param name="Title">The title.</param>
/// <param name="Subtitle">The subtitle.</param>
/// <param name="ImageKey">The image.</param>
/// <param name="Kind">What the item is.</param>
/// <param name="Actions">The actions the item takes.</param>
/// <param name="Input">The text the item asks for before its action.</param>
/// <param name="PlaylistId">The saved playlist the item is, for its editing.</param>
public sealed record BrowseItem(
    string Key,
    string Title,
    string? Subtitle,
    string? ImageKey,
    BrowseItemKind Kind,
    List<BrowseAction> Actions,
    BrowseInput? Input,
    string? PlaylistId);

/// <summary>What an item of a browse level is.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<BrowseItemKind>))]
public enum BrowseItemKind
{
    /// <summary>Opens a level.</summary>
    List,

    /// <summary>Runs an action.</summary>
    Action,

    /// <summary>Opens a level of actions on the item.</summary>
    ActionMenu,

    /// <summary>A text without action.</summary>
    Header,

    /// <summary>Asks for a text, then opens a level or runs an action with it.</summary>
    Input,
}

/// <summary>An action on an item of a browse level.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<BrowseAction>))]
public enum BrowseAction
{
    /// <summary>Opens the level of the item, or runs it.</summary>
    Open,

    /// <summary>Plays the item now, in place of the queue.</summary>
    PlayNow,

    /// <summary>Plays the item after the current track.</summary>
    PlayNext,

    /// <summary>Adds the item at the end of the queue.</summary>
    AddToQueue,

    /// <summary>Starts a radio from the item.</summary>
    StartRadio,

    /// <summary>Opens the other actions of the item.</summary>
    Other,
}

/// <summary>The text an item asks for.</summary>
/// <param name="Prompt">The prompt.</param>
/// <param name="Value">The text the input starts with.</param>
/// <param name="IsPassword">Whether the text is a password.</param>
public sealed record BrowseInput(string Prompt, string? Value, bool IsPassword);

/// <summary>A size of image of <c>/api/images/{key}</c>.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<ImageSize>))]
public enum ImageSize
{
    /// <summary>For a list.</summary>
    List,

    /// <summary>For the current track.</summary>
    NowPlaying,
}
