using SkiaSharp;

using System;
using System.Collections.Generic;
using System.Threading;

namespace BinaryKits.Zpl.Viewer.BitmapFonts
{
    public sealed class ZplBitmapGlyph
    {
        private readonly bool[] pixels;
        private SKPath path;

        public ZplBitmapGlyph(int codePoint, int width, int height, bool[] pixels)
        {
            if (width <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(width), width, "Glyph width must be positive.");
            }

            if (height <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(height), height, "Glyph height must be positive.");
            }

            ArgumentNullException.ThrowIfNull(pixels);

            if (pixels.Length != width * height)
            {
                throw new ArgumentException("Pixel data length must equal width multiplied by height.", nameof(pixels));
            }

            this.CodePoint = codePoint;
            this.Width = width;
            this.Height = height;
            this.pixels = (bool[])pixels.Clone();
        }

        public int CodePoint { get; }

        public int Width { get; }

        public int Height { get; }

        /// <summary>
        /// Set dots as rectangles in glyph coordinates. It is created once and shared by all drawings: do not dispose it.
        /// </summary>
        internal SKPath Path => this.path ?? LazyInitializer.EnsureInitialized(ref this.path, this.CreatePath);

        public bool IsSet(int x, int y)
        {
            if (x < 0 || x >= this.Width)
            {
                throw new ArgumentOutOfRangeException(nameof(x), x, "X coordinate is outside the glyph.");
            }

            if (y < 0 || y >= this.Height)
            {
                throw new ArgumentOutOfRangeException(nameof(y), y, "Y coordinate is outside the glyph.");
            }

            return this.pixels[(y * this.Width) + x];
        }

        public bool[] GetPixels()
        {
            return (bool[])this.pixels.Clone();
        }

        private SKPath CreatePath()
        {
            using SKPathBuilder builder = new();

            // Runs of the previous row, which grow while the next row has the same run
            List<SKRectI> openRuns = [];
            List<SKRectI> rowRuns = [];

            for (int row = 0; row < this.Height; row++)
            {
                int column = 0;

                while (column < this.Width)
                {
                    int start = column;
                    while (column < this.Width && this.pixels[(row * this.Width) + column])
                    {
                        column++;
                    }

                    if (column == start)
                    {
                        column++;
                        continue;
                    }

                    int openIndex = openRuns.FindIndex(run => run.Left == start && run.Right == column);
                    int top = row;

                    if (openIndex >= 0)
                    {
                        top = openRuns[openIndex].Top;
                        openRuns.RemoveAt(openIndex);
                    }

                    rowRuns.Add(new SKRectI(start, top, column, row + 1));
                }

                AddRuns(builder, openRuns);
                (openRuns, rowRuns) = (rowRuns, openRuns);
                rowRuns.Clear();
            }

            AddRuns(builder, openRuns);

            SKPath path = builder.Detach();

            // Computed before other threads use the path
            _ = path.Bounds;

            return path;
        }

        private static void AddRuns(SKPathBuilder builder, List<SKRectI> runs)
        {
            foreach (SKRectI run in runs)
            {
                builder.AddRect(run);
            }
        }
    }
}

