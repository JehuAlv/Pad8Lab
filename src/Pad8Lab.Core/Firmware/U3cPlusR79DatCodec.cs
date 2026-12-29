using System.Buffers.Binary;
using System.Globalization;
using System.Reflection;
using System.Text.Json;

namespace Pad8Lab.Core.Firmware;

public sealed record U3cPlusDatImage(byte[] Header, byte[] Firmware);

/// <summary>Offline codec for the Ultimate 3C+ r79 firmware container.</summary>
public static class U3cPlusR79DatCodec
{
    public const int HeaderSize = 28;
    public const int BlockSize = 512;

    private const uint GamepadPid = 0x2066;
    private const uint FirmwareBase = 0x6000;
    private static readonly Lazy<ushort[]> Masks = new(LoadMasks);

    public static U3cPlusDatImage Decode(ReadOnlySpan<byte> dat)
    {
        if (dat.Length < HeaderSize)
            throw new InvalidDataException($"The .dat header is truncated ({dat.Length} bytes).");

        var header = dat[..HeaderSize].ToArray();
        ValidateHeader(header);

        var payloadLength = BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(8));
        if (payloadLength != dat.Length - HeaderSize)
            throw new InvalidDataException(
                $"The .dat payload length is {dat.Length - HeaderSize}, but its header declares {payloadLength}.");

