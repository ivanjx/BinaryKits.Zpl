using BinaryKits.Zpl.Label.Helpers;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text;

namespace BinaryKits.Zpl.Label.Elements
{
    //^FD – Field Data
    public class ZplTextField : ZplPositionedElementBase, IFormatElement
    {
        /// <summary>
        /// Characters that <see cref="SanitizeCharacter"/> can change
        /// </summary>
        private static readonly SearchValues<char> _specialCharacters = SearchValues.Create("_^~\\\n");

        //^A
        public ZplFont Font { get; protected set; }
        //^FH
        public char? HexadecimalIndicator { get; protected set; }
        //^FR
        public bool ReversePrint { get; protected set; }

        public NewLineConversionMethod NewLineConversion { get; protected set; }
        //^FD
        public string Text { get; protected set; }
        //^FP
        public FieldDirection FieldDirection { get; protected set; }
        //^FP additional inter-character gap in dots
        public int CharacterGap { get; protected set; }

        /// <summary>
        /// Construct a ^FD (Field Data) element, together with the ^FO, ^A and ^FH.
        /// Control character will be handled (Convert to Hex or replace with ' ')
        /// </summary>
        /// <param name="text">Original text content</param>
        /// <param name="positionX"></param>
        /// <param name="positionY"></param>
        /// <param name="font"></param>
        /// <param name="newLineConversion"></param>
        /// <param name="hexadecimalIndicator"></param>
        /// <param name="reversePrint"></param>
        /// <param name="bottomToTop"></param>
        /// <param name="fieldJustification"></param>
        /// <param name="useDefaultPosition"></param>
        /// <param name="fieldDirection">^FP direction</param>
        /// <param name="characterGap">^FP additional inter-character gap in dots</param>
        public ZplTextField(
            string text,
            int positionX,
            int positionY,
            ZplFont font,
            NewLineConversionMethod newLineConversion = NewLineConversionMethod.ToSpace,
            char? hexadecimalIndicator = null,
            bool reversePrint = false,
            bool bottomToTop = false,
            bool useDefaultPosition = false,
            FieldJustification fieldJustification = FieldJustification.None,
            FieldDirection fieldDirection = FieldDirection.Horizontal,
            int characterGap = 0)
            : base(positionX, positionY, bottomToTop, useDefaultPosition, fieldJustification)
        {
            Text = text;
            Font = font;
            HexadecimalIndicator = hexadecimalIndicator;
            NewLineConversion = newLineConversion;
            ReversePrint = reversePrint;
            FieldDirection = fieldDirection;
            CharacterGap = characterGap;
        }

        ///<inheritdoc/>
        public override IEnumerable<string> Render(ZplRenderOptions context)
        {
            List<string> result = new List<string>();
            result.AddRange(Font.Render(context));
            result.AddRange(RenderPosition(context));

            if (FieldDirection != FieldDirection.Horizontal || CharacterGap != 0)
            {
                result.Add($"^FP{RenderFieldDirection(FieldDirection)},{context.Scale(CharacterGap)}");
            }

            result.Add(RenderFieldDataSection());

            return result;
        }

        private static string RenderFieldDirection(FieldDirection fieldDirection)
        {
            switch (fieldDirection)
            {
                case FieldDirection.Vertical:
                    return "V";
                case FieldDirection.Reverse:
                    return "R";
                case FieldDirection.Horizontal:
                default:
                    return "H";
            }
        }

        protected string RenderFieldDataSection()
        {
            StringBuilder sb = new(32 + (Text?.Length ?? 0));
            if (HexadecimalIndicator is char hexIndicator)
            {
                sb.Append("^FH");
                if (hexIndicator != '_')
                {
                    sb.Append(hexIndicator);
                }
            }
            if (ReversePrint)
            {
                sb.Append("^FR");
            }

            sb.Append("^FD");
            AppendSanitized(sb, Text, NewLineConversion, HexadecimalIndicator);
            sb.Append("^FS");

            return sb.ToString();
        }

        internal static void AppendSanitized(
            StringBuilder sb,
            ReadOnlySpan<char> text,
            NewLineConversionMethod newLineConversion = NewLineConversionMethod.ToSpace,
            char? hexadecimalIndicator = null)
        {
            int index;
            while ((index = text.IndexOfAny(_specialCharacters)) >= 0)
            {
                sb.Append(text.Slice(0, index));
                sb.Append(SanitizeCharacter(text[index], newLineConversion, hexadecimalIndicator));
                text = text.Slice(index + 1);
            }

            sb.Append(text);
        }

        private static string SanitizeCharacter(
            char input,
            NewLineConversionMethod newLineConversion,
            char? hexadecimalIndicator)
        {
            if (hexadecimalIndicator != null)
            {
                //Convert to hex
                switch (input)
                {
                    case '_':
                    case '^':
                    case '~':
                        return hexadecimalIndicator + Convert.ToByte(input).ToString("X2");
                    case '\\':
                        return " ";
                }
            }
            else
            {
                //The field data can be any printable character except those used as command prefixes(^ and ~).
                //Replace '^', '~'
                switch (input)
                {
                    case '^':
                    case '~':
                    case '\\':
                        return " ";
                }
            }

            if (input == '\n')
            {
                switch (newLineConversion)
                {
                    case NewLineConversionMethod.ToEmpty:
                        return "";
                    case NewLineConversionMethod.ToSpace:
                        return " ";
                    case NewLineConversionMethod.ToZplNewLine:
                        return @"\&";
                }
            }

            return input.ToString();
        }

        /// <inheritdoc />
        public void SetTemplateContent(string content)
        {
            Text = content;
        }
    }
}
