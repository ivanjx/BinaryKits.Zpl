using BinaryKits.Zpl.Label;

namespace BinaryKits.Zpl.Viewer.Models;

public class MicroPdf417BarcodeFieldData : FieldDataBase
{
    public FieldOrientation FieldOrientation { get; set; }
    public int Height { get; set; }
    public int Mode { get; set; }
}
