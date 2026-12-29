using System.Security.Cryptography;
using Pad8Lab.Core.Firmware;

const string command = "patch-u3cplus-xbox-ble";
if (args.Length != 3 || args[0] != command)
{
    Console.Error.WriteLine($"usage: Pad8Lab.FirmwareTool {command} <stock-gamepad.dat> <patched-output.dat>");
    return 2;
}

try
{
    var inputPath = Path.GetFullPath(args[1]);
    var outputPath = Path.GetFullPath(args[2]);
    if (string.Equals(inputPath, outputPath, StringComparison.OrdinalIgnoreCase))
        throw new ArgumentException("The output path must be different from the input path.");

    var stockDat = File.ReadAllBytes(inputPath);
    var patchedDat = U3cPlusR79XboxBlePatcher.PatchDat(stockDat);
    var temporaryPath = Path.Combine(
        Path.GetDirectoryName(outputPath)!,
        $".{Path.GetFileName(outputPath)}.{Guid.NewGuid():N}.tmp");

    try
    {
        using (var output = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            output.Write(patchedDat);
            output.Flush(flushToDisk: true);
        }
        File.Move(temporaryPath, outputPath);
    }
    finally
    {
        if (File.Exists(temporaryPath))
            File.Delete(temporaryPath);
    }

    Console.WriteLine($"Created {outputPath} ({patchedDat.Length:N0} bytes).");
    Console.WriteLine($"SHA-256: {Convert.ToHexString(SHA256.HashData(patchedDat)).ToLowerInvariant()}");
    Console.WriteLine("This command only creates a file; it does not connect to or flash a controller.");
    return 0;
}
catch (Exception exception) when (exception is IOException
                                  or UnauthorizedAccessException
                                  or InvalidDataException
                                  or InvalidOperationException
                                  or ArgumentException
                                  or FormatException)
{
    Console.Error.WriteLine($"Error: {exception.Message}");
    return 1;
}
