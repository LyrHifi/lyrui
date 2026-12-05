using LyrHifi.Ui.Models;

namespace LyrHifi.Ui.Services;

/// <summary>
/// The player section of the server API: the control of the server, the commands of its players, their queues,
/// the library, playlists and images. Every request fails with the error <c>control_inactive</c> while the connector
/// carries no control.
/// </summary>
public interface IPlayerControlApi
{
    /// <summary>The control of the server: its kind, state and capabilities.</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The control.</returns>
    Task<ControlInfo> GetControlAsync(CancellationToken cancellationToken = default);

    /// <summary>The players of the server, for the selector.</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The players.</returns>
    Task<List<PlayerEntry>> GetControlPlayersAsync(CancellationToken cancellationToken = default);

    /// <summary>What a player shows now.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The player.</returns>
    Task<PlayerSnapshot> GetPlayerAsync(string playerId, CancellationToken cancellationToken = default);

    /// <summary>A page of the queue of a player.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="offset">The index of the first item.</param>
    /// <param name="count">Most items returned.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page.</returns>
    Task<QueuePage> GetQueueAsync(string playerId, int offset, int count, CancellationToken cancellationToken = default);

    /// <summary>Sends a command to a player.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="command">The command.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes once the server took the command.</returns>
    Task SendCommandAsync(string playerId, PlayerCommand command, CancellationToken cancellationToken = default);

    /// <summary>A page of the artists of the library.</summary>
    /// <param name="offset">The index of the first artist.</param>
    /// <param name="count">Most artists returned.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page.</returns>
    Task<Page<Artist>> GetArtistsAsync(int offset, int count, CancellationToken cancellationToken = default);

    /// <summary>A page of the albums of the library.</summary>
    /// <param name="offset">The index of the first album.</param>
    /// <param name="count">Most albums returned.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page.</returns>
    Task<Page<Album>> GetAlbumsAsync(int offset, int count, CancellationToken cancellationToken = default);

    /// <summary>A page of the tracks of the library, with <see cref="ControlInfo.Tracks"/>.</summary>
    /// <param name="offset">The index of the first track.</param>
    /// <param name="count">Most tracks returned.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page.</returns>
    Task<Page<Track>> GetTracksAsync(int offset, int count, CancellationToken cancellationToken = default);

    /// <summary>A page of the genres of the library.</summary>
    /// <param name="offset">The index of the first genre.</param>
    /// <param name="count">Most genres returned.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page.</returns>
    Task<Page<Genre>> GetGenresAsync(int offset, int count, CancellationToken cancellationToken = default);

    /// <summary>A page of the saved playlists, with <see cref="ControlInfo.Playlists"/>.</summary>
    /// <param name="offset">The index of the first playlist.</param>
    /// <param name="count">Most playlists returned.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page.</returns>
    Task<Page<Playlist>> GetPlaylistsAsync(int offset, int count, CancellationToken cancellationToken = default);

    /// <summary>A page of the albums added to the library last, newest first, with <see cref="ControlInfo.NewMusic"/>.</summary>
    /// <param name="offset">The index of the first album.</param>
    /// <param name="count">Most albums returned.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page.</returns>
    Task<Page<Album>> GetNewMusicAsync(int offset, int count, CancellationToken cancellationToken = default);

    /// <summary>A page of the albums played last, the last played first, with <see cref="ControlInfo.RecentlyPlayed"/>.</summary>
    /// <param name="offset">The index of the first album.</param>
    /// <param name="count">Most albums returned.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page.</returns>
    Task<Page<Album>> GetRecentlyPlayedAsync(int offset, int count, CancellationToken cancellationToken = default);

    /// <summary>A page of the favorites, for a player, with <see cref="ControlInfo.Favorites"/>.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="offset">The index of the first item.</param>
    /// <param name="count">Most items returned.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page.</returns>
    Task<Page<CatalogItem>> GetFavoritesAsync(string playerId, int offset, int count, CancellationToken cancellationToken = default);

    /// <summary>A page of the items of a folder of a catalog, or of an item of an online service, for a player.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="folderRef">The reference of the folder or of the item of the service.</param>
    /// <param name="offset">The index of the first item.</param>
    /// <param name="count">Most items returned.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The folder, with what it takes when the server finds it out, and the page.</returns>
    Task<CatalogFolder> GetFolderAsync(string playerId, string folderRef, int offset, int count, CancellationToken cancellationToken = default);

    /// <summary>A page of the online services and apps, for a player, with <see cref="ControlInfo.Services"/>.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="offset">The index of the first service.</param>
    /// <param name="count">Most services returned.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page.</returns>
    Task<Page<Service>> GetServicesAsync(string playerId, int offset, int count, CancellationToken cancellationToken = default);

    /// <summary>The top of an online service, for a player, with a page of its items.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="serviceRef">The <see cref="Service.Ref"/>.</param>
    /// <param name="offset">The index of the first item.</param>
    /// <param name="count">Most items returned.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The top of the service.</returns>
    Task<CatalogDetail> GetServiceAsync(string playerId, string serviceRef, int offset, int count, CancellationToken cancellationToken = default);

