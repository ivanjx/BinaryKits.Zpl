using BinaryKits.Zpl.Label;
using BinaryKits.Zpl.Viewer.Helpers;
using BinaryKits.Zpl.Viewer.Models;

using System;
using System.Collections.Generic;

namespace BinaryKits.Zpl.Viewer
{
    public class VirtualPrinter
    {
        private static readonly LabelPosition defaultPosition = new(0, 0, false, false);

        public ZplAnalyzerOptions Options { get; }

        /// <summary>
        /// What is left of <see cref="ZplAnalyzerOptions.MaxDecodedBytes"/>
        /// </summary>
        internal int RemainingDecodedBytes { get; private set; }

        public LabelHome LabelHomePosition { get; private set; }
        public LabelPosition NextElementPosition { get; private set; }
        public FieldDataBase NextElementFieldData { get; private set; }
        public FieldBlock NextElementFieldBlock { get; private set; }
        public TextBlock NextElementTextBlock { get; private set; }
        public FieldOrientation FieldOrientation { get; private set; } = FieldOrientation.Normal;
        public FieldJustification FieldJustification { get; private set; } = FieldJustification.None;
        public int FontWidth { get; private set; }
        public int FontHeight { get; private set; }
        public string FontName { get; private set; } = "A";

        /// <summary>
        /// Normalized <c>D:NAME.EXT</c> of the default font when ^CF selected a ^CW alias, <c>null</c> otherwise
        /// </summary>
        public string FontFileName { get; private set; }

        /// <summary>
        /// Last ^A@ font name of the current label, reused by later ^A@ commands without a name
        /// </summary>
        public string FontByNameFileName { get; private set; }

        public List<string> Comments { get; private set; }

        private readonly Dictionary<char, string> fontAliases = [];

        /// <summary>
        /// Override the default font, only for the next element
        /// </summary>
        public FontInfo NextFont { get; private set; }

        public bool NextElementFieldReverse { get; private set; }
        public char? NextElementFieldHexadecimalIndicator { get; private set; }
        public FieldJustification NextElementFieldJustification { get; private set; } = FieldJustification.None;
        public FieldDirection NextElementFieldDirection { get; private set; } = FieldDirection.Horizontal;
        public int NextElementCharacterGap { get; private set; }
        public bool LabelReverse { get; private set; }
        public BarcodeInfo BarcodeInfo { get; private set; }

        public string NextDownloadFormatName { get; private set; }
        public int? NextFieldNumber { get; private set; }

        public VirtualPrinter() : this(new ZplAnalyzerOptions()) { }

        public VirtualPrinter(ZplAnalyzerOptions options)
        {
            this.Options = options;
            this.RemainingDecodedBytes = options.MaxDecodedBytes;
            this.BarcodeInfo = new BarcodeInfo();
            this.Comments = [];
        }

        /// <summary>
        /// Decodes the data of ^GF and ~DG. Returns <c>false</c> when the graphic exceeds the limits of the options and
        /// throws a <see cref="FormatException"/> when it has no complete row.
        /// </summary>
        internal bool TryDecodeGraphic(string data, int bytesPerRow, out byte[] rawData)
        {
            if (bytesPerRow <= 0)
            {
                throw new FormatException("A graphic needs at least one byte per row.");
            }

            int maxLength = Math.Min(this.Options.MaxGraphicBytes, this.RemainingDecodedBytes);
            rawData = ImageHelper.GetImageBytes(data, bytesPerRow, maxLength);

            if (rawData == null)
            {
                return false;
            }

            if (rawData.Length < bytesPerRow)
            {
                throw new FormatException("The graphic has less than one row of data.");
            }

            this.AddDecodedBytes(rawData.Length);
            return true;
        }

        internal void AddDecodedBytes(int count)
        {
            this.RemainingDecodedBytes = Math.Max(0, this.RemainingDecodedBytes - count);
        }

        internal void ResetDecodedBytes()
        {
            this.RemainingDecodedBytes = this.Options.MaxDecodedBytes;
        }

        public void SetNextElementPosition(int x, int y, bool calculateFromBottom = false, bool useDefaultPosition = false)
        {
            this.NextElementPosition = new LabelPosition(x, y, calculateFromBottom, useDefaultPosition);
        }

        public void ClearNextElementPosition()
        {
            this.NextElementPosition = defaultPosition;
        }

        public void SetNextElementFieldData(FieldDataBase fieldData)
        {
            this.NextElementFieldData = fieldData;
        }

        public void ClearNextElementFieldData()
        {
            this.NextElementFieldData = null;
        }

        public void SetNextElementFieldBlock(FieldBlock fieldBlock)
        {
            this.NextElementFieldBlock = fieldBlock;
        }

