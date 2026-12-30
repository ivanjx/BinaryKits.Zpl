using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Viewer.CommandAnalyzers;
using BinaryKits.Zpl.Viewer.Models;

using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text;

namespace BinaryKits.Zpl.Viewer
{
    public class ZplAnalyzer : IZplAnalyzer
    {
        private static readonly SearchValues<char> verticalWhitespace = SearchValues.Create("\n\v\f\r");

        /// <summary>
        /// The array of <see cref="IZplCommandAnalyzer"/> to analyze ZPL text
        /// </summary>
        public static IZplCommandAnalyzer[] Analyzers { get; } = [
            new FieldDataZplCommandAnalyzer(),
            new AztecBarcodeZplCommandAnalyzer(),
            new AztecBarcodeAltZplCommandAnalyzer(),
            new BarCodeFieldDefaultZplCommandAnalyzer(),
            new ChangeAlphanumericDefaultFontZplCommandAnalyzer(),
            new ChangeInternationalFontCommandAnalyzer(),
            new FontIdentifierZplCommandAnalyzer(),
            new Code11BarcodeZplCommandAnalyzer(),
            new Code39BarcodeZplCommandAnalyzer(),
            new Code93BarcodeZplCommandAnalyzer(),
            new Code128BarcodeZplCommandAnalyzer(),
            new CodeEAN13BarcodeZplCommandAnalyzer(),
            new CodeEAN8BarcodeZplCommandAnalyzer(),
            new CommentZplCommandAnalyzer(),
            new DataMatrixZplCommandAnalyzer(),
            new DownloadBitmapFontZplCommandAnalyzer(),
            new DownloadFormatCommandAnalyzer(),
            new DownloadGraphicsZplCommandAnalyzer(),
            new DownloadObjectsZplCommandAnaylzer(),
            new DownloadUnboundedFontZplCommandAnalyzer("~DU"),
            new DownloadUnboundedFontZplCommandAnalyzer("~DT"),
            new FieldBlockZplCommandAnalyzer(),
            new FieldHexadecimalZplCommandAnalyzer(),
            new FieldOrientationZplCommandAnalyzer(),
            new FieldNumberCommandAnalyzer(),
            new FieldParameterZplCommandAnalyzer(),
            new FieldVariableZplCommandAnalyzer(),
            new FieldReversePrintZplCommandAnalyzer(),
            new LabelReversePrintZplCommandAnalyzer(),
            new FieldSeparatorZplCommandAnalyzer(),
            new FieldTypesetZplCommandAnalyzer(),
            new FontLinkZplCommandAnalyzer(),
            new FieldOriginZplCommandAnalzer(),
            new TextBlockZplCommandAnalyzer(),
            new GraphicBoxZplCommandAnalyzer(),
            new GraphicCircleZplCommandAnalyzer(),
            new GraphicDiagonalLineZplCommandAnalyzer(),
            new GraphicEllipseZplCommandAnalyzer(),
            new GraphicFieldZplCommandAnalyzer(),
            new GraphicSymbolZplCommandAnalyzer(),
            new Interleaved2of5BarcodeZplCommandAnalyzer(),
            new Industrial2of5BarcodeZplCommandAnalyzer(),
            new ImageMoveZplCommandAnalyzer(),
            new LabelHomeZplCommandAnalyzer(),
            new MaxiCodeBarcodeZplCommandAnalyzer(),
            new QrCodeBarcodeZplCommandAnalyzer(),
            new UpcABarcodeZplCommandAnalyzer(),
            new UpcEBarcodeZplCommandAnalyzer(),
            new UpcExtensionBarcodeZplCommandAnalyzer(),
            new PDF417ZplCommandAnalyzer(),
            new RecallFormatCommandAnalyzer(),
            new RecallGraphicZplCommandAnalyzer(),
            new ScalableBitmappedFontZplCommandAnalyzer(),
            new FontByNameZplCommandAnalyzer(),
            new AnsiCodabarBarcodeZplCommandAnalyzer(),
            new MsiBarcodeZplCommandAnalyzer(),
            new LogmarsZplCommandAnalyzer(),
            new Standard2of5BarcodeZplCommandAnalyzer(),
            new PlesseyBarcodeZplCommandAnalyzer(),
            new PostalBarcodeZplCommandAnalyzer(),
            new PlanetBarcodeZplCommandAnalyzer(),
            new DataBarBarcodeZplCommandAnalyzer(),
            new MicroPdf417BarcodeZplCommandAnalyzer(),
            new CodablockBarcodeZplCommandAnalyzer(),
            new Code49BarcodeZplCommandAnalyzer(),
            new Tlc39BarcodeZplCommandAnalyzer(),
        ];

