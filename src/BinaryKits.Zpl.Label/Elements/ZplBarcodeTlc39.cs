using System.Collections.Generic;
using System.Globalization;

namespace BinaryKits.Zpl.Label.Elements;

/// <summary>
/// TLC39 Barcode ^BTo,w1,r1,h1,w2,h2. The sizes are null for the ones of the print density.
/// </summary>
public class ZplBarcodeTlc39 : ZplFieldDataElementBase
{
    /// <summary>
    /// Module width of the Code 39
    /// </summary>
    public int? ModuleWidth { get; private set; }
    public double WideBarToNarrowBarWidthRatio { get; private set; }

    /// <summary>
    /// Height of the Code 39
    /// </summary>
    public int? Height { get; private set; }
    public int? MicroPdfModuleWidth { get; private set; }
    public int? MicroPdfRowHeight { get; private set; }

    public ZplBarcodeTlc39(
        string content,
        int positionX,
        int positionY,
        int? moduleWidth = null,
        double wideBarToNarrowBarWidthRatio = 2,
        int? height = null,
        int? microPdfModuleWidth = null,
        int? microPdfRowHeight = null,
        FieldOrientation fieldOrientation = FieldOrientation.Normal,
        char? hexadecimalIndicator = null,
        bool bottomToTop = false,
        bool useDefaultPosition = false)
        : base(content, positionX, positionY, fieldOrientation, hexadecimalIndicator, bottomToTop, useDefaultPosition)
    {
        ModuleWidth = moduleWidth;
        WideBarToNarrowBarWidthRatio = wideBarToNarrowBarWidthRatio;
        Height = height;
        MicroPdfModuleWidth = microPdfModuleWidth;
        MicroPdfRowHeight = microPdfRowHeight;
    }

    ///<inheritdoc/>
    public override IEnumerable<string> Render(ZplRenderOptions context)
    {
        List<string> result = [];
        result.AddRange(RenderPosition(context));
        result.Add(string.Create(CultureInfo.InvariantCulture, $"^BT{RenderFieldOrientation()},{RenderSize(context, ModuleWidth)},{WideBarToNarrowBarWidthRatio},{RenderSize(context, Height)},{RenderSize(context, MicroPdfModuleWidth)},{RenderSize(context, MicroPdfRowHeight)}"));
        result.Add(RenderFieldDataSection());

        return result;
    }

    private static string RenderSize(ZplRenderOptions context, int? size)
    {
        return size.HasValue ? context.Scale(size.Value).ToString() : "";
    }
}
