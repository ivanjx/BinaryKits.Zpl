using BinaryKits.Zpl.Label;

using CodeGlyphX;
using CodeGlyphX.DataBar;

using System;

namespace BinaryKits.Zpl.Viewer.Symologies;

/// <summary>
/// GS1 DataBar, retail and GS1 Composite barcodes of a ^BR
/// </summary>
public static class DataBarSymbology
{
    private const char ComponentSeparator = '|';

    // Heights in modules, from ISO/IEC 24724
    private const int OmnidirectionalHeight = 33;
    private const int TruncatedHeight = 13;
    private const int LimitedHeight = 10;
    private const int ExpandedHeight = 34;
    private const int StackedUpperHeight = 5;
    private const int StackedLowerHeight = 7;

    // Printers draw the retail types with a fixed height, and with these quiet zones inside of the symbol
    private const int RetailHeight = 74;
    private const int Ean8Height = 60;
    private const int RetailQuietZone = 7;
    private const int Gs1128QuietZone = 10;

    /// <summary>
    /// Magnification of a ^BR that does not have one
    /// </summary>
    public static int GetDefaultMagnification(int dpmm)
    {
        return dpmm switch
        {
            24 => 6,
            12 => 3,
            _ => 2
        };
    }

    /// <param name="content">
    /// Data of the linear barcode. All types can have a two-dimensional part after a |, which the two GS1-128 types need.
    /// GS1 data is raw, without parentheses and with FNC1 as character 29. Check digits are added to the others:
    /// up to 13 digits for types 1 to 5, 11 for UPC-A, 12 for EAN-13 and 7 for EAN-8. UPC-E has up to 7 digits, or the
    /// 10 or 11 of its UPC-A.
    /// </param>
    /// <param name="type"></param>
    /// <param name="magnification">width of a module in dots</param>
    /// <param name="separatorHeight">height of the separator rows in modules</param>
    /// <param name="height">height of the GS1-128 bars in dots, the other types have a fixed height</param>
    /// <param name="segments">segments of an Expanded symbol per row, an even number from 2 to 22</param>
    /// <exception cref="ArgumentException">The data cannot be encoded.</exception>
    public static StackedSymbol Encode(string content, DataBarType type, int magnification, int separatorHeight, int height, int segments)
    {
        ArgumentException.ThrowIfNullOrEmpty(content);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(magnification);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(separatorHeight);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);

        if (segments is < 2 or > 22 || segments % 2 != 0)
        {
            throw new ArgumentOutOfRangeException(nameof(segments));
        }

        string[] components = content.Split(ComponentSeparator);

        if (components.Length > 2)
        {
            throw new ArgumentException("The data has more than two components.", nameof(content));
        }

        string linear = NormalizeLinear(components[0], type);
        bool[][] rows;
        int[] heights;

        try
        {
            (rows, heights) = components.Length == 2
                ? EncodeComposite(linear, components[1], type, magnification, separatorHeight, height, segments)
                : EncodeLinear(linear, type, magnification, separatorHeight, segments);
        }
        catch (Exception exception) when (exception is InvalidOperationException or FormatException)
        {
            throw new ArgumentException(exception.Message, nameof(content), exception);
        }

        if (IsRetail(type))
        {
            rows = AddQuietZones(rows, RetailQuietZone);
        }
        else if (IsGs1128(type))
        {
            rows = AddQuietZones(rows, Gs1128QuietZone);
        }