        private readonly VirtualPrinter virtualPrinter;
        private readonly IPrinterStorage printerStorage;
        private readonly IFormatMerger formatMerger;
        private const string labelStartCommand = "^XA";
        private const string labelEndCommand = "^XZ";

        /// <param name="printerStorage"></param>
        /// <param name="formatMerger">default: a <see cref="FormatMerger"/> with the limit of the options</param>
        /// <param name="options">Limits for the data, <c>null</c> for the defaults</param>
        public ZplAnalyzer(IPrinterStorage printerStorage, IFormatMerger formatMerger = null, ZplAnalyzerOptions options = null)
        {
            options ??= new ZplAnalyzerOptions();

            this.printerStorage = printerStorage;
            this.formatMerger = formatMerger ?? new FormatMerger(options.MaxElements);
            this.virtualPrinter = new VirtualPrinter(options);
        }

        public AnalyzeInfo Analyze(string zplData)
        {
            List<string> zplCommands = SplitZplCommands(zplData, this.virtualPrinter.Options.MaxCommands);
            List<string> unknownCommands = [];
            List<string> errors = [];

            List<LabelInfo> labelInfos = [];

            List<ZplElementBase> elements = [];
            this.virtualPrinter.ResetDecodedBytes();

            foreach (string currentCommand in zplCommands)
            {
                this.virtualPrinter.Options.CancellationToken.ThrowIfCancellationRequested();

                ReadOnlySpan<char> trimmedCommand = currentCommand.AsSpan().Trim();

                if (trimmedCommand.Equals(labelStartCommand, StringComparison.OrdinalIgnoreCase))
                {
                    elements.Clear();
                    this.virtualPrinter.ClearNextDownloadFormatName();
                    this.virtualPrinter.ClearFontByNameFileName();
                    continue;
                }

                if (trimmedCommand.Equals(labelEndCommand, StringComparison.OrdinalIgnoreCase))
                {
                    labelInfos.Add(new LabelInfo
                    {
                        DownloadFormatName = this.virtualPrinter.NextDownloadFormatName,
                        ZplElements = elements.ToArray()
                    });
                    continue;
                }

                bool isKnown = false;

                try
                {
                    foreach (IZplCommandAnalyzer analyzer in Analyzers)
                    {
                        if (!analyzer.CanAnalyze(currentCommand))
                        {
                            continue;
                        }

                        isKnown = true;
                        ZplElementBase element = analyzer.Analyze(currentCommand, this.virtualPrinter, this.printerStorage);

                        if (element != null)
                        {
                            elements.Add(element);
                        }
                    }

                    if (!isKnown)
                    {
                        unknownCommands.Add(currentCommand);
                    }
                }
                catch (Exception exception)
                {
                    errors.Add($"Cannot analyze command {currentCommand} {exception}");
                }
            }

            labelInfos = this.formatMerger.MergeFormats(labelInfos);

            AnalyzeInfo analyzeInfo = new()
            {
                LabelInfos = labelInfos.ToArray(),
                UnknownCommands = unknownCommands.ToArray(),
                Errors = errors.ToArray()
            };

            return analyzeInfo;
        }

