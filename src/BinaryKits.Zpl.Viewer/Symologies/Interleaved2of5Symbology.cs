using CodeGlyphX.Itf;

namespace BinaryKits.Zpl.Viewer.Symologies;

public static class Interleaved2of5Symbology
{
    /// <param name="content">even number of digits</param>
    /// <returns>one module per narrow and several per wide element</returns>
    public static bool[] Encode(string content)
    {
        return ItfEncoder.Encode(content).ToModules();
    }
}