        return new StackedSymbol(Array.ConvertAll(rows, row => Magnify(row, magnification)), heights);
    }

    private static (bool[][] Rows, int[] Heights) EncodeLinear(string content, DataBarType type, int magnification, int separatorHeight, int segments)
    {
        bool[][] rows = type switch
        {
            DataBarType.Omnidirectional => [DataBar14Encoder.EncodeOmnidirectional(content).ToModules()],
            DataBarType.Truncated => [DataBar14Encoder.EncodeTruncated(content).ToModules()],
            DataBarType.Stacked => DataBar14Encoder.EncodeStacked(content).ToModules(),
            DataBarType.StackedOmnidirectional => DataBar14Encoder.EncodeStackedOmnidirectional(content).ToModules(),
            DataBarType.Limited => [DataBarLimitedEncoder.Encode(content).ToModules()],
            DataBarType.Expanded when segments == 22 => [DataBarExpandedEncoder.EncodeExpanded(content).ToModules()],
            DataBarType.Expanded => DataBarExpandedEncoder.EncodeExpandedStacked(content, segments / 2).ToModules(),
            DataBarType.UpcA => [EanUpcSymbology.EncodeUpcA(content)],
            DataBarType.UpcE => [EanUpcSymbology.EncodeUpcE(content)],
            DataBarType.Ean13 => [EanUpcSymbology.EncodeEan13(content)],
            DataBarType.Ean8 => [EanUpcSymbology.EncodeEan8(content)],
            _ => throw new ArgumentException("The GS1-128 types need a two-dimensional component after a |.", nameof(content))
        };
        int[] heights = new int[rows.Length];

        for (int row = 0; row < rows.Length; row++)
        {
            heights[row] = GetLinearRowHeight(type, row, separatorHeight) * magnification;
        }

        return (rows, heights);
    }

    private static (bool[][] Rows, int[] Heights) EncodeComposite(
        string linear,
        string composite,
        DataBarType type,
        int magnification,
        int separatorHeight,
        int height,
        int segments)
    {
        ThrowIfInvalidStart(composite);
        Gs1CompositeEncodingOptions options = new()
        {
            Carrier = GetCarrier(type, segments),
            Component = type == DataBarType.Gs1128CompositeC ? Gs1CompositeComponent.CcC : Gs1CompositeComponent.CcA,
            // The component is wider than a row of two segments
            DataBarExpandedColumns = Math.Clamp(segments / 2, 2, 10)
        };
        Gs1CompositeSymbol symbol;

        try
        {
            symbol = Gs1CompositeEncoder.Encode(linear, composite, options);
        }
        catch (ArgumentException) when (options.Component == Gs1CompositeComponent.CcA)
        {
            // Not the automatic choice of the library, because it goes on to CC-C for a GS1-128
            options.Component = Gs1CompositeComponent.CcB;
            symbol = Gs1CompositeEncoder.Encode(linear, composite, options);
        }

        bool[][] rows = symbol.Modules.ToModules();
        int[] heights = new int[rows.Length];
        int componentRowHeight = type == DataBarType.Gs1128CompositeC ? 3 : 2;
        int separatorRows = IsRetail(type) ? 3 : 1;
        int linearStart = symbol.ComponentRows + separatorRows;

        for (int row = 0; row < rows.Length; row++)
        {
            if (row < symbol.ComponentRows)
            {
                heights[row] = componentRowHeight * magnification;
            }
            else if (row < linearStart)
            {
                heights[row] = (IsRetail(type) ? 2 : 1) * separatorHeight * magnification;
            }
            else if (IsGs1128(type))
            {
                heights[row] = height;
            }
            else
            {
                heights[row] = GetLinearRowHeight(type, row - linearStart, separatorHeight) * magnification;
            }
        }

        return (rows, heights);
    }

    /// <returns>height in modules</returns>
    private static int GetLinearRowHeight(DataBarType type, int row, int separatorHeight)
    {
        return type switch
        {
            DataBarType.Omnidirectional => OmnidirectionalHeight,
            DataBarType.Truncated => TruncatedHeight,
            DataBarType.Limited => LimitedHeight,
            DataBarType.Ean8 => Ean8Height,
            DataBarType.UpcA or DataBarType.UpcE or DataBarType.Ean13 => RetailHeight,
            DataBarType.Stacked => row switch
            {
                0 => StackedUpperHeight,
                1 => separatorHeight,
                _ => StackedLowerHeight
            },
            // Three separator rows between two rows
            DataBarType.StackedOmnidirectional => row % 4 == 0 ? OmnidirectionalHeight : separatorHeight,
            DataBarType.Expanded => row % 4 == 0 ? ExpandedHeight : separatorHeight,
            _ => throw new ArgumentOutOfRangeException(nameof(type))
        };
    }

    private static Gs1CompositeCarrier GetCarrier(DataBarType type, int segments)
    {
        return type switch
        {
            DataBarType.Omnidirectional => Gs1CompositeCarrier.DataBarOmnidirectional,
            DataBarType.Truncated => Gs1CompositeCarrier.DataBarTruncated,
            DataBarType.Stacked => Gs1CompositeCarrier.DataBarStacked,
            DataBarType.StackedOmnidirectional => Gs1CompositeCarrier.DataBarStackedOmnidirectional,
            DataBarType.Limited => Gs1CompositeCarrier.DataBarLimited,
            DataBarType.Expanded when segments == 22 => Gs1CompositeCarrier.DataBarExpanded,
            DataBarType.Expanded => Gs1CompositeCarrier.DataBarExpandedStacked,
            DataBarType.UpcA => Gs1CompositeCarrier.UpcA,
            DataBarType.UpcE => Gs1CompositeCarrier.UpcE,
            DataBarType.Ean13 => Gs1CompositeCarrier.Ean13,
            DataBarType.Ean8 => Gs1CompositeCarrier.Ean8,
            _ => Gs1CompositeCarrier.Gs1_128
        };
    }

    private static string NormalizeLinear(string content, DataBarType type)
    {
        switch (type)
        {
            case DataBarType.Expanded:
            case DataBarType.Gs1128CompositeAB:
            case DataBarType.Gs1128CompositeC:
                ThrowIfInvalidStart(content);
                return content;
            case DataBarType.UpcA:
                return PadDigits(content, 11);
            case DataBarType.UpcE:
                return content.Length is 10 or 11 ? CompressUpcA(PadDigits(content, 11)) : PadDigits(content, 7);
            case DataBarType.Ean13:
                return PadDigits(content, 12);
            case DataBarType.Ean8:
                return PadDigits(content, 7);
            case >= DataBarType.Omnidirectional and <= DataBarType.Limited:
                return PadDigits(content, 13);
            default:
                throw new ArgumentOutOfRangeException(nameof(type));
        }
    }

    private static string PadDigits(string content, int length)
    {
        if (content.Length == 0 || content.Length > length || content.AsSpan().ContainsAnyExceptInRange('0', '9'))
        {
            throw new ArgumentException($"The data must have 1 to {length} digits.", nameof(content));
        }

        return content.PadLeft(length, '0');
    }

    /// <param name="content">11 digits of a UPC-A</param>
    private static string CompressUpcA(string content)
    {
        // The last digit of a UPC-E says where its zeros are
        ReadOnlySpan<string> candidates =
        [
            $"{content[..3]}{content[8..11]}{content[3]}",
            $"{content[..4]}{content[9..11]}3",
            $"{content[..5]}{content[10]}4",
            $"{content[..6]}{content[10]}"
        ];

        foreach (string candidate in candidates)
        {
            if (EanUpcSymbology.ExpandUpcE(candidate) == content)
            {
                return candidate;
            }
        }

        throw new ArgumentException("The UPC-A has no UPC-E.", nameof(content));
    }

    private static void ThrowIfInvalidStart(string content)
    {
        // The library reads a parenthesis at the start as an application identifier, printers as data
        if (content.Length == 0 || content[0] is '(' or Gs1.GroupSeparator)
        {
            throw new ArgumentException("GS1 data must start with an application identifier without parentheses.", nameof(content));
        }
    }

    private static bool IsRetail(DataBarType type)
    {
        return type is >= DataBarType.UpcA and <= DataBarType.Ean8;
    }

    private static bool IsGs1128(DataBarType type)
    {
        return type is DataBarType.Gs1128CompositeAB or DataBarType.Gs1128CompositeC;
    }

    /// <summary>
    /// Adds the space that is missing beside the linear barcode, which is the last row
    /// </summary>
    private static bool[][] AddQuietZones(bool[][] rows, int quietZone)
    {
        bool[] linear = rows[^1];
        int left = Math.Max(0, quietZone - Array.IndexOf(linear, true));
        int right = Math.Max(0, quietZone - (linear.Length - 1 - Array.LastIndexOf(linear, true)));

        return Array.ConvertAll(rows, row =>
        {
            bool[] result = new bool[left + row.Length + right];
            row.CopyTo(result, left);

            return result;
        });
    }

    private static bool[] Magnify(bool[] modules, int magnification)
    {
        bool[] dots = new bool[modules.Length * magnification];

        for (int i = 0; i < modules.Length; i++)
        {
            if (modules[i])
            {
                dots.AsSpan(i * magnification, magnification).Fill(true);
            }
        }

        return dots;
    }
}
