using System.Collections.Generic;

namespace BinaryKits.Zpl.Label.Elements;

/// <summary>
/// CODABLOCK Barcode ^BBo,h,s,c,r,m. The height is the one of a row in modules.
/// </summary>
public class ZplBarcodeCodablock : ZplBarcode
{
    public bool CheckDigits { get; private set; }
    public int? Columns { get; private set; }
    public int? Rows { get; private set; }
    public CodablockMode Mode { get; private set; }

    public ZplBarcodeCodablock(
        string content,
        int positionX,
        int positionY,
        int height = 8,
        int moduleWidth = 2,
        double wideBarToNarrowBarWidthRatio = 3,
        FieldOrientation fieldOrientation = FieldOrientation.Normal,
        char? hexadecimalIndicator = null,
        bool checkDigits = true,
        int? columns = null,
        int? rows = null,
        CodablockMode mode = CodablockMode.F,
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
            printInterpretationLine: false,
            printInterpretationLineAboveCode: false,
            bottomToTop,
            useDefaultPosition)
    {
        CheckDigits = checkDigits;
        Columns = columns;
        Rows = rows;
        Mode = mode;
    }

    ///<inheritdoc/>
    public override IEnumerable<string> Render(ZplRenderOptions context)
    {
        List<string> result = [];
        result.AddRange(RenderPosition(context));
        result.Add(RenderModuleWidth());
        result.Add($"^BB{RenderFieldOrientation()},{Height},{RenderBoolean(CheckDigits)},{Columns},{Rows},{Mode}");
        result.Add(RenderFieldDataSection());

        return result;
    }
}
