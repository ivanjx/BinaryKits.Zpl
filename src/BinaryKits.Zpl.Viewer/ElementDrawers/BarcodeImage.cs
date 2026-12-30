using BinaryKits.Zpl.Viewer.Symologies;

using SkiaSharp;

using System;
using System.Linq;
using System.Runtime.InteropServices;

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

        // Height in dots of each pixel row, null when all have the same
        private readonly int[] rowHeights;

        /// <summary>
        /// Width in dots
        /// </summary>
        public int Width { get; }

        /// <summary>
        /// Height in dots
        /// </summary>
        public int Height { get; }

        private BarcodeImage(uint[] pixels, int columns, int rows, int width, int height, int[] rowHeights = null)
        {
            SKImageInfo info = new(columns, rows);

            this.image = SKImage.FromPixelCopy(info, MemoryMarshal.AsBytes<uint>(pixels));
            this.rowHeights = rowHeights;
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
        /// <param name="modules">modules by row</param>
        /// <param name="moduleWidth">width of a module in dots</param>
        /// <param name="moduleHeight">height of a module in dots</param>
        public static BarcodeImage FromMatrix(bool[][] modules, int moduleWidth, int moduleHeight)
        {
            int columns = modules[0].Length;
            int rows = modules.Length;
            ThrowIfEmpty(columns * moduleWidth, rows * moduleHeight);

            return new BarcodeImage(GetPixels(modules), columns, rows, columns * moduleWidth, rows * moduleHeight);
        }

        /// <summary>
        /// Creates a barcode whose rows can have different heights
        /// </summary>
        public static BarcodeImage FromRows(StackedSymbol symbol)
        {
            int width = symbol.Rows[0].Length;
            int height = symbol.RowHeights.Sum();
            ThrowIfEmpty(width, height);

            return new BarcodeImage(GetPixels(symbol.Rows), width, symbol.Rows.Length, width, height, symbol.RowHeights);
        }

        /// <summary>
        /// Draws the barcode with its top-left corner at (<paramref name="x"/>, <paramref name="y"/>)
        /// </summary>
        public void Draw(SKCanvas canvas, float x, float y)
        {
            SKSamplingOptions sampling = new(SKFilterMode.Nearest);

            if (this.rowHeights == null)
            {
                canvas.DrawImage(this.image, SKRect.Create(x, y, this.Width, this.Height), sampling);
                return;
            }

            for (int row = 0; row < this.rowHeights.Length; row++)
            {
                canvas.DrawImage(
                    this.image,
                    SKRect.Create(0, row, this.image.Width, 1),
                    SKRect.Create(x, y, this.Width, this.rowHeights[row]),
                    sampling);
                y += this.rowHeights[row];
            }
        }

        public void Dispose()
        {
            this.image.Dispose();
        }

        private static uint[] GetPixels(bool[][] rows)
        {
            int columns = rows[0].Length;
            uint[] pixels = new uint[columns * rows.Length];

            for (int row = 0; row < rows.Length; row++)
            {
                Span<uint> pixelRow = pixels.AsSpan(row * columns, columns);
                for (int column = 0; column < columns; column++)
                {
                    if (rows[row][column])
                    {
                        pixelRow[column] = Black;
                    }
                }
            }

            return pixels;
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
