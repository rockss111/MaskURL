using System.IO;
using System.Text.Json;

namespace MaskURL.Core;

/// <summary>Operator settings persisted beside the executable (ADR 0002). Cloaking is off by default.</summary>
public sealed record ToolSettings
{
    /// <summary>Saved Mask host; empty falls back to the stock templates.</summary>
    public string MaskHost { get; init; } = string.Empty;

    /// <summary>
    /// Provisional default kept for saved-settings compatibility; the deployed Forwarder
    /// takes its real dwell from --delay-seconds (see docs/forwarder.md).
    /// </summary>
    public int HandoffDelaySeconds { get; init; } = 30;

    /// <summary>Provisional default; the deployed Forwarder takes cloaking from --cloaking (docs/forwarder.md).</summary>
    public bool CloakingEnabled { get; init; } = false;
}

/// <summary>Reads and writes <see cref="ToolSettings"/> as a small JSON file beside the executable.</summary>
public sealed class ToolSettingsStore
{
    public const string FileName = "maskurl.settings.json";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    public ToolSettingsStore(string? filePath = null) =>
        FilePath = filePath ?? Path.Combine(AppContext.BaseDirectory, FileName);

    public string FilePath { get; }

    /// <summary>
    /// Loads saved settings; a missing or unreadable/corrupt file yields defaults
    /// (stock fallback, cloaking off) so a bad settings file never crashes startup.
    /// </summary>
    public ToolSettings Load()
    {
        if (!File.Exists(FilePath)) return new ToolSettings();
        try
        {
            return JsonSerializer.Deserialize<ToolSettings>(File.ReadAllText(FilePath), SerializerOptions) ?? new ToolSettings();
        }
        catch (Exception ex) when (ex is JsonException or IOException)
        {
            return new ToolSettings();
        }
    }

    public void Save(ToolSettings settings)
    {
        string? directory = Path.GetDirectoryName(FilePath);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(settings, SerializerOptions));
    }
}
