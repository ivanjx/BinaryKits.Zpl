using BinaryKits.Zpl.Label;
using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Viewer.Helpers;
using SkiaSharp;
using System.Collections.Generic;

using ZXing;
using ZXing.Common;
using ZXing.PDF417;
using ZXing.PDF417.Internal;

namespace BinaryKits.Zpl.Viewer.ElementDrawers
{
    /// <summary>
    /// Drawer for PDF417 Barcode elements
    /// </summary>
    public class Pdf417ElementDrawer : BarcodeDrawerBase
    {
        /// <summary>
        /// Matrix rows per symbol row with <see cref="PDF417AspectRatio.A3"/>
        /// </summary>
        private const int matrixRowsPerRow = 3;

        ///<inheritdoc/>
        public override bool CanDraw(ZplElementBase element)
        {
            return element is ZplPDF417;
        }

        ///<inheritdoc/>
        public override SKPoint Draw(ZplElementBase element, DrawerOptions options, SKPoint currentPosition, InternationalFont internationalFont)
        {
            if (element is ZplPDF417 pdf417)
            {
                if (pdf417.Height == 0)
                {
                    return currentPosition;
                }

                string content = pdf417.Content;
                if (pdf417.HexadecimalIndicator is char hexIndicator)
                {
                    content = content.ReplaceHexEscapes(hexIndicator, internationalFont);
                }

                if (string.IsNullOrWhiteSpace(content))
                {
                    return currentPosition;
                }

                float x = pdf417.PositionX;
                float y = pdf417.PositionY;

                if (pdf417.UseDefaultPosition)
                {
                    x = currentPosition.X;
                    y = currentPosition.Y;
                }

                int mincols, maxcols, minrows, maxrows;
                if (pdf417.Rows != null)
                {
                    minrows = pdf417.Rows.Value;
                    maxrows = pdf417.Rows.Value;
                }
                else
                {
                    minrows = 3;
                    maxrows = 90;
                }

                if (pdf417.Columns != null)
                {
                    mincols = pdf417.Columns.Value;
                    maxcols = pdf417.Columns.Value;
                }
                else
                {
                    mincols = 1;
                    maxcols = 30;

                    if (pdf417.Rows != null)
                    {
                        //When column count isn't defined, and rows count is,
                        // the col/row ratio is calculated using the algorithm in: ZXing.PDF417.Internal.PDF417.determineDimensions
                        // to allow a range for that algorithm, we divide the given row amount by 2.
                        // as the algorithm goes from highest to lowest, this usually produces an acceptable result
                        minrows /= 2;
                    }
                }

                PDF417Writer writer = new();
                Dictionary<EncodeHintType, object> hints = new() {
                    // { EncodeHintType.CHARACTER_SET, "ISO-8859-1" },
                    { EncodeHintType.PDF417_COMPACT, pdf417.Compact },
                    //{ EncodeHintType.PDF417_AUTO_ECI, true },
                    //{ EncodeHintType.DISABLE_ECI, true },
                    { EncodeHintType.PDF417_COMPACTION, Compaction.AUTO},
                    { EncodeHintType.PDF417_ASPECT_RATIO, PDF417AspectRatio.A3 }, // height of a single bar relative to width
                    { EncodeHintType.PDF417_IMAGE_ASPECT_RATIO, 1.0f }, // zpl default 2.0f, proportions of columns to rows //1.0f looks closer to printed Zebra label
                    { EncodeHintType.MARGIN, 0 }, // its an int
                    { EncodeHintType.ERROR_CORRECTION, ConvertErrorCorrection(pdf417.SecurityLevel) },
                    { EncodeHintType.PDF417_DIMENSIONS, new Dimensions(mincols, maxcols, minrows, maxrows) },
                };

                BitMatrix default_bitmatrix = writer.encode(content, BarcodeFormat.PDF_417, 0, 0, hints);

                // The writer turns symbols that are higher than wide, unless the requested size is higher too: then the
                // solid bar of the start pattern is the last row
                if (default_bitmatrix.getRow(default_bitmatrix.Height - 1, null).isRange(0, default_bitmatrix.Width, true))
                {
                    default_bitmatrix = writer.encode(content, BarcodeFormat.PDF_417, 0, 1, hints);
                }

                // needed to match zebra and labelary: the height of a row is set in dots, a bar is ^BY dots wide
                using BarcodeImage resizedImage = BarcodeImage.FromMatrix(default_bitmatrix, pdf417.ModuleWidth, pdf417.Height, rowStep: matrixRowsPerRow);
                this.DrawBarcode(resizedImage, x, y, resizedImage.Width, resizedImage.Height, pdf417.FieldOrigin != null, pdf417.FieldOrientation);

                return this.CalculateNextDefaultPosition(x, y, resizedImage.Width, resizedImage.Height, pdf417.FieldOrigin != null, pdf417.FieldOrientation, currentPosition);
            }

            return currentPosition;
        }

        private static PDF417ErrorCorrectionLevel ConvertErrorCorrection(int correction)
        {
            return correction switch
            {
                0 => PDF417ErrorCorrectionLevel.L0,
                1 => PDF417ErrorCorrectionLevel.L1,
                2 => PDF417ErrorCorrectionLevel.L2,
                3 => PDF417ErrorCorrectionLevel.L3,
                4 => PDF417ErrorCorrectionLevel.L4,
                5 => PDF417ErrorCorrectionLevel.L5,
                6 => PDF417ErrorCorrectionLevel.L6,
                7 => PDF417ErrorCorrectionLevel.L7,
                8 => PDF417ErrorCorrectionLevel.L8,
                _ => PDF417ErrorCorrectionLevel.AUTO,
            };
        }
    }
}
