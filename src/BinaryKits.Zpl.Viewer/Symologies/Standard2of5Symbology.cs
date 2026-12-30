using CodeGlyphX.Code25;

namespace BinaryKits.Zpl.Viewer.Symologies;

/// <summary>
/// Barcode of a ^BJ, which is IATA 2 of 5
/// </summary>
public static class Standard2of5Symbology
{
    /// <param name="content">digits</param>
    /// <returns>one module per narrow and several per wide element</returns>
    /// <exception cref="System.ArgumentException">The data is empty or has other characters than digits.</exception>
    public static bool[] Encode(string content)
    {
        return Iata2Of5Encoder.Encode(content).ToModules();
    }
}