        var encrypted = dat[HeaderSize..];
        ValidatePayloadLength(encrypted.Length);
        return new U3cPlusDatImage(header, Transform(encrypted, decrypt: true));
    }

    public static byte[] Encode(ReadOnlySpan<byte> header, ReadOnlySpan<byte> firmware)
    {
        if (header.Length != HeaderSize)
            throw new InvalidDataException($"The .dat header must be {HeaderSize} bytes, not {header.Length}.");
        ValidateHeader(header);
        ValidatePayloadLength(firmware.Length);

        var dat = new byte[HeaderSize + firmware.Length];
        header.CopyTo(dat);
        BinaryPrimitives.WriteUInt32LittleEndian(dat.AsSpan(8), checked((uint)firmware.Length));
        Transform(firmware, dat.AsSpan(HeaderSize), decrypt: false);
        return dat;
    }

    public static void ValidateChecksums(ReadOnlySpan<byte> firmware)
    {
        var imageEnd = GetImageEnd(firmware);
        var storedCs1 = BinaryPrimitives.ReadUInt32LittleEndian(firmware.Slice(imageEnd, sizeof(uint)));
        var calculatedCs1 = Sum(firmware[..imageEnd]);
        if (storedCs1 != calculatedCs1)
            throw new InvalidDataException(
                $"CS1 mismatch at 0x{imageEnd:X}: stored 0x{storedCs1:X8}, calculated 0x{calculatedCs1:X8}.");

        var storedCs2 = BinaryPrimitives.ReadUInt32LittleEndian(firmware[^sizeof(uint)..]);
        var calculatedCs2 = Sum(firmware[..^sizeof(uint)]);
        if (storedCs2 != calculatedCs2)
            throw new InvalidDataException(
                $"CS2 mismatch at 0x{firmware.Length - sizeof(uint):X}: stored 0x{storedCs2:X8}, calculated 0x{calculatedCs2:X8}.");
    }

    public static byte[] FixChecksums(ReadOnlySpan<byte> firmware)
    {
        var imageEnd = GetImageEnd(firmware);
        var fixedFirmware = firmware.ToArray();
        BinaryPrimitives.WriteUInt32LittleEndian(fixedFirmware.AsSpan(imageEnd), Sum(fixedFirmware.AsSpan(0, imageEnd)));
        BinaryPrimitives.WriteUInt32LittleEndian(fixedFirmware.AsSpan(fixedFirmware.Length - sizeof(uint)),
            Sum(fixedFirmware.AsSpan(0, fixedFirmware.Length - sizeof(uint))));
        return fixedFirmware;
    }

    private static void ValidateHeader(ReadOnlySpan<byte> header)
    {
        var firmwareBase = BinaryPrimitives.ReadUInt32LittleEndian(header[4..]);
        if (firmwareBase != FirmwareBase)
            throw new InvalidDataException($"Expected a 3C+ firmware base of 0x{FirmwareBase:X}, got 0x{firmwareBase:X}.");

        var pid = BinaryPrimitives.ReadUInt32LittleEndian(header[12..]);
        if (pid != GamepadPid)
            throw new InvalidDataException($"Expected a 3C+ gamepad PID of 0x{GamepadPid:X4}, got 0x{pid:X4}.");
    }

    private static void ValidatePayloadLength(int length)
    {
        if (length == 0 || length % BlockSize != 0)
            throw new InvalidDataException(
                $"The r79 payload must be a non-empty multiple of {BlockSize} bytes, got {length}.");
    }

    private static int GetImageEnd(ReadOnlySpan<byte> firmware)
    {
        if (firmware.Length < 0x20)
            throw new InvalidDataException("The firmware image is too short to contain its checksum fields.");

        var imageEnd = BinaryPrimitives.ReadUInt32LittleEndian(firmware[0x14..]);
        if (imageEnd < 0x18 || imageEnd > firmware.Length - 8)
            throw new InvalidDataException($"Invalid CS1 offset 0x{imageEnd:X} for a {firmware.Length}-byte image.");
        return checked((int)imageEnd);
    }

    private static uint Sum(ReadOnlySpan<byte> data)
    {
        uint sum = 0;
        unchecked
        {
            foreach (var value in data)
                sum += value;
        }
        return sum;
    }

    private static byte[] Transform(ReadOnlySpan<byte> input, bool decrypt)
    {
        var output = new byte[input.Length];
        Transform(input, output, decrypt);
        return output;
    }

    private static void Transform(ReadOnlySpan<byte> input, Span<byte> output, bool decrypt)
    {
        if (input.Length != output.Length)
            throw new ArgumentException("Input and output spans must have the same length.", nameof(output));
        ValidatePayloadLength(input.Length);

        var masks = Masks.Value;
        for (var block = 0; block < input.Length / BlockSize; block++)
        {
            var source = input.Slice(block * BlockSize, BlockSize);
            var destination = output.Slice(block * BlockSize, BlockSize);
            var blockMask = GetBlockMask((uint)block, masks);
            uint previousCipher = 0;

            for (var wordIndex = 0; wordIndex < BlockSize / sizeof(uint); wordIndex++)
            {
                var offset = wordIndex * sizeof(uint);
                var value = BinaryPrimitives.ReadUInt32LittleEndian(source.Slice(offset, sizeof(uint)));
                uint transformed;
                if (decrypt)
                {
                    var deChained = wordIndex == 0 ? value : value ^ RotateRight(previousCipher, 18);
                    transformed = deChained ^ Counter((uint)block, (uint)wordIndex)
                                  ^ RotateRight(blockMask, 17 * wordIndex);
                    previousCipher = value;
                }
                else
                {
                    var deChained = value ^ Counter((uint)block, (uint)wordIndex)
                                    ^ RotateRight(blockMask, 17 * wordIndex);
                    transformed = wordIndex == 0 ? deChained : deChained ^ RotateRight(previousCipher, 18);
                    previousCipher = transformed;
                }

                BinaryPrimitives.WriteUInt32LittleEndian(destination.Slice(offset, sizeof(uint)), transformed);
            }
        }
    }

    private static uint GetBlockMask(uint block, ushort[] masks)
    {
        var e = (byte)(block + (block >> 8));
        var lowIndex = (byte)(((block & 0x80u) | ((uint)e & 0x7Fu)) ^ 0xF9u);
        return ((uint)masks[e] << 16) | (uint)masks[lowIndex];
    }

    private static uint Counter(uint block, uint wordIndex)
    {
        unchecked
        {
            return (block * 0x04204200u + (block >> 6)) + wordIndex * 0x59505805u;
        }
    }

    private static uint RotateRight(uint value, int count)
    {
        count &= 31;
        return count == 0 ? value : (value >> count) | (value << (32 - count));
    }

    private static ushort[] LoadMasks()
    {
        var resourceName = typeof(U3cPlusR79DatCodec).Assembly.GetManifestResourceNames()
            .SingleOrDefault(name => name.EndsWith(".Firmware.Blobs.r79_masks.json", StringComparison.Ordinal));
        if (resourceName is null)
            throw new InvalidOperationException("The embedded r79 mask table is missing.");

        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName)
                           ?? throw new InvalidOperationException("The embedded r79 mask table could not be opened.");
        using var document = JsonDocument.Parse(stream);
        var entries = document.RootElement;
        if (entries.ValueKind != JsonValueKind.Array || entries.GetArrayLength() != 256)
            throw new InvalidDataException("The r79 mask table must contain exactly 256 entries.");

        var masks = new ushort[256];
        var index = 0;
        foreach (var entry in entries.EnumerateArray())
        {
            var value = entry.GetString();
            if (value is null || value.Length != 10 || !value.StartsWith("0x", StringComparison.Ordinal)
                || !uint.TryParse(value.AsSpan(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var parsed))
                throw new InvalidDataException($"Invalid r79 mask entry at index {index}.");

            masks[index++] = (ushort)(parsed >> 16);
        }
        return masks;
    }
}
