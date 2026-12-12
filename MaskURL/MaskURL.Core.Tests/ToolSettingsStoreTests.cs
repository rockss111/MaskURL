using MaskURL.Core;

namespace MaskURL.Core.Tests;

public class ToolSettingsStoreTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), "maskurl-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, recursive: true);
    }

    [Fact]
    public void Save_then_load_restores_every_setting_after_a_restart()
    {
        string path = Path.Combine(_tempDir, "maskurl.settings.json");
        var saved = new ToolSettings { MaskHost = "syskeys.xyz", HandoffDelaySeconds = 45, CloakingEnabled = true };

        new ToolSettingsStore(path).Save(saved);

        var loaded = new ToolSettingsStore(path).Load();

        Assert.Equal(saved, loaded);
    }

    [Fact]
    public void Missing_file_loads_defaults_so_an_empty_field_falls_back_to_stock()
    {
        var loaded = new ToolSettingsStore(Path.Combine(_tempDir, "absent.json")).Load();

        Assert.Equal(new ToolSettings(), loaded);
        Assert.False(loaded.CloakingEnabled);
    }

    [Fact]
    public void Default_store_saves_beside_the_executable_and_a_new_store_restores_it()
    {
        var store = new ToolSettingsStore();

        try
        {
            store.Save(new ToolSettings { MaskHost = "syskeys.xyz" });

            Assert.True(File.Exists(store.FilePath), $"Settings not written beside the executable: {store.FilePath}");
            Assert.Equal("syskeys.xyz", new ToolSettingsStore().Load().MaskHost);
        }
        finally
        {
            File.Delete(store.FilePath);
        }
    }

    [Fact]
    public void Saved_mask_host_overrides_stock_templates_in_generated_output()
    {
        string path = Path.Combine(_tempDir, ToolSettingsStore.FileName);
        new ToolSettingsStore(path).Save(new ToolSettings { MaskHost = "syskeys.xyz" });

        var loaded = new ToolSettingsStore(path).Load();

        var masked = MaskedUrlGenerator.Generate("https://example.com/a", loaded.MaskHost);

        Assert.Equal("syskeys.xyz", new Uri(masked).Host);
    }

    [Fact]
    public void Corrupt_settings_file_falls_back_to_defaults_without_crashing()
    {
        string path = Path.Combine(_tempDir, ToolSettingsStore.FileName);
        Directory.CreateDirectory(_tempDir);
        File.WriteAllText(path, "{ not json");

        var loaded = new ToolSettingsStore(path).Load();

        Assert.Equal(new ToolSettings(), loaded);
    }
}
