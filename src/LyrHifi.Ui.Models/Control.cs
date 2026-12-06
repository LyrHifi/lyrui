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

/// <summary>A player of the server: an LMS player or a Roon zone.</summary>
/// <param name="Id">The id of the player on the server.</param>
/// <param name="Name">The name of the player.</param>
/// <param name="Playing">Whether the player plays.</param>
/// <param name="LyrDspPlayerId">
/// The id of the LyrDSP player this player of the server is, the <see cref="PlayerStatus.Id"/> of the player;
/// <see langword="null"/> for the other players of the server.
/// </param>
/// <param name="Outputs">The outputs of a Roon zone; <see langword="null"/> for an LMS player.</param>
public sealed record PlayerEntry(
    string Id,
    string Name,
    bool Playing,
    [property: JsonPropertyName("lyrdsp_player_id")] string? LyrDspPlayerId,
    List<ZoneOutput>? Outputs);

/// <summary>An output of a Roon zone.</summary>
/// <param name="OutputId">The id of the output on the Core, which stays when the output is renamed.</param>
/// <param name="Name">The name of the output.</param>
/// <param name="LyrPlayer">The output is a LyrPlayer: its source control is named <c>LyrPlayer</c>.</param>
/// <param name="LyrDspPlayerId">
/// The LyrDSP player the output is paired with, the <see cref="PlayerStatus.Id"/> of the player.
/// </param>
public sealed record ZoneOutput(
    string OutputId,
    string Name,
    [property: JsonPropertyName("lyrplayer")] bool LyrPlayer,
    [property: JsonPropertyName("lyrdsp_player_id")] string? LyrDspPlayerId);

/// <summary>A LyrPlayer output of a Roon zone, for the choice of the zone of a LyrDSP player.</summary>
/// <param name="ZoneId">The id of the zone, the <see cref="PlayerEntry.Id"/> of the zone.</param>
/// <param name="ZoneName">The name of the zone.</param>
/// <param name="OutputId">The id of the output on the Core.</param>
/// <param name="OutputName">The name of the output.</param>
/// <param name="PlayerId">
/// The LyrDSP player the output is paired with; <see langword="null"/> while the output is free.
/// </param>
/// <param name="PlayerName">The name of <paramref name="PlayerId"/>.</param>
public sealed record RoonZoneChoice(
    string ZoneId, string ZoneName, string OutputId, string OutputName, string? PlayerId, string? PlayerName);

/// <summary>The Roon output paired with a LyrDSP player.</summary>
/// <param name="OutputId">The id of the output on the Core; <see langword="null"/> while the player has none.</param>
/// <param name="ZoneId">The zone that holds the output now; <see langword="null"/> while the Core does not list it.</param>
/// <param name="Missing">The Core gave its zones and none has the output.</param>
public sealed record RoonPairing(string? OutputId, string? ZoneId, bool Missing);

/// <summary>Pairs a LyrDSP player with a Roon output, which leaves the player it was paired with.</summary>
/// <param name="OutputId">The id of the output on the Core, a LyrPlayer output.</param>
public sealed record RoonPairingRequest(string OutputId);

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
/// <param name="Ref">The reference of the track, for <c>/api/player/{id}/play</c>, where the server tells it.</param>
/// <param name="AlbumRef">The reference of the album, where the server tells it.</param>
/// <param name="ArtistRef">The reference of the artist, where the server tells it.</param>
/// <param name="StartsRadio">The track takes <see cref="ItemAction.StartRadio"/> with <paramref name="Ref"/>.</param>
public sealed record NowPlaying(
    string Line1,
    string? Line2,
    string? Line3,
    double? Duration,
    double? Position,
    string? ImageKey,
    string? ArtistImageKey,
    bool? Favorite,
    string? Ref,
    string? AlbumRef,
    string? ArtistRef,
    bool StartsRadio);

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
/// <param name="Ref">The reference of the track, for <c>/api/player/{id}/play</c>, where the server tells it.</param>
/// <param name="AlbumRef">The reference of the album, where the server tells it.</param>
/// <param name="ArtistRef">The reference of the artist, where the server tells it.</param>
/// <param name="StartsRadio">The track takes <see cref="ItemAction.StartRadio"/> with <paramref name="Ref"/>.</param>
public sealed record QueueItem(
    string Id,
    string Line1,
    string? Line2,
    string? Line3,
    double? Duration,
    string? ImageKey,
    string? Ref,
    string? AlbumRef,
    string? ArtistRef,
    bool StartsRadio);

