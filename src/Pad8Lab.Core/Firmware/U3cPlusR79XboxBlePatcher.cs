using System.Buffers.Binary;
using System.Reflection;
using System.Text.Json;

namespace Pad8Lab.Core.Firmware;

/// <summary>Offline 0B13 Xbox BLE patch for the local Ultimate 3C+ 1.02 firmware layout.</summary>
public static class U3cPlusR79XboxBlePatcher
{
    public const int OutputImageSize = 0x34000;

    private const int StockImageSize = 209920;
    private const int StockImageEnd = 0x33278;
    private const int ExtendedTailOffset = 0x3327C;
    private const int ExtendedTailLength = 444;
    private const uint ReportMapAddress = 0x3927C;
    private static readonly Lazy<PatchBlobs> Blobs = new(LoadBlobs);

    public static byte[] PatchDat(ReadOnlySpan<byte> stockDat)
    {
        var source = U3cPlusR79DatCodec.Decode(stockDat);
        var firmware = source.Firmware;
        if (BinaryPrimitives.ReadUInt32LittleEndian(source.Header) != 102)
            throw new InvalidDataException("Expected Ultimate 3C+ firmware 1.02.");
        var revision = BinaryPrimitives.ReadUInt32LittleEndian(source.Header.AsSpan(20));
        if (revision is not (79 or 80))
            throw new InvalidDataException($"Expected Ultimate 3C+ firmware revision r79 or r80, got r{revision}.");
        if (firmware.Length != StockImageSize)
            throw new InvalidDataException($"Expected a {StockImageSize}-byte stock image, got {firmware.Length}.");
        U3cPlusR79DatCodec.ValidateChecksums(firmware);
        VerifyStockLayout(firmware);

        var blobs = Blobs.Value;
        var patched = new byte[OutputImageSize];
        Array.Fill(patched, (byte)0xFF);
        firmware.CopyTo(patched, 0);

        Write(patched, 0x330D0, Convert.FromHexString("025e04130b0905"), "Xbox PnP ID");
        patched[0x330FC] = 0x03;
        BinaryPrimitives.WriteUInt32LittleEndian(patched.AsSpan(0x32EE4), ReportMapAddress);
        BinaryPrimitives.WriteUInt16LittleEndian(patched.AsSpan(0x3310C), (ushort)blobs.ReportMap.Length);
        BinaryPrimitives.WriteUInt16LittleEndian(patched.AsSpan(0x0CB8A), 0x45C9);
        Write(patched, 0x0CBEC, Convert.FromHexString("23030402"), "Xbox report mode");

        BinaryPrimitives.WriteUInt16LittleEndian(patched.AsSpan(0x0024AE), EncodeCli(12, 17));
        BinaryPrimitives.WriteUInt16LittleEndian(patched.AsSpan(0x0024CE), EncodeCli(12, 17));
        BinaryPrimitives.WriteUInt16LittleEndian(patched.AsSpan(0x00251E), EncodeCli(12, 16));

        var rumbleHook = (byte[])blobs.RumbleHook.Clone();
        RebaseRumbleHook(rumbleHook);
        var rumbleHandler = (byte[])blobs.RumbleHandler.Clone();
        RebaseRumbleHandler(rumbleHandler);

        Write(patched, 0x0C750, rumbleHook, "rumble hook");
        Write(patched, 0x3327C, blobs.ReportMap, "Xbox report map");
        Write(patched, 0x33368, rumbleHandler, "rumble handler");
        Write(patched, 0x03802, blobs.InputSlot, "Xbox input builder");

        var checksummed = U3cPlusR79DatCodec.FixChecksums(patched);
        U3cPlusR79DatCodec.ValidateChecksums(checksummed);
        return U3cPlusR79DatCodec.Encode(source.Header, checksummed);
    }

