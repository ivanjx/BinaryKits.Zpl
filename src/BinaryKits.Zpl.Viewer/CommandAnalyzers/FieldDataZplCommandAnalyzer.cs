using BinaryKits.Zpl.Label;
using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Viewer.Models;

using System;
using System.Text;
using System.Text.RegularExpressions;

namespace BinaryKits.Zpl.Viewer.CommandAnalyzers
{
    public class FieldDataZplCommandAnalyzer : ZplCommandAnalyzerBase
    {
        private static readonly Regex qrCodeFieldDataNormalRegex = new(@"^(?<correction>[HQML])(?<input>[AM]),(?<data>.+)$", RegexOptions.Compiled);
        private static readonly Regex qrCodeFieldDataMixedRegex = new(@"^D\d{4}[0-9A-F-a-f]{2},(?<correction>[HQML])(?<input>[AM]),(?<data>.+)$", RegexOptions.Compiled);
        private static readonly Regex qrCodeFieldDataModeRegex = new(@"^(?:[ANK]|(?:B(?<count>\d{4})))(?<data>.+)$", RegexOptions.Compiled);

        public FieldDataZplCommandAnalyzer(string prefix = "^FD") : base(prefix) { }

        ///<inheritdoc/>
        public override ZplElementBase Analyze(string zplCommand, VirtualPrinter virtualPrinter, IPrinterStorage printerStorage)
        {
            int length = Math.Min(zplCommand.Length - this.PrinterCommandPrefix.Length, virtualPrinter.Options.MaxFieldDataLength);
            string text = zplCommand.Substring(this.PrinterCommandPrefix.Length, length);

            // If field data follows a field number, a ZplRecallFieldNumber element has to be returned
            int? fieldNumber = virtualPrinter.NextFieldNumber;
            if (fieldNumber != null)
            {
                virtualPrinter.ClearNextFieldNumber(); // Prevents consumption by field separator analyzer
                return new ZplRecallFieldNumber(fieldNumber.Value, text);
            }

            int x = 0;
            int y = 0;
            char? hexadecimalIndicator = virtualPrinter.NextElementFieldHexadecimalIndicator;
            bool bottomToTop = false;
            bool useDefaultPosition = false;

            FieldJustification fieldJustification = virtualPrinter.NextElementFieldJustification;
            if (fieldJustification == FieldJustification.None)
            {
                fieldJustification = virtualPrinter.FieldJustification;
            }

            if (    virtualPrinter.NextElementPosition != null)
            {
                x = virtualPrinter.NextElementPosition.X;
                y = virtualPrinter.NextElementPosition.Y;

                bottomToTop = virtualPrinter.NextElementPosition.CalculateFromBottom;
                useDefaultPosition = virtualPrinter.NextElementPosition.UseDefaultPosition;
            }

            if (virtualPrinter.NextElementFieldData != null)
            {
                int moduleWidth = virtualPrinter.BarcodeInfo.ModuleWidth;
                double wideBarToNarrowBarWidthRatio = virtualPrinter.BarcodeInfo.WideBarToNarrowBarWidthRatio;

                if (virtualPrinter.NextElementFieldData is Code11BarcodeFieldData code11)
                {
                    return new ZplBarcode11(text, x, y, code11.Height, moduleWidth, wideBarToNarrowBarWidthRatio, code11.FieldOrientation, hexadecimalIndicator, code11.PrintInterpretationLine, code11.PrintInterpretationLineAboveCode, code11.CheckDigitCount, bottomToTop, useDefaultPosition);
                }
                else if (virtualPrinter.NextElementFieldData is Code39BarcodeFieldData code39)
                {
                    return new ZplBarcode39(text, x, y, code39.Height, moduleWidth, wideBarToNarrowBarWidthRatio, code39.FieldOrientation, hexadecimalIndicator, code39.PrintInterpretationLine, code39.PrintInterpretationLineAboveCode, code39.Mod43CheckDigit, bottomToTop, useDefaultPosition);
                }
                else if (virtualPrinter.NextElementFieldData is Code93BarcodeFieldData code93)
                {
                    return new ZplBarcode93(text, x, y, code93.Height, moduleWidth, wideBarToNarrowBarWidthRatio, code93.FieldOrientation, hexadecimalIndicator, code93.PrintInterpretationLine, code93.PrintInterpretationLineAboveCode, code93.PrintCheckDigit, bottomToTop, useDefaultPosition);
                }
                else if (virtualPrinter.NextElementFieldData is Code128BarcodeFieldData code128)
                {
                    return new ZplBarcode128(text, x, y, code128.Height, moduleWidth, wideBarToNarrowBarWidthRatio, code128.FieldOrientation, hexadecimalIndicator, code128.PrintInterpretationLine, code128.PrintInterpretationLineAboveCode, bottomToTop, useDefaultPosition, code128.Mode, code128.UccCheckDigit);
                }
                else if (virtualPrinter.NextElementFieldData is CodeEAN13BarcodeFieldData codeEAN13)
                {
                    return new ZplBarcodeEan13(text, x, y, codeEAN13.Height, moduleWidth, wideBarToNarrowBarWidthRatio, codeEAN13.FieldOrientation, hexadecimalIndicator, codeEAN13.PrintInterpretationLine, codeEAN13.PrintInterpretationLineAboveCode, bottomToTop, useDefaultPosition);
                }
                else if (virtualPrinter.NextElementFieldData is CodeEAN8BarcodeFieldData codeEAN8)
                {
                    return new ZplBarcodeEan8(text, x, y, codeEAN8.Height, moduleWidth, wideBarToNarrowBarWidthRatio, codeEAN8.FieldOrientation, hexadecimalIndicator, codeEAN8.PrintInterpretationLine, codeEAN8.PrintInterpretationLineAboveCode, bottomToTop, useDefaultPosition);
                }
                else if (virtualPrinter.NextElementFieldData is DataMatrixFieldData dataMatrixFieldData)
                {
                    return new ZplDataMatrix(text, x, y, dataMatrixFieldData.Height, dataMatrixFieldData.QualityLevel, dataMatrixFieldData.FieldOrientation, hexadecimalIndicator, bottomToTop, useDefaultPosition, dataMatrixFieldData.Columns, dataMatrixFieldData.Rows, dataMatrixFieldData.Format, dataMatrixFieldData.EscapeSequence, dataMatrixFieldData.AspectRatio);
                }
                else if (virtualPrinter.NextElementFieldData is Interleaved2of5BarcodeFieldData interleaved2of5)
                {
                    return new ZplBarcodeInterleaved2of5(text, x, y, interleaved2of5.Height, moduleWidth, wideBarToNarrowBarWidthRatio, interleaved2of5.FieldOrientation, hexadecimalIndicator, interleaved2of5.PrintInterpretationLine, interleaved2of5.PrintInterpretationLineAboveCode, mod10CheckDigit: interleaved2of5.CalculateAndPrintMod10CheckDigit, bottomToTop: bottomToTop, useDefaultPosition: useDefaultPosition);
                }
                else if (virtualPrinter.NextElementFieldData is Industrial2of5BarcodeFieldData industrial2of5)
                {
                    return new ZplBarcodeIndustrial2of5(text, x, y, industrial2of5.Height, moduleWidth, wideBarToNarrowBarWidthRatio, industrial2of5.FieldOrientation, hexadecimalIndicator, industrial2of5.PrintInterpretationLine, industrial2of5.PrintInterpretationLineAboveCode, bottomToTop: bottomToTop, useDefaultPosition: useDefaultPosition);
                }
                else if (virtualPrinter.NextElementFieldData is MaxiCodeBarcodeFieldData maxiCode)
                {
                    return new ZplMaxiCode(text, x, y, maxiCode.Mode, maxiCode.Position, maxiCode.Total, hexadecimalIndicator, bottomToTop, useDefaultPosition);
                }
                else if (virtualPrinter.NextElementFieldData is QrCodeBarcodeFieldData qrCode)
                {
                    (ErrorCorrectionLevel errorCorrection, string parsedText) = this.ParseQrCodeFieldData(qrCode, text);
                    // N.B.: always pass Field Orientation Normal to QR codes; the ZPL II standard does not allow rotation
                    return new ZplQrCode(parsedText, x, y, qrCode.Model, qrCode.MagnificationFactor, errorCorrection, qrCode.MaskValue, FieldOrientation.Normal, hexadecimalIndicator, bottomToTop, useDefaultPosition, qrCode.VerticalQuietZone);
                }
                else if (virtualPrinter.NextElementFieldData is UpcABarcodeFieldData upcA)
                {
                    return new ZplBarcodeUpcA(text, x, y, upcA.Height, moduleWidth, wideBarToNarrowBarWidthRatio, upcA.FieldOrientation, hexadecimalIndicator, upcA.PrintInterpretationLine, upcA.PrintInterpretationLineAboveCode, upcA.PrintCheckDigit, bottomToTop, useDefaultPosition);
                }
                else if (virtualPrinter.NextElementFieldData is UpcEBarcodeFieldData upcE)
                {
                    return new ZplBarcodeUpcE(text, x, y, upcE.Height, moduleWidth, wideBarToNarrowBarWidthRatio, upcE.FieldOrientation, hexadecimalIndicator, upcE.PrintInterpretationLine, upcE.PrintInterpretationLineAboveCode, upcE.PrintCheckDigit, bottomToTop, useDefaultPosition);
                }
                else if (virtualPrinter.NextElementFieldData is UpcExtensionBarcodeFieldData upcExt)
                {
                    return new ZplBarcodeUpcExtension(text, x, y, upcExt.Height, moduleWidth, wideBarToNarrowBarWidthRatio, upcExt.FieldOrientation, hexadecimalIndicator, upcExt.PrintInterpretationLine, upcExt.PrintInterpretationLineAboveCode, bottomToTop, useDefaultPosition);
                }
                else if (virtualPrinter.NextElementFieldData is PDF417FieldData pdf147)
                {
                    return new ZplPDF417(text, x, y, pdf147.Height, moduleWidth, pdf147.Columns, pdf147.Rows, pdf147.Compact, pdf147.SecurityLevel, pdf147.FieldOrientation, hexadecimalIndicator, bottomToTop, useDefaultPosition);
                }
                else if (virtualPrinter.NextElementFieldData is AztecBarcodeFieldData aztec)
                {
                    return new ZplAztecBarcode(text, x, y, aztec.MagnificationFactor, aztec.ExtendedChannel, aztec.ErrorControl, aztec.MenuSymbol, aztec.SymbolCount, aztec.IdField, aztec.FieldOrientation, hexadecimalIndicator, bottomToTop, useDefaultPosition);
                }
                else if (virtualPrinter.NextElementFieldData is AnsiCodabarFieldData codabar)
                {
                    return new ZplBarcodeAnsiCodabar(text, codabar.StartCharacter, codabar.StopCharacter, x, y, codabar.Height, moduleWidth, wideBarToNarrowBarWidthRatio, codabar.FieldOrientation, hexadecimalIndicator, codabar.PrintInterpretationLine, codabar.PrintInterpretationLineAboveCode, codabar.CheckDigit, bottomToTop, useDefaultPosition);
                }
                else if (virtualPrinter.NextElementFieldData is GraphicSymbolFieldData graphicSymbol)
                {
                    bool graphicSymbolReversePrint = virtualPrinter.NextElementFieldReverse || virtualPrinter.LabelReverse;
                    return new ZplGraphicSymbol(text, x, y, graphicSymbol.Width, graphicSymbol.Height, graphicSymbol.FieldOrientation, bottomToTop, useDefaultPosition, fieldJustification, graphicSymbolReversePrint);
                }
                else if (virtualPrinter.NextElementFieldData is CodeMsiBarcodeFieldData msi)
                {
                    return new ZplBarcodeMsi(text, x, y, msi.Height, moduleWidth, wideBarToNarrowBarWidthRatio, msi.FieldOrientation, msi.CheckDigitSelection, hexadecimalIndicator, msi.PrintInterpretationLine, msi.PrintInterpretationLineAboveCode, msi.PrintInterpretationLineWithCheckDigit, bottomToTop);
                }
                else if (virtualPrinter.NextElementFieldData is CodeLogmarsBarcodeFieldData logmars)
                {
                    return new ZplBarcodeLogmars(text, x, y, logmars.Height, moduleWidth, wideBarToNarrowBarWidthRatio, logmars.FieldOrientation, logmars.PrintInterpretationLineAboveCode, hexadecimalIndicator, bottomToTop);
                }
                else if (virtualPrinter.NextElementFieldData is Standard2of5BarcodeFieldData standard2of5)
                {
                    return new ZplBarcodeStandard2of5(text, x, y, standard2of5.Height, moduleWidth, wideBarToNarrowBarWidthRatio, standard2of5.FieldOrientation, hexadecimalIndicator, standard2of5.PrintInterpretationLine, standard2of5.PrintInterpretationLineAboveCode, bottomToTop, useDefaultPosition);
                }
                else if (virtualPrinter.NextElementFieldData is PlesseyBarcodeFieldData plessey)
                {
                    return new ZplBarcodePlessey(text, x, y, plessey.Height, moduleWidth, wideBarToNarrowBarWidthRatio, plessey.FieldOrientation, hexadecimalIndicator, plessey.PrintInterpretationLine, plessey.PrintInterpretationLineAboveCode, plessey.PrintCheckDigit, bottomToTop, useDefaultPosition);
                }
                else if (virtualPrinter.NextElementFieldData is PostalBarcodeFieldData postal)
                {
                    return new ZplBarcodePostal(text, x, y, postal.Height, moduleWidth, wideBarToNarrowBarWidthRatio, postal.FieldOrientation, hexadecimalIndicator, postal.PrintInterpretationLine, postal.PrintInterpretationLineAboveCode, postal.Type, bottomToTop, useDefaultPosition);
                }
                else if (virtualPrinter.NextElementFieldData is DataBarBarcodeFieldData dataBar)
                {
                    return new ZplBarcodeDataBar(text, x, y, dataBar.Type, dataBar.Magnification, dataBar.SeparatorHeight, dataBar.Height, dataBar.Segments, dataBar.FieldOrientation, hexadecimalIndicator, bottomToTop, useDefaultPosition);
                }
                else if (virtualPrinter.NextElementFieldData is MicroPdf417BarcodeFieldData microPdf417)
                {
                    return new ZplBarcodeMicroPdf417(text, x, y, microPdf417.Height, moduleWidth, microPdf417.Mode, microPdf417.FieldOrientation, hexadecimalIndicator, bottomToTop, useDefaultPosition);
                }
                else if (virtualPrinter.NextElementFieldData is CodablockBarcodeFieldData codablock)
                {
                    return new ZplBarcodeCodablock(text, x, y, codablock.Height, moduleWidth, wideBarToNarrowBarWidthRatio, codablock.FieldOrientation, hexadecimalIndicator, codablock.CheckDigits, codablock.Columns, codablock.Rows, codablock.Mode, bottomToTop, useDefaultPosition);
                }
                else if (virtualPrinter.NextElementFieldData is Code49BarcodeFieldData code49)
                {
                    return new ZplBarcode49(text, x, y, code49.Height, moduleWidth, wideBarToNarrowBarWidthRatio, code49.FieldOrientation, hexadecimalIndicator, code49.PrintInterpretationLine, code49.PrintInterpretationLineAboveCode, code49.Mode, bottomToTop, useDefaultPosition);
                }
                else if (virtualPrinter.NextElementFieldData is Tlc39BarcodeFieldData tlc39)
                {
                    return new ZplBarcodeTlc39(text, x, y, tlc39.ModuleWidth, tlc39.WideBarToNarrowBarWidthRatio, tlc39.Height, tlc39.MicroPdfModuleWidth, tlc39.MicroPdfRowHeight, tlc39.FieldOrientation, hexadecimalIndicator, bottomToTop, useDefaultPosition);
                }
            }

            ZplFont font = this.GetFontFromVirtualPrinter(virtualPrinter);
            if (virtualPrinter.NextFont != null)
            {
                font = this.GetNextFontFromVirtualPrinter(virtualPrinter);
            }

            bool reversePrint = virtualPrinter.NextElementFieldReverse || virtualPrinter.LabelReverse;

            if (virtualPrinter.NextElementFieldBlock != null)
            {
                int width = virtualPrinter.NextElementFieldBlock.WidthOfTextBlockLine;
                int maxLineCount = virtualPrinter.NextElementFieldBlock.MaximumNumberOfLinesInTextBlock;
                TextJustification textJustification = virtualPrinter.NextElementFieldBlock.TextJustification;
                int lineSpace = virtualPrinter.NextElementFieldBlock.AddOrDeleteSpaceBetweenLines;
                int hangingIndent = virtualPrinter.NextElementFieldBlock.HangingIndentOfTheSecondAndRemainingLines;

                return new ZplFieldBlock(text, x, y, width, font, maxLineCount, lineSpace, textJustification, hangingIndent, hexadecimalIndicator: hexadecimalIndicator, reversePrint: reversePrint, bottomToTop: bottomToTop, useDefaultPosition: useDefaultPosition);
            }

            if (virtualPrinter.NextElementTextBlock != null)
            {
                int width = virtualPrinter.NextElementTextBlock.Width;
                int height = virtualPrinter.NextElementTextBlock.Height;

                return new ZplTextBlock(text, x, y, width, height, font, hexadecimalIndicator: hexadecimalIndicator, reversePrint: reversePrint, bottomToTop: bottomToTop, useDefaultPosition: useDefaultPosition, fieldJustification: fieldJustification);
            }

            return new ZplTextField(text, x, y, font, hexadecimalIndicator: hexadecimalIndicator, reversePrint: reversePrint, bottomToTop: bottomToTop, fieldJustification: fieldJustification, useDefaultPosition: useDefaultPosition, fieldDirection: virtualPrinter.NextElementFieldDirection, characterGap: virtualPrinter.NextElementCharacterGap);
        }

