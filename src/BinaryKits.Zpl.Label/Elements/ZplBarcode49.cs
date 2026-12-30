using System.Collections.Generic;

namespace BinaryKits.Zpl.Label.Elements;

/// <summary>
/// Code 49 Barcode ^B4o,h,f,m. The height is the one of a row in modules.
/// </summary>
public class ZplBarcode49 : ZplBarcode
{
    /// <summary>
    /// Starting mode 0 to 5, or null for the automatic mode
    /// </summary>
    public int? Mode { get; private set; }

    public ZplBarcode49(
        string content,
        int positionX,
        int positionY,
        int height = 8,
        int moduleWidth = 2,
        double wideBarToNarrowBarWidthRatio = 3,
        FieldOrientation fieldOrientation = FieldOrientation.Normal,
        char? hexadecimalIndicator = null,
        bool printInterpretationLine = false,
        bool printInterpretationLineAboveCode = false,
        int? mode = null,
        bool bottomToTop = false,
        bool useDefaultPosition = false) :
        base(
            content,
            positionX,
            positionY,
            height,
            moduleWidth,
            wideBarToNarrowBarWidthRatio,
            fieldOrientation,
            hexadecimalIndicator,
            printInterpretationLine,
            printInterpretationLineAboveCode,
            bottomToTop,
            useDefaultPosition)
    {
        Mode = mode;
    }

    ///<inheritdoc/>
    public override IEnumerable<string> Render(ZplRenderOptions context)
    {
        List<string> result = [];
        result.AddRange(RenderPosition(context));
        result.Add(RenderModuleWidth());
        result.Add($"^B4{RenderFieldOrientation()},{Height},{RenderInterpretationLine()},{Mode?.ToString() ?? "A"}");
        result.Add(RenderFieldDataSection());

        return result;
    }

    private string RenderInterpretationLine()
    {
        if (!PrintInterpretationLine)
        {
            return "N";
        }

        return PrintInterpretationLineAboveCode ? "A" : "B";
    }
}
