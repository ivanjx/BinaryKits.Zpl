using BinaryKits.Zpl.Label;
using BinaryKits.Zpl.Label.Elements;

using System;

namespace BinaryKits.Zpl.Viewer.CommandAnalyzers
{
    public abstract class ZplCommandAnalyzerBase : IZplCommandAnalyzer
    {
        /// <summary>
        /// Largest size of the ZPL commands in dots
        /// </summary>
        private const int maxNumber = 32000;

        public string PrinterCommandPrefix { get; private set; }

        public ZplCommandAnalyzerBase(string prefix)
        {
            this.PrinterCommandPrefix = prefix;
        }

        ///<inheritdoc/>
        public virtual bool CanAnalyze(string zplLine)
        {
            return zplLine.StartsWith(this.PrinterCommandPrefix, StringComparison.Ordinal);
        }

        ///<inheritdoc/>
        public abstract ZplElementBase Analyze(string zplCommand, VirtualPrinter virtualPrinter, IPrinterStorage printerStorage);

        protected string[] SplitCommand(string zplCommand, int dataStartIndex = 0)
        {
            string zplCommandData = zplCommand.Substring(this.PrinterCommandPrefix.Length + dataStartIndex);
            return zplCommandData.Trim().Split(',');
        }

        /// <summary>
        /// Parses a size, count or other number. Values beyond ±32000 become the nearest number in that range.
        /// </summary>
        protected static bool TryParseNumber(string value, out int number)
        {
            bool success = int.TryParse(value, out number);
            number = Math.Clamp(number, -maxNumber, maxNumber);

            return success;
        }

        /// <summary>
        /// Text of a parameter, empty when the command ends before it
        /// </summary>
        protected static string GetParameter(string[] zplDataParts, int index)
        {
            return index < zplDataParts.Length ? zplDataParts[index] : "";
        }

        /// <summary>
        /// Number of a parameter, <c>null</c> when it is omitted. Values outside the range become the nearest number in it.
        /// </summary>
        protected static int? GetNumber(string[] zplDataParts, int index, int minimum, int maximum)
        {
            return TryParseNumber(GetParameter(zplDataParts, index), out int number) ? Math.Clamp(number, minimum, maximum) : null;
        }

        protected FieldOrientation ConvertFieldOrientation(string fieldOrientation, VirtualPrinter virtualPrinter)
        {
            return fieldOrientation switch
            {
                "N" => FieldOrientation.Normal,
                "R" => FieldOrientation.Rotated90,
                "I" => FieldOrientation.Rotated180,
                "B" => FieldOrientation.Rotated270,
                _ => virtualPrinter.FieldOrientation,
            };
        }

        protected QualityLevel ConvertQualityLevel(string qualityLevel)
        {
            return qualityLevel switch
            {
                "0" => QualityLevel.ECC0,
                "50" => QualityLevel.ECC50,
                "80" => QualityLevel.ECC80,
                "100" => QualityLevel.ECC100,
                "140" => QualityLevel.ECC140,
                "200" => QualityLevel.ECC200,
                _ => QualityLevel.ECC0
            };
        }

        protected FieldJustification ConvertFieldJustification(string fieldJustification,VirtualPrinter virtualPrinter)
        {
            return fieldJustification switch
            {
                "0" => FieldJustification.Left,
                "1" => FieldJustification.Right,
                "2" => FieldJustification.Auto,
                _ => virtualPrinter.FieldJustification,
            };
        }

        protected ErrorCorrectionLevel ConvertErrorCorrectionLevel(string errorCorrection)
        {
            return errorCorrection switch
            {
                "H" => ErrorCorrectionLevel.UltraHighReliability,
                "Q" => ErrorCorrectionLevel.HighReliability,
                "M" => ErrorCorrectionLevel.Standard,
                "L" => ErrorCorrectionLevel.HighDensity,
                _ => ErrorCorrectionLevel.Standard,
            };
        }

        protected bool ConvertBoolean(string yesOrNo, string defaultValue = "N")
        {
            return (!string.IsNullOrEmpty(yesOrNo) ? yesOrNo : defaultValue) == "Y";
        }

        protected int IndexOfNthCharacter(string input, int occurranceToFind, char charToFind)
        {
            int index = -1;
            for (int i = 0; i < occurranceToFind; i++)
            {
                index = input.IndexOf(charToFind, index + 1);

                if (index == -1)
                {
                    break;
                }
            }

            return index;
        }

        protected MsiBarcodeCheckDigitMode ConvertCheckDigitSelection(string checkDigitSelection)
        {
            return checkDigitSelection switch
            {
                "A" => MsiBarcodeCheckDigitMode.None,
                "B" => MsiBarcodeCheckDigitMode.Mod1_10,
                "C" => MsiBarcodeCheckDigitMode.Mod2_10,
                "D" => MsiBarcodeCheckDigitMode.Mod_1_11_1_10,
                _ => MsiBarcodeCheckDigitMode.Mod1_10
            };
        }

        protected Code11CheckDigitCount ConvertCode11CheckDigitCount(string checkDigitCount)
        {
            return checkDigitCount switch
            {
                "Y" => Code11CheckDigitCount.One,
                _ => Code11CheckDigitCount.Two
            };
        }
    }
}