/// <summary>The control of the server: what it offers beyond the common player, from which the interface decides what to show.</summary>
/// <param name="Kind">The kind of control.</param>
/// <param name="State">The state of the connection to the server.</param>
/// <param name="EditableQueue">The queue can be reordered, its items removed, cleared and saved as a playlist.</param>
/// <param name="Favorites">The server keeps favorites.</param>
/// <param name="PlaylistEditing">The saved playlists can be renamed and deleted, their tracks moved and removed.</param>
/// <param name="ArtistImage">The current track has an image of the artist.</param>
/// <param name="Tracks">The library lists all its tracks.</param>
/// <param name="Playlists">The library lists the saved playlists.</param>
/// <param name="NewMusic">The library lists the albums added last.</param>
/// <param name="RecentlyPlayed">The library lists the albums played last.</param>
/// <param name="Services">The server lists its online services and apps.</param>
/// <param name="Radio">The server has a catalog of internet radio.</param>
public sealed record ControlInfo(
    ControlKind Kind,
    ControlState State,
    bool EditableQueue,
    bool Favorites,
    bool PlaylistEditing,
    bool ArtistImage,
    bool Tracks,
    bool Playlists,
    bool NewMusic,
    bool RecentlyPlayed,
    bool Services,
    bool Radio);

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

/// <summary>A page of a list of the server.</summary>
/// <typeparam name="T">The kind of the items.</typeparam>
/// <param name="Offset">The index of the first item.</param>
/// <param name="Total">The number of items of the whole list.</param>
/// <param name="Items">The items.</param>
public sealed record Page<T>(int Offset, int Total, List<T> Items);

/// <summary>An artist of the library or of an online service.</summary>
/// <param name="Ref">The reference of the artist, which only the server reads.</param>
/// <param name="Name">The name.</param>
/// <param name="ImageKey">The key of an image of the artist.</param>
/// <param name="StartsRadio">The artist takes <see cref="ItemAction.StartRadio"/>.</param>
/// <param name="FromService">The artist comes from an online service and opens as a folder of its catalog.</param>
public sealed record Artist(string Ref, string Name, string? ImageKey, bool StartsRadio, bool FromService);

/// <summary>An album of the library or of an online service.</summary>
/// <param name="Ref">The reference of the album, which only the server reads.</param>
/// <param name="Title">The title.</param>
/// <param name="Artist">The artist.</param>
/// <param name="Year">The year of release.</param>
/// <param name="ImageKey">The key of the cover.</param>
/// <param name="StartsRadio">The album takes <see cref="ItemAction.StartRadio"/>.</param>
/// <param name="FromService">The album comes from an online service and opens as a folder of its catalog.</param>
/// <param name="ArtistRef">The reference of the artist, where the server tells it.</param>
public sealed record Album(
    string Ref, string Title, string? Artist, int? Year, string? ImageKey, bool StartsRadio, bool FromService, string? ArtistRef);

/// <summary>A track of the library or of an online service.</summary>
/// <param name="Ref">The reference of the track, which only the server reads.</param>
/// <param name="Title">The title.</param>
/// <param name="Artist">The artist.</param>
/// <param name="Album">The album.</param>
/// <param name="Duration">The duration in seconds.</param>
/// <param name="Number">The number of the track on its album, on its disc on an album of more discs.</param>
/// <param name="Disc">The number of the disc of the track on an album of more discs.</param>
/// <param name="ImageKey">The key of the cover.</param>
/// <param name="StartsRadio">The track takes <see cref="ItemAction.StartRadio"/>.</param>
/// <param name="AlbumRef">The reference of the album, where the server tells it.</param>
/// <param name="ArtistRef">The reference of the artist, where the server tells it.</param>
public sealed record Track(
    string Ref,
    string Title,
    string? Artist,
    string? Album,
    double? Duration,
    int? Number,
    int? Disc,
    string? ImageKey,
    bool StartsRadio,
    string? AlbumRef,
    string? ArtistRef);

/// <summary>A genre of the library.</summary>
/// <param name="Ref">The reference of the genre, which only the server reads.</param>
/// <param name="Name">The name.</param>
/// <param name="StartsRadio">The genre takes <see cref="ItemAction.StartRadio"/>.</param>
public sealed record Genre(string Ref, string Name, bool StartsRadio);

/// <summary>A saved playlist, or a playlist of an online service.</summary>
/// <param name="Ref">The reference of the playlist, which only the server reads.</param>
/// <param name="Name">The name.</param>
/// <param name="TrackCount">The number of its tracks.</param>
/// <param name="ImageKey">The key of its image.</param>
/// <param name="Editable">The playlist takes <see cref="PlaylistEdit"/>, with <see cref="ControlInfo.PlaylistEditing"/>.</param>
/// <param name="StartsRadio">The playlist takes <see cref="ItemAction.StartRadio"/>.</param>
/// <param name="FromService">The playlist comes from an online service and opens as a folder of its catalog.</param>
public sealed record Playlist(string Ref, string Name, int? TrackCount, string? ImageKey, bool Editable, bool StartsRadio, bool FromService);

