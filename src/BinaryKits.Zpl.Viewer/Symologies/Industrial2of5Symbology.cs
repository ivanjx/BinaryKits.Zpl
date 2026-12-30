using CodeGlyphX.Code25;

namespace BinaryKits.Zpl.Viewer.Symologies;

public static class Industrial2of5Symbology
{
    /// <returns>one module per narrow and several per wide element</returns>
    public static bool[] Encode(string content)
    {
        // With the space after the last bar
        return [.. Industrial2Of5Encoder.Encode(content).ToModules(), false];
    }
}
