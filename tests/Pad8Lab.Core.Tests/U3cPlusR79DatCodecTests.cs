using System.Buffers.Binary;
using System.Security.Cryptography;
using Pad8Lab.Core.Firmware;

namespace Pad8Lab.Core.Tests;

public sealed class U3cPlusR79DatCodecTests
{
    [Fact]
    public void EncodeMatchesReferenceVectorAndDecodeRestoresPayload()
    {
        var header = CreateHeader(209920);
        var firmware = Enumerable.Range(0, 209920).Select(i => (byte)(i * 31 + 7)).ToArray();

        var dat = U3cPlusR79DatCodec.Encode(header, firmware);
        var image = U3cPlusR79DatCodec.Decode(dat);

        Assert.Equal("d5af117add2a429224a2693a0da350ef5699729a8b156d7bb7b3c1bea59f3ed8",
            Convert.ToHexString(SHA256.HashData(dat)).ToLowerInvariant());
        Assert.Equal(header, image.Header);
        Assert.Equal(firmware, image.Firmware);
    }

    [Fact]
    public void DecodeRejectsMismatchedPayloadLength()
    {
        var dat = U3cPlusR79DatCodec.Encode(CreateHeader(512), new byte[512]);
        BinaryPrimitives.WriteUInt32LittleEndian(dat.AsSpan(8), 1024);

        Assert.Throws<InvalidDataException>(() => U3cPlusR79DatCodec.Decode(dat));
    }

    [Fact]
    public void EncodeRejectsAdapterPackages()
    {
        var header = CreateHeader(512);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(12), 0x2069);

        Assert.Throws<InvalidDataException>(() => U3cPlusR79DatCodec.Encode(header, new byte[512]));
    }

    [Fact]
    public void FixChecksumsUpdatesBothAdditiveChecksums()
    {
        var firmware = Enumerable.Range(0, 1024).Select(i => (byte)(i * 13)).ToArray();
        BinaryPrimitives.WriteUInt32LittleEndian(firmware.AsSpan(0x14), 0x40);

        var fixedFirmware = U3cPlusR79DatCodec.FixChecksums(firmware);

        U3cPlusR79DatCodec.ValidateChecksums(fixedFirmware);
        Assert.Throws<InvalidDataException>(() => U3cPlusR79DatCodec.ValidateChecksums(firmware));
    }

    private static byte[] CreateHeader(uint payloadLength)
    {
        var header = new byte[U3cPlusR79DatCodec.HeaderSize];
        BinaryPrimitives.WriteUInt32LittleEndian(header, 102);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(4), 0x6000);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(8), payloadLength);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(12), 0x2066);
        return header;
    }
}