/// <summary>
/// An item of a catalog without a type of music, such as the favorites, an online service or the internet radio: a
/// folder, which opens, a content or a station, which play, or the title of the section of the items after it.
/// </summary>
/// <param name="Ref">The reference of the item, which only the server reads.</param>
/// <param name="Kind">Folder, content, station or section.</param>
/// <param name="Title">The title.</param>
/// <param name="Subtitle">The line under the title.</param>
/// <param name="ImageKey">The key of its image.</param>
/// <param name="Playable">The item takes <see cref="ItemAction.PlayNow"/>; a content and a station always do.</param>
/// <param name="Queues">
/// The item, playable, also takes <see cref="ItemAction.PlayNext"/> and <see cref="ItemAction.AddToQueue"/>.
/// </param>
/// <param name="Album">The album of the library the item stands for, which opens in place of the item.</param>
public sealed record CatalogItem(
    string Ref, CatalogKind Kind, string Title, string? Subtitle, string? ImageKey, bool Playable, bool Queues, Album? Album);

/// <summary>What an item of a catalog is.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<CatalogKind>))]
public enum CatalogKind
{
    /// <summary>Opens a level of the catalog.</summary>
    Folder,

    /// <summary>Plays.</summary>
    Content,

    /// <summary>A station of the internet radio, which plays.</summary>
    Station,

    /// <summary>The title of the section of the items after it, which neither opens nor plays.</summary>
    Section,
}

/// <summary>An online service or app of the server.</summary>
/// <param name="Ref">The reference of the service, which only the server reads.</param>
/// <param name="Name">The name.</param>
/// <param name="ImageKey">The key of its image.</param>
public sealed record Service(string Ref, string Name, string? ImageKey);

/// <summary>The top of a catalog, an online service or the internet radio, with a page of its items.</summary>
/// <param name="Searchable">The catalog searches its items with a text.</param>
/// <param name="Items">The page of its items.</param>
public sealed record CatalogDetail(bool Searchable, Page<CatalogItem> Items);

/// <summary>A folder of a catalog with a page of its items.</summary>
/// <param name="Playable">
/// The folder takes <see cref="ItemAction.PlayNow"/>; <see langword="null"/> when the page does not tell, and the item
/// of the folder does.
/// </param>
/// <param name="Queues">
/// The folder, playable, also takes <see cref="ItemAction.PlayNext"/> and <see cref="ItemAction.AddToQueue"/>;
/// <see langword="null"/> when the page does not tell.
/// </param>
/// <param name="Items">The page of its items.</param>
public sealed record CatalogFolder(bool? Playable, bool? Queues, Page<CatalogItem> Items);

/// <summary>An artist with a page of its albums.</summary>
/// <param name="Artist">The artist.</param>
/// <param name="Albums">The page of its albums.</param>
public sealed record ArtistDetail(Artist Artist, Page<Album> Albums);

/// <summary>An album with a page of its tracks, in their order on the album.</summary>
/// <param name="Album">The album.</param>
/// <param name="Tracks">The page of its tracks.</param>
public sealed record AlbumDetail(Album Album, Page<Track> Tracks);

/// <summary>A genre with a page of its albums.</summary>
/// <param name="Genre">The genre.</param>
/// <param name="Albums">The page of its albums.</param>
public sealed record GenreDetail(Genre Genre, Page<Album> Albums);

/// <summary>A saved playlist with a page of its tracks, in their order in the playlist.</summary>
/// <param name="Playlist">The playlist.</param>
/// <param name="Tracks">The page of its tracks.</param>
public sealed record PlaylistDetail(Playlist Playlist, Page<Track> Tracks);

/// <summary>What plays an item on a player.</summary>
/// <param name="Ref">The reference of the item: an artist, an album, a track, a genre, a playlist or an item of a catalog.</param>
/// <param name="Action">The action.</param>
/// <param name="From">
/// With <see cref="ItemAction.PlayNow"/> on an album, a playlist or a folder of a catalog, the index of the item the
/// playing starts from.
/// </param>
public sealed record ItemPlay(string Ref, ItemAction Action, int? From = null);

/// <summary>An action on an item that plays.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<ItemAction>))]
public enum ItemAction
{
    /// <summary>Plays the item now.</summary>
    PlayNow,

    /// <summary>Plays the item after the current track.</summary>
    PlayNext,

    /// <summary>Adds the item at the end of the queue.</summary>
    AddToQueue,

    /// <summary>Starts a radio from the item.</summary>
    StartRadio,
}

/// <summary>What the interface does once an action on an item is carried out.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<ActionOutcome>))]
public enum ActionOutcome
{
    /// <summary>Nothing.</summary>
    None,

    /// <summary>Goes to the current track: the item plays.</summary>
    NowPlaying,
}

/// <summary>What an action on an item leads to, as the server answers it.</summary>
/// <param name="Outcome">What the interface does next.</param>
/// <param name="Message">What the server says about the action, such as "Added to your stations".</param>
public sealed record ItemPlayResult(ActionOutcome Outcome, string? Message);

/// <summary>A size of image of <c>/api/images/{key}</c>.</summary>
[JsonConverter(typeof(SnakeCaseEnumConverter<ImageSize>))]
public enum ImageSize
{
    /// <summary>For a list.</summary>
    List,

    /// <summary>For the current track.</summary>
    NowPlaying,
}
