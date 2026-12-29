using System.Buffers.Binary;
using Pad8Lab.Core.Firmware;

namespace Pad8Lab.Core.Tests;

public sealed class U3cPlusR79XboxBlePatcherTests
{
    [Fact]
    public void PatchDatBuildsExtendedXboxBleImageAndRebasesRumbleCalls()
    {
        var patchedDat = U3cPlusR79XboxBlePatcher.PatchDat(CreateStockDat());
        var image = U3cPlusR79DatCodec.Decode(patchedDat);
        var firmware = image.Firmware;

        Assert.Equal(U3cPlusR79XboxBlePatcher.OutputImageSize, firmware.Length);
        Assert.Equal((uint)U3cPlusR79XboxBlePatcher.OutputImageSize,
            BinaryPrimitives.ReadUInt32LittleEndian(image.Header.AsSpan(8)));
        U3cPlusR79DatCodec.ValidateChecksums(firmware);

        Assert.Equal(Convert.FromHexString("025e04130b0905"), firmware.AsSpan(0x330D0, 7).ToArray());
        Assert.Equal((byte)0x03, firmware[0x330FC]);
        Assert.Equal(0x3927Cu, BinaryPrimitives.ReadUInt32LittleEndian(firmware.AsSpan(0x32EE4)));
        Assert.Equal((ushort)236, BinaryPrimitives.ReadUInt16LittleEndian(firmware.AsSpan(0x3310C)));
        Assert.Equal(Convert.FromHexString("05010905a101"), firmware.AsSpan(0x3327C, 6).ToArray());
        Assert.Equal(Convert.FromHexString("c945"), firmware.AsSpan(0x0CB8A, 2).ToArray());
        Assert.Equal(Convert.FromHexString("23030402"), firmware.AsSpan(0x0CBEC, 4).ToArray());
        Assert.Equal(Convert.FromHexString("8d47"), firmware.AsSpan(0x0C750, 2).ToArray());
        Assert.Equal(Convert.FromHexString("9547aa88"), firmware.AsSpan(0x33368, 4).ToArray());
        Assert.Equal(Convert.FromHexString("b745002037480020"), firmware.AsSpan(0x03802, 8).ToArray());
        Assert.Equal((ushort)0x4645, BinaryPrimitives.ReadUInt16LittleEndian(firmware.AsSpan(0x0024AE)));
        Assert.Equal((ushort)0x4645, BinaryPrimitives.ReadUInt16LittleEndian(firmware.AsSpan(0x0024CE)));
        Assert.Equal((ushort)0x4641, BinaryPrimitives.ReadUInt16LittleEndian(firmware.AsSpan(0x00251E)));

        var hookInstruction = BinaryPrimitives.ReadUInt32LittleEndian(firmware.AsSpan(0x0C750 + 0x1A));
        Assert.Equal(0x39368, 0x12750 + 0x1A + DecodeJalImmediate(hookInstruction));
        Assert.Equal(0x151D2, ResolveAuipcJalr(firmware, 0x33368, 0x0E, 0x12));
        Assert.Equal(0x15370, ResolveAuipcJalr(firmware, 0x33368, 0xA0, 0xA4));
    }

    [Fact]
    public void PatchDatRejectsAChangedStockSignature()
    {
        var decoded = U3cPlusR79DatCodec.Decode(CreateStockDat());
        decoded.Firmware[0x330D0] ^= 1;
        var altered = U3cPlusR79DatCodec.FixChecksums(decoded.Firmware);
        var invalidDat = U3cPlusR79DatCodec.Encode(decoded.Header, altered);

        Assert.Throws<InvalidDataException>(() => U3cPlusR79XboxBlePatcher.PatchDat(invalidDat));
    }

    [Fact]
    public void PatchDatRejectsAnOccupiedExtensionTail()
    {
        var decoded = U3cPlusR79DatCodec.Decode(CreateStockDat());
        decoded.Firmware[0x33300] = 0;
        var altered = U3cPlusR79DatCodec.FixChecksums(decoded.Firmware);
        var invalidDat = U3cPlusR79DatCodec.Encode(decoded.Header, altered);

        Assert.Throws<InvalidDataException>(() => U3cPlusR79XboxBlePatcher.PatchDat(invalidDat));
    }