        private static List<string> SplitZplCommands(string zplData, int maxCommands)
        {
            if (string.IsNullOrWhiteSpace(zplData))
            {
                return [];
            }

            string cleanZpl = RemoveVerticalWhitespace(zplData);
            char caret = '^';
            char tilde = '~';
            List<string> results = [];

            // Start of the current command and the first character that was not searched for a prefix
            int start = 0;
            int position = 0;

            while (true)
            {
                // exactly one character, which may be a prefix itself; the next command can follow without the old prefix
                int parameter = start + 3;
                if (parameter < cleanZpl.Length
                    && IsPrefixChangeCommand(cleanZpl.AsSpan(start, 3), caret, tilde)
                    && cleanZpl.AsSpan(start + 1, 2).IndexOfAny(caret, tilde) < 0)
                {
                    if (char.ToUpperInvariant(cleanZpl[start + 2]) == 'C')
                    {
                        caret = cleanZpl[parameter];
                    }
                    else
                    {
                        tilde = cleanZpl[parameter];
                    }

                    start = parameter + 1;
                    position = start;
                    continue;
                }

                int prefix = cleanZpl.AsSpan(position).IndexOfAny(caret, tilde);
                if (prefix < 0)
                {
                    break;
                }

                prefix += position;
                position = prefix + 1;

                bool isDataMatrixEscapeCharacter = cleanZpl[prefix] == tilde && IsDataMatrixCommand(cleanZpl.AsSpan(start, prefix - start), caret);
                if (!isDataMatrixEscapeCharacter)
                {
                    AddCommand(results, cleanZpl.AsSpan(start, prefix - start), caret, tilde);
                    start = prefix;

                    if (results.Count > maxCommands)
                    {
                        throw new InvalidOperationException($"The ZPL has more than {maxCommands} commands");
                    }
                }
            }

            if (start < cleanZpl.Length)
            {
                results.Add(PatchCommand(cleanZpl.AsSpan(start), caret, tilde));
            }

            return results;
        }

        private static string RemoveVerticalWhitespace(string zplData)
        {
            int index = zplData.AsSpan().IndexOfAny(verticalWhitespace);
            if (index < 0)
            {
                return zplData;
            }

            StringBuilder builder = new(zplData.Length);
            ReadOnlySpan<char> remaining = zplData;

            while (index >= 0)
            {
                builder.Append(remaining.Slice(0, index));
                remaining = remaining.Slice(index + 1);
                index = remaining.IndexOfAny(verticalWhitespace);
            }

            return builder.Append(remaining).ToString();
        }

        private static void AddCommand(List<string> results, ReadOnlySpan<char> command, char caret, char tilde)
        {
            // all commands have at least 3 chars, even ^A because of required font parameter
            if (command.Length > 2)
            {
                results.Add(PatchCommand(command, caret, tilde));
                return;
            }

            // likely invalid command; multiple ^ or ~ in a row are reported one by one
            command = command.Trim();
            if (command.Length > 0)
            {
                results.Add(command.ToString());
            }
        }

        /// <summary>
        /// Whether the text is a complete ^CC or ^CT (or ~ form) without its parameter.
        /// </summary>
        private static bool IsPrefixChangeCommand(ReadOnlySpan<char> text, char caret, char tilde)
        {
            return text.Length == 3
                && (text[0] == caret || text[0] == tilde)
                && char.ToUpperInvariant(text[1]) == 'C'
                && char.ToUpperInvariant(text[2]) is 'C' or 'T';
        }

        private static bool IsDataMatrixCommand(ReadOnlySpan<char> text, char caret)
        {
            return text.Length >= 3
                && (text[0] == '^' || text[0] == caret)
                && char.ToUpperInvariant(text[1]) == 'B'
                && char.ToUpperInvariant(text[2]) == 'X';
        }

        /// <summary>
        /// Command with its default prefix
        /// </summary>
        private static string PatchCommand(ReadOnlySpan<char> command, char caret, char tilde)
        {
            if (caret != '^' && command[0] == caret)
            {
                return string.Concat("^", command.Slice(1));
            }

            if (tilde != '~' && command[0] == tilde)
            {
                return string.Concat("~", command.Slice(1));
            }

            return command.ToString();
        }
    }
}