    private static void VerifyStockLayout(ReadOnlySpan<byte> firmware)
    {
        if (BinaryPrimitives.ReadUInt32LittleEndian(firmware[0x14..]) != StockImageEnd)
            throw new InvalidDataException("Unexpected 3C+ 1.02 CS1 location.");

        Expect(firmware, 0x330D0, Convert.FromHexString("01c82d67201001"), "stock Bluetooth PnP ID");
        Expect(firmware, 0x330FC, new byte[] { 0x05 }, "stock output report reference");
        ExpectUInt32(firmware, 0x32EE4, 0x000378A4, "stock report map pointer");
        ExpectUInt16(firmware, 0x3310C, 127, "stock report map length");
        Expect(firmware, 0x318A4, Convert.FromHexString("05010905a101"), "stock report map");
        ExpectUInt16(firmware, 0x0024AE, 0x466D, "BLE dedup length hook 1");
        ExpectUInt16(firmware, 0x0024CE, 0x466D, "BLE dedup length hook 2");
        ExpectUInt16(firmware, 0x00251E, 0x467D, "BLE notify length hook");
        ExpectUInt16(firmware, 0x0C750, 0x4795, "rumble callback entry");
        ExpectUInt32(firmware, 0x0F1D2, 0xBE019523, "stock stop-rumble entry");
        ExpectUInt32(firmware, 0x0F370, 0xCC221101, "stock four-channel rumble entry");
        ExpectUInt16(firmware, 0x003802, 0x711D, "input builder entry");
        Expect(firmware, 0x0CB88, Convert.FromHexString("4146e945"), "GATT hook");
        Expect(firmware, 0x0CBEC, Convert.FromHexString("2303f402"), "report mode hook");

        var availableTail = firmware.Slice(ExtendedTailOffset, firmware.Length - sizeof(uint) - ExtendedTailOffset);
        if (availableTail.IndexOfAnyExcept((byte)0xFF) >= 0)
            throw new InvalidDataException("The 3C+ 1.02 extended tail is not free.");
        if (ExtendedTailOffset + ExtendedTailLength > OutputImageSize - sizeof(uint))
            throw new InvalidDataException("The 0B13 patch does not fit before the output checksum.");
    }

    private static void RebaseRumbleHook(Span<byte> hook)
    {
        const int jalOffset = 0x1A;
        const int oldHookAddress = 0x126FC;
        const int newHookAddress = 0x12750;
        const int oldHandlerAddress = 0x39318;
        const int newHandlerAddress = 0x39368;

        var instruction = BinaryPrimitives.ReadUInt32LittleEndian(hook[jalOffset..]);
        if ((instruction & 0x7F) != 0x6F)
            throw new InvalidDataException("Unexpected instruction in the 0B13 rumble hook.");

        var oldPc = oldHookAddress + jalOffset;
        var oldTarget = oldPc + DecodeJalImmediate(instruction);
        if (oldTarget != oldHandlerAddress)
            throw new InvalidDataException($"The 0B13 rumble hook targets 0x{oldTarget:X}, not 0x{oldHandlerAddress:X}.");

        var newPc = newHookAddress + jalOffset;
        var relocated = EncodeJal(instruction, newHandlerAddress - newPc);
        BinaryPrimitives.WriteUInt32LittleEndian(hook[jalOffset..], relocated);
    }

    private static void RebaseRumbleHandler(Span<byte> handler)
    {
        RelocateAuipcJalr(handler, 0x0E, 0x12, 0x39318, 0x39368, 0x1517E, 0x151D2);
        RelocateAuipcJalr(handler, 0xA0, 0xA4, 0x39318, 0x39368, 0x1531C, 0x15370);
    }

    private static void RelocateAuipcJalr(
        Span<byte> code,
        int auipcOffset,
        int jalrOffset,
        int oldBase,
        int newBase,
        int oldTarget,
        int newTarget)
    {
        var auipc = BinaryPrimitives.ReadUInt32LittleEndian(code[auipcOffset..]);
        var jalr = BinaryPrimitives.ReadUInt32LittleEndian(code[jalrOffset..]);
        if ((auipc & 0x7F) != 0x17 || (jalr & 0x7F) != 0x67)
            throw new InvalidDataException("Unexpected RISC-V call sequence in the 0B13 rumble handler.");

        var auipcRegister = (auipc >> 7) & 0x1F;
        var jalrBaseRegister = (jalr >> 15) & 0x1F;
        if (auipcRegister != jalrBaseRegister || ((jalr >> 12) & 0x7) != 0)
            throw new InvalidDataException("Invalid RISC-V AUIPC/JALR call sequence in the 0B13 rumble handler.");

        var auipcImmediate = SignExtend(auipc >> 12, 20) * 0x1000L;
        var oldImmediate = SignExtend(jalr >> 20, 12);
        var oldPc = oldBase + auipcOffset;
        if (oldPc + auipcImmediate + oldImmediate != oldTarget)
            throw new InvalidDataException($"The 0B13 rumble handler call does not target 0x{oldTarget:X}.");

        var newPc = newBase + auipcOffset;
        var relocationDelta = (newTarget - oldTarget) - (newPc - oldPc);
        var newImmediate = oldImmediate + relocationDelta;
        if (newImmediate is < -2048 or > 2047 || newPc + auipcImmediate + newImmediate != newTarget)
            throw new InvalidDataException("The relocated 0B13 rumble call is out of range.");

        var relocated = (jalr & 0x000FFFFF) | (((uint)newImmediate & 0xFFF) << 20);
        BinaryPrimitives.WriteUInt32LittleEndian(code[jalrOffset..], relocated);
    }

