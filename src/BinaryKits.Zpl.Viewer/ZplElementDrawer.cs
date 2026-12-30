using BinaryKits.Zpl.Label;
using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Viewer.ElementDrawers;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using SkiaSharp;

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace BinaryKits.Zpl.Viewer
{
    public class ZplElementDrawer
    {
        /// <summary>
        /// The array of <see cref="IElementDrawer"/> to draw <see cref="ZplElementBase"/>
        /// </summary>
        private readonly IElementDrawer[] elementDrawers = [
            new AztecBarcodeElementDrawer(),
            new Barcode11ElementDrawer(),
            new Barcode128ElementDrawer(),
            new Barcode39ElementDrawer(),
            new Barcode93ElementDrawer(),
            new BarcodeEAN13ElementDrawer(),
            new BarcodeEAN8ElementDrawer(),
            new BarcodeUpcAElementDrawer(),
            new BarcodeUpcEElementDrawer(),
            new BarcodeUpcExtensionElementDrawer(),
            new DataMatrixElementDrawer(),
            new FieldBlockElementDrawer(),
            new GraphicBoxElementDrawer(),
            new GraphicCircleElementDrawer(),
            new GraphicDiagonalLineElementDrawer(),
            new GraphicEllipseElementDrawer(),
            new GraphicFieldElementDrawer(),
            new GraphicSymbolElementDrawer(),
            new ImageMoveElementDrawer(),
            new Interleaved2of5BarcodeDrawer(),
            new Industrial2of5BarcodeDrawer(),
            new MaxiCodeElementDrawer(),
            new Pdf417ElementDrawer(),
            new QrCodeElementDrawer(),
            new RecallGraphicElementDrawer(),
            new TextFieldElementDrawer(),
            new TextBlockElementDrawer(),
            new BarcodeAnsiCodabarElementDrawer(),
            new BarcodeMsiElementDrawer(),
            new BarcodeLogmarsElementDrawer(),
            new BarcodeStandard2of5ElementDrawer(),
            new BarcodePlesseyElementDrawer(),
            new BarcodePostalElementDrawer(),
            new BarcodeDataBarElementDrawer(),
            new BarcodeMicroPdf417ElementDrawer(),
            new BarcodeCodablockElementDrawer(),
            new Barcode49ElementDrawer(),
            new BarcodeTlc39ElementDrawer()
        ];

        /// <summary>
        /// Inverts the color and keeps the alpha
        /// </summary>
        private static readonly SKColorFilter invertColorFilter = SKColorFilter.CreateColorMatrix([
            -1f,  0f,  0f, 0f, 1f,
            0f, -1f,  0f, 0f, 1f,
            0f,  0f, -1f, 0f, 1f,
            0f,  0f,  0f, 1f, 0f
        ]);

        private readonly DrawerOptions drawerOptions;
        private readonly IPrinterStorage printerStorage;

        public ZplElementDrawer(IPrinterStorage printerStorage, DrawerOptions drawerOptions = null)
        {
            this.drawerOptions = drawerOptions ?? new DrawerOptions();
            this.printerStorage = printerStorage;
        }

        /// <summary>
        /// Draw the label and encode it in the format of the drawer options
        /// </summary>
        /// <param name="elements">Zpl elements</param>
        /// <param name="labelWidth">Label width in millimeter</param>
        /// <param name="labelHeight">Label height in millimeter</param>
        /// <param name="printDensityDpmm">Dots per millimeter</param>
        /// <param name="logger"></param>
        /// <returns></returns>
        public byte[] Draw(
            ZplElementBase[] elements,
            double labelWidth = 101.6,
            double labelHeight = 152.4,
            int printDensityDpmm = 8,
            ILogger logger = null)
        {
            SKImageInfo info = CreateLabelInfo(labelWidth, labelHeight, printDensityDpmm);
            using SKSurface surface = SKSurface.Create(info);

            this.DrawElements(surface.Canvas, info, elements, printDensityDpmm, logger);

            if (!this.drawerOptions.OpaqueBackground)
            {
                return this.EncodeSurface(surface);
            }

            // The background comes last because SKBlendMode.Xor of reversed elements needs a transparent canvas
            using SKSurface opaqueSurface = SKSurface.Create(info);
            opaqueSurface.Canvas.Clear(this.drawerOptions.BackgroundColor);

            using SKImage labelImage = surface.Snapshot();
            opaqueSurface.Canvas.DrawImage(labelImage, 0f, 0f, SKSamplingOptions.Default);

            return this.EncodeSurface(opaqueSurface);
        }

        /// <summary>
        /// Draw the label on the provided surface
        /// </summary>
        /// <param name="surface">Skia Surface</param>
        /// <param name="elements">Zpl elements</param>
        /// <param name="labelWidth">Label width in millimeter</param>
        /// <param name="labelHeight">Label height in millimeter</param>
        /// <param name="printDensityDpmm">Dots per millimeter</param>
        /// <param name="logger"></param>
        /// <returns></returns>
        public void DrawSurface(SKSurface surface,
            IEnumerable<ZplElementBase> elements,
            double labelWidth = 101.6,
            double labelHeight = 152.4,
            int printDensityDpmm = 8,
            ILogger logger = null)
        {
            SKImageInfo info = CreateLabelInfo(labelWidth, labelHeight, printDensityDpmm);

            //This has an issue with AvaloniaUI making the window transparent.
            this.DrawElements(surface.Canvas, info, elements, printDensityDpmm, logger);
        }

        private static SKImageInfo CreateLabelInfo(double labelWidth, double labelHeight, int printDensityDpmm)
        {
            return new SKImageInfo(
                Convert.ToInt32(labelWidth * printDensityDpmm),
                Convert.ToInt32(labelHeight * printDensityDpmm));
        }

        /// <summary>
        /// Clears the canvas and draws the elements
        /// </summary>
        private void DrawElements(
            SKCanvas skCanvas,
            SKImageInfo info,
            IEnumerable<ZplElementBase> elements,
            int printDensityDpmm,
            ILogger logger)
        {
            logger ??= NullLogger.Instance;

            //make sure to have a transparent canvas for SKBlendMode.Xor to work properly
            skCanvas.Clear(SKColors.Transparent);
            InternationalFont internationalFont = InternationalFont.ZCP850;
            SKPoint currentDefaultPosition = SKPoint.Empty;
            using ReverseCanvas reverseCanvas = new(info);

            foreach (ZplElementBase element in elements)
            {
                this.drawerOptions.CancellationToken.ThrowIfCancellationRequested();

                if (element is ZplChangeInternationalFont changeFont)
                {
                    internationalFont = changeFont.InternationalFont;
                    continue;
                }

                IElementDrawer drawer = Array.Find(this.elementDrawers, o => o.CanDraw(element));
                if (drawer == null)
                {
                    continue;
                }

                try
                {
                    if (drawer.IsReverseDraw(element))
                    {
                        drawer.Prepare(this.printerStorage, reverseCanvas.Begin());
                        currentDefaultPosition = drawer.Draw(element, this.drawerOptions, currentDefaultPosition, internationalFont, printDensityDpmm);

                        //use color inversion on an reverse draw white element
                        reverseCanvas.DrawTo(skCanvas, drawer.IsWhiteDraw(element) ? invertColorFilter : null);

                        continue;
                    }

                    drawer.Prepare(this.printerStorage, skCanvas);
                    currentDefaultPosition = drawer.Draw(element, this.drawerOptions, currentDefaultPosition, internationalFont, printDensityDpmm);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    if (element is ZplBarcode barcodeElement)
                        logger.LogError(ex, $"Error on zpl element \"{barcodeElement.Content}\": {ex.Message}");
                    else if (element is ZplDataMatrix dataMatrixElement)
                        logger.LogError(ex, $"Error on zpl element \"{dataMatrixElement.Content}\": {ex.Message}");
                    else
                    {
                        logger.LogError(ex, "Error on zpl element");
                    }
                }
            }
        }

        private byte[] EncodeSurface(SKSurface surface)
        {
            using SKData imageData = this.Encode(surface);

            return imageData.ToArray();
        }

        private SKData Encode(SKSurface surface)
        {
            SKEncodedImageFormat format = this.drawerOptions.RenderFormat;

            if (format == SKEncodedImageFormat.Png && this.drawerOptions.PngEncoderOptions.HasValue)
            {
                using SKPixmap pixmap = surface.PeekPixels();
                return pixmap.Encode(this.drawerOptions.PngEncoderOptions.Value);
            }

            if (format == SKEncodedImageFormat.Webp && this.drawerOptions.WebpEncoderOptions.HasValue)
            {
                using SKPixmap pixmap = surface.PeekPixels();
                return pixmap.Encode(this.drawerOptions.WebpEncoderOptions.Value);
            }

            using SKImage image = surface.Snapshot();
            return image.Encode(format, this.drawerOptions.RenderQuality);
        }

        /// <summary>
        /// Label-sized canvas shared by the reversed elements of a label. It is created for the first one.
        /// </summary>
        private sealed class ReverseCanvas : IDisposable
        {
            private readonly SKImageInfo info;
            private SKBitmap bitmap;
            private SKCanvas canvas;
            private bool isClear;

            public ReverseCanvas(SKImageInfo info)
            {
                this.info = info;
            }

            /// <summary>
            /// Transparent canvas for the next element
            /// </summary>
            public SKCanvas Begin()
            {
                if (this.bitmap == null)
                {
                    this.bitmap = new SKBitmap(this.info);
                    this.canvas = new SKCanvas(this.bitmap);
                }

                // The previous element failed before it was drawn on the label
                if (!this.isClear)
                {
                    this.bitmap.Erase(SKColors.Transparent);
                }

                this.isClear = false;

                return this.canvas;
            }

            /// <summary>
            /// Combines the element with the label using <see cref="SKBlendMode.Xor"/> and clears it here. Transparent
            /// pixels do not change the label, so only the bounds of the drawn pixels are copied.
            /// </summary>
            public void DrawTo(SKCanvas target, SKColorFilter colorFilter)
            {
                SKRectI bounds = this.GetDrawnBounds();

                if (!bounds.IsEmpty)
                {
                    using SKPixmap pixmap = this.bitmap.PeekPixels();
                    using SKPixmap drawnPixmap = pixmap.ExtractSubset(bounds);
                    using SKImage image = SKImage.FromPixelCopy(drawnPixmap);
                    using SKPaint paint = new()
                    {
                        BlendMode = SKBlendMode.Xor,
                        ColorFilter = colorFilter
                    };

                    target.DrawImage(image, bounds.Left, bounds.Top, SKSamplingOptions.Default, paint);
                    drawnPixmap.Erase(SKColors.Transparent);
                }

                this.isClear = true;
            }

            public void Dispose()
            {
                this.canvas?.Dispose();
                this.bitmap?.Dispose();
            }

            private SKRectI GetDrawnBounds()
            {
                ReadOnlySpan<uint> pixels = MemoryMarshal.Cast<byte, uint>(this.bitmap.GetPixelSpan());
                int first = pixels.IndexOfAnyExcept(0u);

                if (first < 0)
                {
                    return SKRectI.Empty;
                }

                int width = this.bitmap.Width;
                int top = first / width;
                int bottom = pixels.LastIndexOfAnyExcept(0u) / width + 1;
                int left = width;
                int right = 0;

                for (int y = top; y < bottom; y++)
                {
                    ReadOnlySpan<uint> row = pixels.Slice(y * width, width);

                    int rowLeft = row[..left].IndexOfAnyExcept(0u);
                    if (rowLeft >= 0)
                    {
                        left = rowLeft;
                    }

                    right += row[right..].LastIndexOfAnyExcept(0u) + 1;
                }

                return new SKRectI(left, top, right, bottom);
            }
        }
    }
}
