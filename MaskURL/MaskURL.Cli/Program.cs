// Console surface over MaskURL.Core, used by the docs/testing.md probe and any
// script that needs generated links without launching the GUI.
//
// Usage: MaskURL.Cli <original-url> [recipient ...]
//   one argument            -> prints the single Masked URL
//   plus recipient entries  -> prints the batch plain list, one Masked URL per line;
//                              rejected recipients are reported on stderr
// The Mask host comes from the saved settings beside this executable, exactly as
// in the desktop app. Exit 1 on usage or validation errors, and when a batch
// produced no links at all.
using MaskURL.Core;

if (args.Length == 0)
{
    Console.Error.WriteLine("Usage: MaskURL.Cli <original-url> [recipient ...]");
    return 1;
}

try
{
    string maskHost = new ToolSettingsStore().Load().MaskHost;

    if (args.Length == 1)
    {
        Console.WriteLine(MaskedUrlGenerator.Generate(args[0], maskHost));
        return 0;
    }

    var batch = MaskedUrlGenerator.GenerateBatch(args[0], args[1..], maskHost);
    foreach (var link in batch.Links) Console.WriteLine(link.MaskedUrl);
    foreach (var rejected in batch.Rejected) Console.Error.WriteLine(rejected.Message);
    return batch.Links.Count == 0 ? 1 : 0;
}
catch (ArgumentException ex)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}