        private (ErrorCorrectionLevel, string) ParseQrCodeFieldData(QrCodeBarcodeFieldData qrCode, string text)
        {
            ErrorCorrectionLevel errorCorrection = qrCode.ErrorCorrection;
            string parsedText = text;

            Match normalMatch = qrCodeFieldDataNormalRegex.Match(text);
            if (normalMatch.Success)
            {
                errorCorrection = this.ConvertErrorCorrectionLevel(normalMatch.Groups["correction"].Value);
                string input = normalMatch.Groups["input"].Value;
                string fullData = normalMatch.Groups["data"].Value;
                if (input == "A")
                {
                    parsedText = fullData;
                }
                else if (input == "M")
                {
                    Match modeMatch = qrCodeFieldDataModeRegex.Match(fullData);
                    if (modeMatch.Success)
                    {
                        if (modeMatch.Groups["count"].Success)
                        {
                            int count = Math.Min(int.Parse(modeMatch.Groups["count"].Value), fullData.Length);
                            parsedText = modeMatch.Groups["data"].Value.Substring(0, count);
                        }
                        else
                        {
                            parsedText = modeMatch.Groups["data"].Value;
                        }
                    }
                    else
                    {
                        parsedText = fullData;
                    }
                }
            }
            else
            {
                Match mixedMatch = qrCodeFieldDataMixedRegex.Match(text);
                if (mixedMatch.Success)
                {
                    errorCorrection = this.ConvertErrorCorrectionLevel(mixedMatch.Groups["correction"].Value);
                    string input = mixedMatch.Groups["input"].Value;
                    string fullData = mixedMatch.Groups["data"].Value;
                    if (input == "A")
                    {
                        string[] dataParts = fullData.Split(',');
                        parsedText = string.Join("", dataParts);
                    }
                    else if (input == "M")
                    {
                        parsedText = ParseQrCodeMixedData(fullData);
                    }
                }

            }

            return (errorCorrection, parsedText);
        }

