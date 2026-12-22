using BinaryKits.Zpl.Label.Elements;

using System;
using System.Globalization;

namespace BinaryKits.Zpl.Viewer.CommandAnalyzers
{
    /// <summary>
    /// ~DG: download graphic, <c>~DGd:o.x,t,w,data</c>. Commands without an extension, a size or data are ignored.
    /// </summary>
    public class DownloadGraphicsZplCommandAnalyzer : ZplCommandAnalyzerBase
    {
        public DownloadGraphicsZplCommandAnalyzer() : base("~DG") { }

        ///<inheritdoc/>
        public override ZplElementBase Analyze(string zplCommand, VirtualPrinter virtualPrinter, IPrinterStorage printerStorage)
        {
            ReadOnlySpan<char> parameters = zplCommand.AsSpan(this.PrinterCommandPrefix.Length);
            char storageDevice = 'R';

            if (parameters.Length > 1 && parameters[1] == ':' && (char.IsLetterOrDigit(parameters[0]) || parameters[0] == '_'))
            {
                storageDevice = parameters[0];
                parameters = parameters.Slice(2);
            }

            // The extension has at least one character
            int extension = parameters.IndexOf('.') + 1;
            if (extension == 0 || extension >= parameters.Length)
            {
                return null;
            }

            int nameLength = parameters.Slice(extension + 1).IndexOf(',') + extension + 1;
            if (nameLength == extension)
            {
                return null;
            }

            string imageName = parameters.Slice(0, nameLength).ToString();
            parameters = parameters.Slice(nameLength + 1);

            if (!TryReadNumber(ref parameters, out _)
                || !TryReadNumber(ref parameters, out int bytesPerRow)
                || parameters.IsEmpty)
            {
                return null;
            }

            if (virtualPrinter.TryDecodeGraphic(parameters.ToString(), bytesPerRow, out byte[] rawData))
            {
                printerStorage.AddGraphic(storageDevice, imageName, new ZplGraphic(rawData, bytesPerRow));
            }

            return null;
        }

        private static bool TryReadNumber(ref ReadOnlySpan<char> parameters, out int number)
        {
            int comma = parameters.IndexOf(',');
            if (comma < 0 || !int.TryParse(parameters.Slice(0, comma), NumberStyles.None, CultureInfo.InvariantCulture, out number))
            {
                number = 0;
                return false;
            }

            parameters = parameters.Slice(comma + 1);
            return true;
        }
    }
}
