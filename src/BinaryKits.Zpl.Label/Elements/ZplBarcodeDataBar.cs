using System.Collections.Generic;

namespace BinaryKits.Zpl.Label.Elements;

/// <summary>
/// GS1 DataBar Barcode ^BRo,t,m,s,h,n
/// </summary>
public class ZplBarcodeDataBar : ZplFieldDataElementBase
{
    public DataBarType Type { get; private set; }

    /// <summary>
    /// Module width, or null for the one of the print density
    /// </summary>
    public int? Magnification { get; private set; }
    public int SeparatorHeight { get; private set; }

    /// <summary>
    /// Height of the bars of a GS1-128, not used by the other types
    /// </summary>
    public int Height { get; private set; }

    /// <summary>
    /// Segments per row of a DataBar Expanded
    /// </summary>
    public int Segments { get; private set; }

    public ZplBarcodeDataBar(
        string content,
        int positionX,
        int positionY,
        DataBarType type = DataBarType.Omnidirectional,
        int? magnification = null,
        int separatorHeight = 1,
        int height = 25,
        int segments = 22,
        FieldOrientation fieldOrientation = FieldOrientation.Normal,
        char? hexadecimalIndicator = null,
        bool bottomToTop = false,
        bool useDefaultPosition = false)
        : base(content, positionX, positionY, fieldOrientation, hexadecimalIndicator, bottomToTop, useDefaultPosition)
    {
        Type = type;
        Magnification = magnification;
        SeparatorHeight = separatorHeight;
        Height = height;
        Segments = segments;
    }

    ///<inheritdoc/>
    public override IEnumerable<string> Render(ZplRenderOptions context)
    {
        List<string> result = [];
        result.AddRange(RenderPosition(context));
        result.Add($"^BR{RenderFieldOrientation()},{(int)Type},{RenderSize(context, Magnification)},{SeparatorHeight},{context.Scale(Height)},{Segments}");
        result.Add(RenderFieldDataSection());

        return result;
    }

    private static string RenderSize(ZplRenderOptions context, int? size)
    {
        return size.HasValue ? context.Scale(size.Value).ToString() : "";
    }
}
