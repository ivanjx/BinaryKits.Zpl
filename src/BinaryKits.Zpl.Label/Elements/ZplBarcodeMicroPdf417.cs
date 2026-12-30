using System.Collections.Generic;

namespace BinaryKits.Zpl.Label.Elements;

/// <summary>
/// MicroPDF417 Barcode ^BFo,h,m
/// </summary>
public class ZplBarcodeMicroPdf417 : ZplFieldDataElementBase
{
    /// <summary>
    /// Height of a row
    /// </summary>
    public int Height { get; private set; }
    public int ModuleWidth { get; private set; }

    /// <summary>
    /// 0 to 33: number of columns and rows
    /// </summary>
    public int Mode { get; private set; }

    public ZplBarcodeMicroPdf417(
        string content,
        int positionX,
        int positionY,
        int height = 10,
        int moduleWidth = 2,
        int mode = 0,
        FieldOrientation fieldOrientation = FieldOrientation.Normal,
        char? hexadecimalIndicator = null,
        bool bottomToTop = false,
        bool useDefaultPosition = false)
        : base(content, positionX, positionY, fieldOrientation, hexadecimalIndicator, bottomToTop, useDefaultPosition)
    {
        Height = height;
        ModuleWidth = moduleWidth;
        Mode = mode;
    }

    ///<inheritdoc/>
    public override IEnumerable<string> Render(ZplRenderOptions context)
    {
        List<string> result = [];
        result.AddRange(RenderPosition(context));
        result.Add($"^BY{ModuleWidth}");
        result.Add($"^BF{RenderFieldOrientation()},{context.Scale(Height)},{Mode}");
        result.Add(RenderFieldDataSection());

        return result;
    }
}
