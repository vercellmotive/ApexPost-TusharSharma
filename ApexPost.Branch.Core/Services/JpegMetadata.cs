using System.Buffers.Binary;

namespace ApexPost.Branch.Services;

/// <summary>
/// Takes the metadata out of a JPEG without writing the picture again, so it loses no quality and cannot grow: where and when
/// the photo was made, the device, a preview, comments, and whatever a phone puts after the end of the picture.
/// </summary>
public static class JpegMetadata
{
    private const byte StartOfPicture = 0xD8;
    private const byte EndOfPicture = 0xD9;
    private const byte StartOfScan = 0xDA;
    private const byte Comment = 0xFE;

    /// <summary>The same picture without metadata, or null when these bytes are not a whole JPEG.</summary>
    public static byte[]? Remove(ReadOnlySpan<byte> jpeg)
    {
        if (jpeg.Length < 4 || jpeg[0] != 0xFF || jpeg[1] != StartOfPicture)
        {
            return null;
        }

        using var kept = new MemoryStream(jpeg.Length);
        kept.Write(jpeg[..2]);
        var position = 2;
        while (position + 1 < jpeg.Length && jpeg[position] == 0xFF)
        {
            var marker = jpeg[position + 1];
            if (marker == 0xFF)
            {
                position++; // A marker may have more than one FF before it.
                continue;
            }

            if (marker == EndOfPicture)
            {
                kept.Write(jpeg.Slice(position, 2));
                return kept.ToArray();
            }

            // Every other part says how long it is, and the two bytes of the length count too.
            var end = position + 4 > jpeg.Length ? int.MaxValue : position + 2 + BinaryPrimitives.ReadUInt16BigEndian(jpeg[(position + 2)..]);
            if (end > jpeg.Length || end < position + 4)
            {
                return null;
            }

            if (IsPicture(marker, jpeg[(position + 4)..end]))
            {
                kept.Write(jpeg[position..end]);
            }

            position = end;
            if (marker == StartOfScan)
            {
                end = EndOfScan(jpeg, position);
                kept.Write(jpeg[position..end]);
                position = end;
            }
        }

        return null;
    }

    /// <summary>The application parts (E0 to EF) hold the metadata, except three that a viewer needs for size and colour.</summary>
    private static bool IsPicture(byte marker, ReadOnlySpan<byte> content) => marker switch
    {
        0xE0 => true,
        0xE2 => content.StartsWith("ICC_PROFILE"u8),
        0xEE => content.StartsWith("Adobe"u8),
        >= 0xE1 and <= 0xEF or Comment => false,
        _ => true,
    };

    /// <summary>The pixels run until an FF that is followed by neither 00 (a plain FF) nor D0 to D7 (a restart).</summary>
    private static int EndOfScan(ReadOnlySpan<byte> jpeg, int position)
    {
        while (position + 1 < jpeg.Length && (jpeg[position] != 0xFF || jpeg[position + 1] is 0x00 or (>= 0xD0 and <= 0xD7)))
        {
            position++;
        }

        return position;
    }
}
