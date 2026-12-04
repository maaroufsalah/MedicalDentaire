using System.Buffers.Binary;

namespace MedicalDentaire.Application.Files;

/// <summary>
/// Removes embedded metadata (EXIF with GPS position and camera serial, XMP, IPTC, text comments) from uploaded images
/// without decoding them: the pixels are untouched and no imaging library is needed. Unknown or damaged structures are
/// returned as they came rather than risking a broken image.
/// </summary>
public static class MetadataStripper
{
    public static byte[] Strip(FileKind kind, byte[] bytes) => kind switch
    {
        FileKind.Jpeg => Jpeg(bytes),
        FileKind.Png => Png(bytes),
        FileKind.Webp => Webp(bytes),
        _ => bytes,
    };

    /// <summary>Drops APP1 (EXIF/XMP), APP3–APP13 (IPTC…), APP15 and COM segments; keeps JFIF, ICC colour profile (APP2) and Adobe (APP14).</summary>
    private static byte[] Jpeg(byte[] b)
    {
        using var output = new MemoryStream(b.Length);
        output.Write(b, 0, 2);
        var i = 2;
        while (i + 4 <= b.Length)
        {
            if (b[i] != 0xFF) return b;
            var marker = b[i + 1];
            if (marker == 0xFF) { i++; continue; }
            // Start of scan: the compressed image follows until the end, copy it untouched.
            if (marker == 0xDA)
            {
                output.Write(b, i, b.Length - i);
                return output.ToArray();
            }

            var length = BinaryPrimitives.ReadUInt16BigEndian(b.AsSpan(i + 2, 2));
            if (length < 2 || i + 2 + length > b.Length) return b;
            var drop = marker == 0xE1 || (marker >= 0xE3 && marker <= 0xED) || marker == 0xEF || marker == 0xFE;
            if (!drop) output.Write(b, i, 2 + length);
            i += 2 + length;
        }

        return b;
    }

    private static readonly HashSet<string> PngDropped = ["tEXt", "zTXt", "iTXt", "eXIf", "tIME"];

    private static byte[] Png(byte[] b)
    {
        using var output = new MemoryStream(b.Length);
        output.Write(b, 0, 8);
        var i = 8;
        while (i + 12 <= b.Length)
        {
            var length = BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(i, 4));
            if (length > int.MaxValue || i + 12 + (long)length > b.Length) return b;
            var type = System.Text.Encoding.ASCII.GetString(b, i + 4, 4);
            var total = 12 + (int)length;
            if (!PngDropped.Contains(type)) output.Write(b, i, total);
            i += total;
            if (type == "IEND") return output.ToArray();
        }

        return b;
    }

    /// <summary>Drops the EXIF and XMP chunks of an extended WebP and clears their flags in the VP8X header.</summary>
    private static byte[] Webp(byte[] b)
    {
        using var output = new MemoryStream(b.Length);
        output.Write(b, 0, 12);
        var i = 12;
        var vp8xAt = -1;
        while (i + 8 <= b.Length)
        {
            var fourCc = System.Text.Encoding.ASCII.GetString(b, i, 4);
            var size = BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(i + 4, 4));
            var total = 8 + (long)size + (size & 1);
            if (i + total > b.Length) return b;
            if (fourCc is "EXIF" or "XMP ")
            {
                i += (int)total;
                continue;
            }

            if (fourCc == "VP8X") vp8xAt = (int)output.Position;
            output.Write(b, i, (int)total);
            i += (int)total;
        }

        var result = output.ToArray();
        if (vp8xAt >= 0) result[vp8xAt + 8] &= unchecked((byte)~(0x08 | 0x04));
        BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(4, 4), (uint)(result.Length - 8));
        return result;
    }
}