        public void ClearNextElementFieldBlock()
        {
            this.NextElementFieldBlock = null;
        }

        public void SetNextElementTextBlock(TextBlock textBlock)
        {
            this.NextElementTextBlock = textBlock;
        }

        public void ClearNextElementTextBlock()
        {
            this.NextElementTextBlock = null;
        }

        public void SetNextFont(
            string fontName,
            FieldOrientation fieldOrientation,
            int fontWidth,
            int fontHeight,
            string fontFileName = null)
        {
            this.NextFont = new FontInfo(fontName, fieldOrientation, fontWidth, fontHeight, fontFileName);
        }

        public void ClearNextFont()
        {
            this.NextFont = null;
        }

        public void SetNextElementFieldReverse()
        {
            this.NextElementFieldReverse = true;
        }

        public void ClearNextElementFieldReverse()
        {
            this.NextElementFieldReverse = false;
        }

        public void SetNextElementFieldHexadecimalIndicator(char replaceChar)
        {
            this.NextElementFieldHexadecimalIndicator = replaceChar;
        }

        public void ClearNextElementFieldHexadecimalIndicator()
        {
            this.NextElementFieldHexadecimalIndicator = null;
        }

        public void SetNextElementFieldJustification(FieldJustification fieldJustification)
        {
            this.NextElementFieldJustification = fieldJustification;
        }

        public void ClearNextElementFieldJustification()
        {
            this.NextElementFieldJustification = FieldJustification.None;
        }

        public void SetNextElementFieldParameter(FieldDirection fieldDirection, int characterGap)
        {
            this.NextElementFieldDirection = fieldDirection;
            this.NextElementCharacterGap = characterGap;
        }

        public void ClearNextElementFieldParameter()
        {
            this.NextElementFieldDirection = FieldDirection.Horizontal;
            this.NextElementCharacterGap = 0;
        }

        public void SetLabelReverse(bool reverse)
        {
            this.LabelReverse = reverse;
        }

        public void SetFieldOrientation(FieldOrientation fieldOrientation)
        {
            this.FieldOrientation = fieldOrientation;
            if (this.NextFont != null)
            {
                this.SetNextFont(this.NextFont.FontName, fieldOrientation, this.NextFont.FontWidth, this.NextFont.FontHeight, this.NextFont.FontFileName);
            }
        }

        public void SetFieldJustification(FieldJustification fieldJustification)
        {
            this.FieldJustification = fieldJustification;
        }

        public void SetFontWidth(int fontWidth)
        {
            this.FontWidth = fontWidth;
        }

        public void SetFontHeight(int fontHeight)
        {
            this.FontHeight = fontHeight;
        }

        public void SetFontName(string fontName)
        {
            this.FontName = fontName;
        }

        public void SetFontFileName(string fontFileName)
        {
            this.FontFileName = fontFileName;
        }

        public void SetFontByNameFileName(string fontFileName)
        {
            this.FontByNameFileName = fontFileName;
        }

        public void ClearFontByNameFileName()
        {
            this.FontByNameFileName = null;
        }

        /// <summary>
        /// ^CW: maps a font letter to a downloaded font name until the printer is reset (last write wins)
        /// </summary>
        public void SetFontAlias(char fontLetter, string fontFileName)
        {
            this.fontAliases[fontLetter] = fontFileName;
        }

        public bool TryGetFontAlias(char fontLetter, out string fontFileName)
        {
            return this.fontAliases.TryGetValue(fontLetter, out fontFileName);
        }

        public void SetBarcodeModuleWidth(int moduleWidth)
        {
            this.BarcodeInfo.ModuleWidth = moduleWidth;
        }

        public void SetBarcodeWideBarToNarrowBarWidthRatio(double wideBarToNarrowBarWidthRatio)
        {
            this.BarcodeInfo.WideBarToNarrowBarWidthRatio = wideBarToNarrowBarWidthRatio;
        }

        public void SetBarcodeHeight(int height)
        {
            this.BarcodeInfo.Height = height;
        }

        public void SetLabelHome(int x, int y)
        {
            this.LabelHomePosition = new LabelHome(x, y);
        }

        public void AddComment(string comment)
        {
            this.Comments.Add(comment);
        }

        public void ClearComments()
        {
            this.Comments.Clear();
        }

        public void SetNextDownloadFormatName(string name)
        {
            this.NextDownloadFormatName = name;
        }

        public void ClearNextDownloadFormatName()
        {
            this.NextDownloadFormatName = null;
        }

        public void SetNextFieldNumber(int number)
        {
            this.NextFieldNumber = number;
        }

        public void ClearNextFieldNumber()
        {
            this.NextFieldNumber = null;
        }
    }
}
