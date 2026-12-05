using System.Net.Http.Headers;

namespace LyrHifi.Ui.Services;

/// <summary>A file to import into the FIR library.</summary>
/// <param name="FileName">The name of the file, which the server keeps as the origin of the variants.</param>
/// <param name="Bytes">The content of the file.</param>
/// <param name="Format">How the server reads it.</param>
/// <param name="SampleRateHz">The rate of the coefficients of a text file; absent for a WAV file, which declares its own.</param>
public sealed record ImpulseFile(string FileName, ReadOnlyMemory<byte> Bytes, ImpulseFileFormat Format, uint? SampleRateHz = null)
{
    /// <summary>
    /// The file types a chooser offers for an impulse: the extensions for desktop browsers and the MIME types Android
    /// reports for text, CSV and WAV files.
    /// </summary>
    public const string Accept = ".txt,.csv,.wav,text/plain,text/csv,text/comma-separated-values,audio/wav,audio/x-wav,audio/wave";

    /// <summary>The query that describes the file to the server.</summary>
    internal string Query
    {
        get
        {
            var query = $"filename={Uri.EscapeDataString(FileName)}&format={(Format == ImpulseFileFormat.Wav ? "wav" : "text")}";
            return Format == ImpulseFileFormat.Text && SampleRateHz is { } rate ? $"{query}&sample_rate_hz={rate}" : query;
        }
    }

    /// <summary>The body of the request that uploads the file.</summary>
    /// <returns>The content.</returns>
    internal HttpContent Content() => new ReadOnlyMemoryContent(Bytes)
    {
        Headers = { ContentType = new MediaTypeHeaderValue(Format == ImpulseFileFormat.Wav ? "audio/wav" : "text/plain") },
    };
}

/// <summary>How the server reads an impulse file.</summary>
public enum ImpulseFileFormat
{
    /// <summary>One line per tap and one coefficient per channel.</summary>
    Text,

    /// <summary>A WAV file.</summary>
    Wav,
}