    /// <summary>A page of the matches of <paramref name="text"/> in a searchable online service, for a player.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="serviceRef">The <see cref="Service.Ref"/>.</param>
    /// <param name="text">The text searched.</param>
    /// <param name="offset">The index of the first match.</param>
    /// <param name="count">Most matches returned.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page.</returns>
    Task<Page<CatalogItem>> SearchServiceAsync(
        string playerId, string serviceRef, string text, int offset, int count, CancellationToken cancellationToken = default);

    /// <summary>The top of the internet radio, for a player, with a page of its items, with <see cref="ControlInfo.Radio"/>.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="offset">The index of the first item.</param>
    /// <param name="count">Most items returned.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The top of the radio.</returns>
    Task<CatalogDetail> GetRadioAsync(string playerId, int offset, int count, CancellationToken cancellationToken = default);

    /// <summary>A page of the matches of <paramref name="text"/> in the searchable internet radio, for a player.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="text">The text searched.</param>
    /// <param name="offset">The index of the first match.</param>
    /// <param name="count">Most matches returned.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page.</returns>
    Task<Page<CatalogItem>> SearchRadioAsync(string playerId, string text, int offset, int count, CancellationToken cancellationToken = default);

    /// <summary>An artist with a page of its albums.</summary>
    /// <param name="artistRef">The <see cref="Artist.Ref"/>.</param>
    /// <param name="offset">The index of the first album.</param>
    /// <param name="count">Most albums returned.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The artist.</returns>
    Task<ArtistDetail> GetArtistAsync(string artistRef, int offset, int count, CancellationToken cancellationToken = default);

    /// <summary>An album with a page of its tracks.</summary>
    /// <param name="albumRef">The <see cref="Album.Ref"/>.</param>
    /// <param name="offset">The index of the first track.</param>
    /// <param name="count">Most tracks returned.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The album.</returns>
    Task<AlbumDetail> GetAlbumAsync(string albumRef, int offset, int count, CancellationToken cancellationToken = default);

    /// <summary>A genre with a page of its albums.</summary>
    /// <param name="genreRef">The <see cref="Genre.Ref"/>.</param>
    /// <param name="offset">The index of the first album.</param>
    /// <param name="count">Most albums returned.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The genre.</returns>
    Task<GenreDetail> GetGenreAsync(string genreRef, int offset, int count, CancellationToken cancellationToken = default);

    /// <summary>A saved playlist with a page of its tracks.</summary>
    /// <param name="playlistRef">The <see cref="Playlist.Ref"/>.</param>
    /// <param name="offset">The index of the first track.</param>
    /// <param name="count">Most tracks returned.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The playlist.</returns>
    Task<PlaylistDetail> GetPlaylistAsync(string playlistRef, int offset, int count, CancellationToken cancellationToken = default);

    /// <summary>A page of the artists that match a search, for the player that searches.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="text">The words searched.</param>
    /// <param name="offset">The index of the first artist.</param>
    /// <param name="count">Most artists returned.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page.</returns>
    Task<Page<Artist>> SearchArtistsAsync(string playerId, string text, int offset, int count, CancellationToken cancellationToken = default);

    /// <summary>A page of the albums that match a search, for the player that searches.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="text">The words searched.</param>
    /// <param name="offset">The index of the first album.</param>
    /// <param name="count">Most albums returned.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page.</returns>
    Task<Page<Album>> SearchAlbumsAsync(string playerId, string text, int offset, int count, CancellationToken cancellationToken = default);

    /// <summary>A page of the tracks that match a search, for the player that searches.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="text">The words searched.</param>
    /// <param name="offset">The index of the first track.</param>
    /// <param name="count">Most tracks returned.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page.</returns>
    Task<Page<Track>> SearchTracksAsync(string playerId, string text, int offset, int count, CancellationToken cancellationToken = default);

    /// <summary>A page of the playlists that match a search, for the player that searches.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="text">The words searched.</param>
    /// <param name="offset">The index of the first playlist.</param>
    /// <param name="count">Most playlists returned.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page.</returns>
    Task<Page<Playlist>> SearchPlaylistsAsync(string playerId, string text, int offset, int count, CancellationToken cancellationToken = default);

    /// <summary>Plays an item of the library, of the favorites or of an online service on a player.</summary>
    /// <param name="playerId">The player.</param>
    /// <param name="play">The item and the action.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>What the interface does next and what the server says about the action.</returns>
    Task<ItemPlayResult> PlayAsync(string playerId, ItemPlay play, CancellationToken cancellationToken = default);

    /// <summary>Changes a saved playlist.</summary>
    /// <param name="playlistRef">The <see cref="Playlist.Ref"/>.</param>
    /// <param name="edit">The change.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>A task that completes once the server made the change.</returns>
    Task EditPlaylistAsync(string playlistRef, PlaylistEdit edit, CancellationToken cancellationToken = default);

    /// <summary>The address of an image of the server, relative to the base of the API, for an <c>img</c> element.</summary>
    /// <param name="key">The key of the image, from the model.</param>
    /// <param name="size">The size.</param>
    /// <returns>The address.</returns>
    string ImageUrl(string key, ImageSize size);
}
