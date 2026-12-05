using LyrHifi.Ui.Localization;
using LyrHifi.Ui.Models;
using LyrHifi.Ui.Services;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Localization;

namespace LyrHifi.Ui.Components;

/// <summary>
/// Files chosen to import into the FIR library: several WAV files become variants of one impulse; a text file goes
/// alone.
/// </summary>
/// <param name="files">The files chosen.</param>
public sealed class ImpulseImport(IReadOnlyList<IBrowserFile> files)
{
    /// <summary>The largest impulse file the server reads.</summary>
    public const long MaximumFileBytes = 32 * 1024 * 1024;

    /// <summary>The files chosen.</summary>
    public IReadOnlyList<IBrowserFile> Files { get; } = files;

    /// <summary>How the server reads the files: WAV when every file is WAV; absent without files.</summary>
    public ImpulseFileFormat? Format =>
        Files.Count == 0 ? null
        : Files.All(file => file.Name.EndsWith(".wav", StringComparison.OrdinalIgnoreCase)) ? ImpulseFileFormat.Wav
        : ImpulseFileFormat.Text;

    /// <summary>The name of the first file without its extension, as a default impulse name; empty without files.</summary>
    public string DefaultName
    {
        get
        {
            if (Files.Count == 0)
            {
                return string.Empty;
            }
            var name = Path.GetFileNameWithoutExtension(Files[0].Name);
            return name.Length > 128 ? name[..128] : name;
        }
    }

    /// <summary>Why the files cannot be imported.</summary>
    /// <param name="localizer">The texts of the interface.</param>
    /// <returns>The reason, or <see langword="null"/>.</returns>
    public string? Error(IStringLocalizer<Strings> localizer)
    {
        var invalid = Files.FirstOrDefault(file => file.Size == 0 || file.Size > MaximumFileBytes);
        if (invalid is not null)
        {
            return localizer["impulses.fileInvalid", invalid.Name];
        }
        var wrong = Files.FirstOrDefault(file => Path.GetExtension(file.Name).ToLowerInvariant() is not (".wav" or ".txt" or ".csv"));
        if (wrong is not null)
        {
            return localizer["impulses.fileType", wrong.Name];
        }
        return Format == ImpulseFileFormat.Text && Files.Count > 1 ? localizer["impulses.oneTextFile"].Value : null;
    }

    /// <summary>Creates an impulse from the first file and adds the others as variants.</summary>
    /// <param name="api">The server API.</param>
    /// <param name="name">The name of the impulse.</param>
    /// <param name="textRate">The rate of the coefficients of a text file.</param>
    /// <returns>The impulse with every variant imported.</returns>
    /// <exception cref="ImpulseImportException">A file was refused; it names the file.</exception>
    public async Task<FirImpulse> ImportAsync(LyrDspApi api, string name, uint? textRate)
    {
        var format = Format ?? ImpulseFileFormat.Wav;
        FirImpulse? impulse = null;
        foreach (var file in Files)
        {
            try
            {
                impulse = impulse is null
                    ? await api.CreateImpulseAsync(name, await ReadAsync(file, format, textRate))
                    : await api.AddImpulseVariantAsync(impulse.Id, await ReadAsync(file, ImpulseFileFormat.Wav, null));
            }
            catch (Exception error) when (error is ApiException or HttpRequestException or IOException)
            {
                throw new ImpulseImportException(file.Name, error);
            }
        }
        return impulse!;
    }

    /// <summary>Adds the first file as a variant of an impulse.</summary>
    /// <param name="api">The server API.</param>
    /// <param name="id">The impulse.</param>
    /// <param name="textRate">The rate of the coefficients of a text file.</param>
    /// <returns>The impulse with the new variant.</returns>
    public async Task<FirImpulse> AddVariantAsync(LyrDspApi api, string id, uint? textRate) =>
        await api.AddImpulseVariantAsync(id, await ReadAsync(Files[0], Format ?? ImpulseFileFormat.Wav, textRate));

    /// <summary>How an impulse channel is applied, in words.</summary>
    /// <param name="localizer">The texts of the interface.</param>
    /// <param name="role">The role of the channel.</param>
    /// <returns>The label.</returns>
    public static string RoleLabel(IStringLocalizer<Strings> localizer, FirChannelRole role) => role is FirChannelRole.Route route
        ? localizer["impulses.route", route.InputChannel, route.OutputChannel]
        : localizer["impulses.everyChannel"];

    /// <summary>The message of a failed library call, prefixed with the file an import stopped at.</summary>
    /// <param name="localizer">The texts of the interface.</param>
    /// <param name="error">What the call threw.</param>
    /// <param name="fallback">The text when the error carries none.</param>
    /// <returns>The message.</returns>
    public static string LibraryError(IStringLocalizer<Strings> localizer, Exception error, string fallback) =>
        error is ImpulseImportException import
            ? $"{import.FileName}: {LibraryError(localizer, import.InnerException!, fallback)}"
            : localizer.ApiErrorMessage(error, fallback);

    private static async Task<ImpulseFile> ReadAsync(IBrowserFile file, ImpulseFileFormat format, uint? textRate)
    {
        using var bytes = new MemoryStream((int)file.Size);
        await using (var stream = file.OpenReadStream(MaximumFileBytes))
        {
            await stream.CopyToAsync(bytes);
        }
        return new ImpulseFile(file.Name, bytes.ToArray(), format, textRate);
    }
}

/// <summary>An import into the FIR library stopped at a file.</summary>
/// <param name="fileName">The file the server refused.</param>
/// <param name="reason">What the request threw.</param>
public sealed class ImpulseImportException(string fileName, Exception reason) : Exception(fileName, reason)
{
    /// <summary>The file the server refused.</summary>
    public string FileName { get; } = fileName;
}