    [Fact]
    public void PatchDatRejectsAnUnsupportedFirmwareRevision()
    {
        var decoded = U3cPlusR79DatCodec.Decode(CreateStockDat(revision: 78));
        Assert.Throws<InvalidDataException>(() => U3cPlusR79XboxBlePatcher.PatchDat(
            U3cPlusR79DatCodec.Encode(decoded.Header, decoded.Firmware)));
    }

    [Fact]
    public void PatchDatAcceptsRevision80WhenKnownStockSignaturesMatch()
    {
        var patched = U3cPlusR79XboxBlePatcher.PatchDat(CreateStockDat(revision: 80));
        var image = U3cPlusR79DatCodec.Decode(patched);

        Assert.Equal(80u, BinaryPrimitives.ReadUInt32LittleEndian(image.Header.AsSpan(20)));
        U3cPlusR79DatCodec.ValidateChecksums(image.Firmware);
    }

    private static byte[] CreateStockDat(uint revision = 79)
    {
        var firmware = Enumerable.Repeat((byte)0xFF, 209920).ToArray();
        BinaryPrimitives.WriteUInt32LittleEndian(firmware.AsSpan(0x14), 0x33278);

        Write(firmware, 0x330D0, Convert.FromHexString("01c82d67201001"));
        firmware[0x330FC] = 0x05;
        BinaryPrimitives.WriteUInt32LittleEndian(firmware.AsSpan(0x32EE4), 0x000378A4);
        BinaryPrimitives.WriteUInt16LittleEndian(firmware.AsSpan(0x3310C), 127);
        Write(firmware, 0x318A4, Convert.FromHexString("05010905a101"));
        BinaryPrimitives.WriteUInt16LittleEndian(firmware.AsSpan(0x0024AE), 0x466D);
        BinaryPrimitives.WriteUInt16LittleEndian(firmware.AsSpan(0x0024CE), 0x466D);
        BinaryPrimitives.WriteUInt16LittleEndian(firmware.AsSpan(0x00251E), 0x467D);
        BinaryPrimitives.WriteUInt16LittleEndian(firmware.AsSpan(0x0C750), 0x4795);
        BinaryPrimitives.WriteUInt32LittleEndian(firmware.AsSpan(0x0F1D2), 0xBE019523);
        BinaryPrimitives.WriteUInt32LittleEndian(firmware.AsSpan(0x0F370), 0xCC221101);
        BinaryPrimitives.WriteUInt16LittleEndian(firmware.AsSpan(0x003802), 0x711D);
        Write(firmware, 0x0CB88, Convert.FromHexString("4146e945"));
        Write(firmware, 0x0CBEC, Convert.FromHexString("2303f402"));

        var checksummed = U3cPlusR79DatCodec.FixChecksums(firmware);
        return U3cPlusR79DatCodec.Encode(CreateHeader(revision), checksummed);
    }

    private static byte[] CreateHeader(uint revision)
    {
        var header = new byte[U3cPlusR79DatCodec.HeaderSize];
        BinaryPrimitives.WriteUInt32LittleEndian(header, 102);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(4), 0x6000);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(8), 209920);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(12), 0x2066);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(20), revision);
        return header;
    }

    private static void Write(Span<byte> destination, int offset, ReadOnlySpan<byte> data) =>
        data.CopyTo(destination[offset..]);

    private static int DecodeJalImmediate(uint instruction)
    {
        var immediate = ((instruction >> 31) & 1) << 20
                        | ((instruction >> 21) & 0x3FF) << 1
                        | ((instruction >> 20) & 1) << 11
                        | ((instruction >> 12) & 0xFF) << 12;
        return SignExtend(immediate, 21);
    }

    private static long ResolveAuipcJalr(byte[] firmware, int fileOffset, int auipcOffset, int jalrOffset)
    {
        var auipc = BinaryPrimitives.ReadUInt32LittleEndian(firmware.AsSpan(fileOffset + auipcOffset));
        var jalr = BinaryPrimitives.ReadUInt32LittleEndian(firmware.AsSpan(fileOffset + jalrOffset));
        var pc = 0x3927C + fileOffset + auipcOffset - 0x3327C;
        var high = SignExtend(auipc >> 12, 20) * 0x1000L;
        var low = SignExtend(jalr >> 20, 12);
        return pc + high + low;
    }

    private static int SignExtend(uint value, int bitCount) =>
        (int)(value << (32 - bitCount)) >> (32 - bitCount);
}