    private static int DecodeJalImmediate(uint instruction)
    {
        var immediate = ((instruction >> 31) & 0x1) << 20
                        | ((instruction >> 21) & 0x3FF) << 1
                        | ((instruction >> 20) & 0x1) << 11
                        | ((instruction >> 12) & 0xFF) << 12;
        return SignExtend(immediate, 21);
    }

    private static uint EncodeJal(uint instruction, int displacement)
    {
        if ((displacement & 1) != 0 || displacement is < -1048576 or > 1048574)
            throw new InvalidDataException("The relocated 0B13 rumble jump is out of range.");

        var immediate = (uint)displacement & 0x1FFFFF;
        return (instruction & 0x00000FFF)
               | ((immediate & 0x00100000) << 11)
               | ((immediate & 0x000007FE) << 20)
               | ((immediate & 0x00000800) << 9)
               | (immediate & 0x000FF000);
    }

    private static int SignExtend(uint value, int bitCount) =>
        (int)(value << (32 - bitCount)) >> (32 - bitCount);

    private static ushort EncodeCli(int register, int immediate)
    {
        if (register is <= 0 or > 31 || immediate is < -32 or > 31)
            throw new InvalidDataException($"Invalid C.LI operands: x{register}, {immediate}.");
        return (ushort)(0x4001 | (((immediate >> 5) & 1) << 12) | (register << 7) | ((immediate & 0x1F) << 2));
    }

    private static void Expect(ReadOnlySpan<byte> firmware, int offset, ReadOnlySpan<byte> expected, string name)
    {
        if (offset < 0 || offset > firmware.Length - expected.Length
            || !firmware.Slice(offset, expected.Length).SequenceEqual(expected))
            throw new InvalidDataException($"Unexpected {name} signature at 0x{offset:X}.");
    }

    private static void ExpectUInt16(ReadOnlySpan<byte> firmware, int offset, ushort expected, string name)
    {
        if (BinaryPrimitives.ReadUInt16LittleEndian(firmware.Slice(offset, sizeof(ushort))) != expected)
            throw new InvalidDataException($"Unexpected {name} at 0x{offset:X}.");
    }

    private static void ExpectUInt32(ReadOnlySpan<byte> firmware, int offset, uint expected, string name)
    {
        if (BinaryPrimitives.ReadUInt32LittleEndian(firmware.Slice(offset, sizeof(uint))) != expected)
            throw new InvalidDataException($"Unexpected {name} at 0x{offset:X}.");
    }

    private static void Write(Span<byte> firmware, int offset, ReadOnlySpan<byte> data, string name)
    {
        if (offset < 0 || offset > firmware.Length - data.Length)
            throw new InvalidDataException($"{name} does not fit at 0x{offset:X}.");
        data.CopyTo(firmware[offset..]);
    }

    private static PatchBlobs LoadBlobs()
    {
        var resourceName = typeof(U3cPlusR79XboxBlePatcher).Assembly.GetManifestResourceNames()
            .SingleOrDefault(name => name.EndsWith(".Firmware.Blobs.u3cplus_0b13_blobs.json", StringComparison.Ordinal));
        if (resourceName is null)
            throw new InvalidOperationException("The embedded 3C+ 0B13 patch blobs are missing.");

        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName)
                           ?? throw new InvalidOperationException("The embedded 3C+ 0B13 patch blobs could not be opened.");
        using var document = JsonDocument.Parse(stream);
        var root = document.RootElement;
        if (!root.TryGetProperty("profile", out var profile) || profile.GetString() != "0b13"
            || !root.TryGetProperty("chunks", out var chunks) || chunks.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("The embedded 3C+ patch blob manifest is invalid.");

        return new PatchBlobs(
            ReadChunk(chunks, "hook_rumble", 44),
            ReadChunk(chunks, "report_map", 236),
            ReadChunk(chunks, "rumble_handler", 208),
            ReadChunk(chunks, "input_slot", 398));
    }

    private static byte[] ReadChunk(JsonElement chunks, string name, int expectedLength)
    {
        if (!chunks.TryGetProperty(name, out var chunk) || chunk.ValueKind != JsonValueKind.String)
            throw new InvalidDataException($"The embedded 3C+ patch blob '{name}' is missing.");

        var data = Convert.FromBase64String(chunk.GetString()!);
        if (data.Length != expectedLength)
            throw new InvalidDataException(
                $"The embedded 3C+ patch blob '{name}' has length {data.Length}, expected {expectedLength}.");
        return data;
    }

    private sealed record PatchBlobs(byte[] RumbleHook, byte[] ReportMap, byte[] RumbleHandler, byte[] InputSlot);
}