        /// <summary>
        /// Joins data parts that each have their own character mode. A part ends at the next comma, or after its number
        /// of characters for <c>Bnnnn</c>.
        /// </summary>
        private static string ParseQrCodeMixedData(string data)
        {
            StringBuilder builder = new(data.Length);
            int position = 0;

            while (position < data.Length)
            {
                int byteData = position + 5;

                if (data[position] == 'B' && byteData < data.Length && IsNumber(data.AsSpan(position + 1, 4)))
                {
                    int count = Math.Min(int.Parse(data.AsSpan(position + 1, 4)), data.Length - byteData);
                    builder.Append(data, byteData, count);
                    position = byteData + count;
                    continue;
                }

                if (data[position] is 'A' or 'N' or 'K' && position + 1 < data.Length)
                {
                    position++;
                }

                int end = data.IndexOf(',', position);
                if (end < 0)
                {
                    end = data.Length;
                }

                builder.Append(data, position, end - position);
                position = end + 1;
            }

            return builder.ToString();
        }

        private static bool IsNumber(ReadOnlySpan<char> text)
        {
            foreach (char c in text)
            {
                if (!char.IsDigit(c))
                {
                    return false;
                }
            }

            return true;
        }

        private ZplFont GetFontFromVirtualPrinter(VirtualPrinter virtualPrinter)
        {
            int fontWidth = virtualPrinter.FontWidth;
            int fontHeight = virtualPrinter.FontHeight;
            string fontName = virtualPrinter.FontName;
            FieldOrientation fieldOrientation = virtualPrinter.FieldOrientation;

            return new ZplFont(fontWidth, fontHeight, fontName, fieldOrientation, virtualPrinter.FontFileName);
        }

        private ZplFont GetNextFontFromVirtualPrinter(VirtualPrinter virtualPrinter)
        {
            int fontWidth = virtualPrinter.NextFont.FontWidth;
            int fontHeight = virtualPrinter.NextFont.FontHeight;
            string fontName = virtualPrinter.NextFont.FontName;
            FieldOrientation fieldOrientation = virtualPrinter.NextFont.FieldOrientation;

            return new ZplFont(fontWidth, fontHeight, fontName, fieldOrientation, virtualPrinter.NextFont.FontFileName);
        }
    }
}
