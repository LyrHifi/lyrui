using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace LyrHifi.Ui.Services;

/// <summary>The functions of the page that have no .NET API, from the module <c>lyrui.js</c> of this library.</summary>
/// <param name="js">The JavaScript runtime of the page.</param>
public sealed class PageScript(IJSRuntime js) : IAsyncDisposable
{
    private Task<IJSObjectReference>? module;

    /// <summary>Makes leaving the page ask for a confirmation, or stop asking.</summary>
    /// <param name="guard">Whether leaving asks for a confirmation.</param>
    /// <returns>A task that completes when the page applied it.</returns>
    public async Task GuardUnloadAsync(bool guard) => await (await ModuleAsync()).InvokeVoidAsync("guardUnload", guard);

    /// <summary>Goes back one entry in the history of the browser.</summary>
    /// <returns>A task that completes when the browser was asked to go back.</returns>
    public async Task BackAsync() => await js.InvokeVoidAsync("history.back");

    /// <summary>Sets the language the document declares, as <c>&lt;html lang&gt;</c>.</summary>
    /// <param name="language">The language code.</param>
    /// <returns>A task that completes when the page applied it.</returns>
    public async Task SetDocumentLanguageAsync(string language) => await (await ModuleAsync()).InvokeVoidAsync("setDocumentLanguage", language);

    /// <summary>Saves a text as a file the browser downloads.</summary>
    /// <param name="fileName">The name of the file.</param>
    /// <param name="contentType">The media type of the file.</param>
    /// <param name="text">The content.</param>
    /// <returns>A task that completes when the download started.</returns>
    public async Task DownloadAsync(string fileName, string contentType, string text) =>
        await (await ModuleAsync()).InvokeVoidAsync("download", fileName, contentType, text);

    /// <summary>A value of the browser's local storage; storage may be unavailable, and then nothing is kept.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The value, or <see langword="null"/>.</returns>
    public async Task<string?> ReadStorageAsync(string key) => await (await ModuleAsync()).InvokeAsync<string?>("readStorage", key);

    /// <summary>Keeps a value in the browser's local storage, when storage is available.</summary>
    /// <param name="key">The key.</param>
    /// <param name="value">The value.</param>
    /// <returns>A task that completes when the value is kept.</returns>
    public async Task WriteStorageAsync(string key, string value) => await (await ModuleAsync()).InvokeVoidAsync("writeStorage", key, value);

    /// <summary>Empties a file input, so that choosing the same file again raises a change; the files of the last choice stay readable.</summary>
    /// <param name="id">The id of the input.</param>
    /// <returns>A task that completes when the input is empty.</returns>
    public async Task ClearFileInputAsync(string id) => await (await ModuleAsync()).InvokeVoidAsync("clearFileInput", id);

    /// <summary>Whether the viewport matches a media query now.</summary>
    /// <param name="query">The media query, as <c>(max-width: 640px)</c>.</param>
    /// <returns>Whether it matches.</returns>
    public async Task<bool> MatchesMediaAsync(string query) => await (await ModuleAsync()).InvokeAsync<bool>("matchesMedia", query);

    /// <summary>Scrolls a list by the least amount that shows one of its children whole; a list or child not displayed stays as it is.</summary>
    /// <param name="list">The scrolling list.</param>
    /// <param name="index">The position of the child in the list.</param>
    /// <returns>A task that completes when the list scrolled.</returns>
    public async Task RevealChildAsync(ElementReference list, int index) => await (await ModuleAsync()).InvokeVoidAsync("revealChild", list, index);

    /// <summary>
    /// Sends the events of a pressed pointer to an element until the pointer is released, wherever it moves, so that the
    /// element sees its release.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="pointerId">The pointer, as <see cref="Microsoft.AspNetCore.Components.Web.PointerEventArgs.PointerId"/> gives it.</param>
    /// <returns>A task that completes when the element captures the pointer.</returns>
    public async Task CapturePointerAsync(ElementReference element, long pointerId) =>
        await (await ModuleAsync()).InvokeVoidAsync("capturePointer", element, pointerId);

    /// <summary>
    /// Lets the rows of a list be reordered by their handles, by pointer and by the arrow keys: each row carries
    /// <c>data-index</c>, its handle <c>data-drag-handle</c>, and the list the number of rows in <c>data-count</c>. A
    /// move calls <c>MoveAsync(from, to)</c> of <paramref name="target"/>, <c>to</c> being the position of the row once
    /// moved.
    /// </summary>
    /// <typeparam name="T">The type of the object that takes the moves.</typeparam>
    /// <param name="list">The list.</param>
    /// <param name="target">The object that takes the moves.</param>
    /// <returns>The reordering; disposing it stops it.</returns>
    public async Task<IJSObjectReference> ReorderRowsAsync<T>(ElementReference list, DotNetObjectReference<T> target)
        where T : class =>
        await (await ModuleAsync()).InvokeAsync<IJSObjectReference>("reorderRows", list, target);

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        // An import still under way or failed has no reference to release.
        if (module is { IsCompletedSuccessfully: true })
        {
            await module.Result.DisposeAsync();
        }
    }

    /// <summary>The module, imported on first use.</summary>
    private Task<IJSObjectReference> ModuleAsync() =>
        module ??= js.InvokeAsync<IJSObjectReference>("import", "./_content/LyrHifi.Ui/lyrui.js").AsTask();
}
