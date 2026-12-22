using BinaryKits.Zpl.Label.Elements;

using System.Text.RegularExpressions;

namespace BinaryKits.Zpl.Viewer.CommandAnalyzers
{
    public class ImageMoveZplCommandAnalyzer : ZplCommandAnalyzerBase
    {
        // Like ^XG, but the extension is optional: ~DY can store an object without one
        private static readonly Regex commandRegex = new(@"^\^IM(\w:)?([^\s:.,][^:,]*)(?:,.*)?$", RegexOptions.Compiled);

        public ImageMoveZplCommandAnalyzer() : base("^IM") { }

        ///<inheritdoc/>
        public override ZplElementBase Analyze(string zplCommand, VirtualPrinter virtualPrinter, IPrinterStorage printerStorage)
        {
            int x = 0;
            int y = 0;
            bool bottomToTop = false;
            bool useDefaultPosition = false;

            if (virtualPrinter.NextElementPosition != null)
            {
                x = virtualPrinter.NextElementPosition.X;
                y = virtualPrinter.NextElementPosition.Y;

                bottomToTop = virtualPrinter.NextElementPosition.CalculateFromBottom;
                useDefaultPosition = virtualPrinter.NextElementPosition.UseDefaultPosition;
            }

            Match commandMatch = commandRegex.Match(zplCommand);

            if (commandMatch.Success)
            {
                char storageDevice = commandMatch.Groups[1].Success ? commandMatch.Groups[1].Value[0] : 'R';
                string objectName = commandMatch.Groups[2].Value;

                return new ZplImageMove(x, y, storageDevice, objectName, string.Empty, bottomToTop, useDefaultPosition);
            }

            return null;
        }
    }
}
