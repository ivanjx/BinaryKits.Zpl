using SkiaSharp;

using System;
using System.Runtime.InteropServices;

using ZXing.Common;

namespace BinaryKits.Zpl.Viewer.ElementDrawers
{
    /// <summary>
    /// Barcode with one pixel per module, scaled to its size in dots when it is drawn
    /// </summary>
    internal sealed class BarcodeImage : IDisposable
    {
        // Opaque black in both 32-bit color types of Skia
        private const uint Black = 0xFF000000;

        private readonly SKImage image;

        /// <summary>
        /// Width in dots
        /// </summary>
        public int Width { get; }

        /// <summary>
        /// Height in dots
        /// </summary>
        public int Height { get; }

        private BarcodeImage(uint[] pixels, int columns, int rows, int width, int height)
        {
            SKImageInfo info = new(columns, rows);

            this.image = SKImage.FromPixelCopy(info, MemoryMarshal.AsBytes<uint>(pixels));
            this.Width = width;
            this.Height = height;
        }

        /// <summary>
        /// Barcode that is already drawn in dots
        /// </summary>
        public BarcodeImage(SKBitmap bitmap)
        {
            this.image = SKImage.FromBitmap(bitmap);
            this.Width = bitmap.Width;
            this.Height = bitmap.Height;
        }

        /// <summary>
        /// Creates a linear barcode from its modules
        /// </summary>
        /// <param name="modules"></param>
        /// <param name="height">height in dots</param>
        /// <param name="moduleWidth">width of a module in dots</param>
        /// <param name="mask">modules to draw, all without a mask</param>
        public static BarcodeImage FromModules(ReadOnlySpan<bool> modules, int height, int moduleWidth = 1, ReadOnlySpan<bool> mask = default)
        {
            int width = modules.Length * moduleWidth;
            ThrowIfEmpty(width, height);

            uint[] pixels = new uint[modules.Length];
            for (int i = 0; i < modules.Length; i++)
            {
                if (modules[i] && (mask.IsEmpty || mask[i]))
                {
                    pixels[i] = Black;
                }
            }

            return new BarcodeImage(pixels, modules.Length, 1, width, height);
        }

        /// <summary>
        /// Creates a two-dimensional barcode from its modules
        /// </summary>
        /// <param name="matrix"></param>
        /// <param name="moduleWidth">width of a module in dots</param>
        /// <param name="moduleHeight">height of a module in dots</param>
        /// <param name="rowStep">matrix rows per module, for matrices with modules of several rows</param>
        public static BarcodeImage FromMatrix(BitMatrix matrix, int moduleWidth, int moduleHeight, int rowStep = 1)
        {
            int columns = matrix.Width;
            int rows = matrix.Height / rowStep;
            ThrowIfEmpty(columns * moduleWidth, rows * moduleHeight);

            uint[] pixels = new uint[columns * rows];
            for (int row = 0; row < rows; row++)
            {
                Span<uint> pixelRow = pixels.AsSpan(row * columns, columns);
                for (int column = 0; column < columns; column++)
                {
                    if (matrix[column, row * rowStep])
                    {
                        pixelRow[column] = Black;
                    }
                }
            }

            return new BarcodeImage(pixels, columns, rows, columns * moduleWidth, rows * moduleHeight);
        }

        /// <summary>
        /// Draws the barcode with its top-left corner at (<paramref name="x"/>, <paramref name="y"/>)
        /// </summary>
        public void Draw(SKCanvas canvas, float x, float y)
        {
            canvas.DrawImage(this.image, SKRect.Create(x, y, this.Width, this.Height), new SKSamplingOptions(SKFilterMode.Nearest));
        }

        public void Dispose()
        {
            this.image.Dispose();
        }

        private static void ThrowIfEmpty(int width, int height)
        {
            if (width <= 0 || height <= 0)
            {
                throw new ArgumentException($"A barcode of {width} x {height} dots cannot be drawn.");
            }
        }
    }
}
