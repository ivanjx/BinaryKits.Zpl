using SkiaSharp;

using System;
using System.Runtime.InteropServices;

namespace BinaryKits.Zpl.Viewer
{
    /// <summary>
    /// Monochrome graphic of ^GF and ~DG.
    /// </summary>
    public sealed class ZplGraphic : IDisposable
    {
        /// <summary>
        /// The 8 pixels of every byte value
        /// </summary>
        private static readonly uint[] bytePixels = CreateBytePixels();

        private SKImage image;

        /// <param name="data">Rows of dots, the first dot in the highest bit</param>
        /// <param name="bytesPerRow"></param>
        public ZplGraphic(byte[] data, int bytesPerRow)
        {
            ArgumentNullException.ThrowIfNull(data);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(bytesPerRow);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(bytesPerRow, data.Length);

            this.Data = data;
            this.BytesPerRow = bytesPerRow;
        }

        public byte[] Data { get; }
        public int BytesPerRow { get; }
        public int Width => this.BytesPerRow * 8;
        public int Height => this.Data.Length / this.BytesPerRow;

        /// <summary>
        /// Black dots on a transparent background. The image is created once and belongs to the graphic: do not dispose it.
        /// </summary>
        internal SKImage Image => this.image ??= this.CreateImage();

        public void Dispose()
        {
            this.image?.Dispose();
            this.image = null;
        }

        private SKImage CreateImage()
        {
            // The rows of a new bitmap have no padding, so 8 pixels follow each other for every byte
            using SKBitmap bitmap = new(new SKImageInfo(this.Width, this.Height));
            Span<uint> pixels = MemoryMarshal.Cast<byte, uint>(bitmap.GetPixelSpan());
            ReadOnlySpan<byte> rows = this.Data.AsSpan(0, this.Height * this.BytesPerRow);

            for (int i = 0; i < rows.Length; i++)
            {
                bytePixels.AsSpan(rows[i] * 8, 8).CopyTo(pixels.Slice(i * 8, 8));
            }

            // Lets the image use the pixels without copying them
            bitmap.SetImmutable();

            return SKImage.FromBitmap(bitmap);
        }

        private static uint[] CreateBytePixels()
        {
            // The same in every 32 bit color type
            const uint black = 0xFF000000;

            uint[] pixels = new uint[256 * 8];

            for (int i = 0; i < pixels.Length; i++)
            {
                int value = i / 8;
                int dot = i % 8;

                pixels[i] = (value & (0x80 >> dot)) != 0 ? black : 0;
            }

            return pixels;
        }
    }
}
