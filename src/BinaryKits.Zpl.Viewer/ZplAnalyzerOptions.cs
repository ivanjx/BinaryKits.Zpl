using System;
using System.Threading;

namespace BinaryKits.Zpl.Viewer
{
    /// <summary>
    /// Limits of <see cref="ZplAnalyzer"/>. They keep broken or hostile data from using too much memory and time.
    /// </summary>
    public class ZplAnalyzerOptions
    {
        /// <summary>
        /// Gets or sets the number of commands. <see cref="ZplAnalyzer.Analyze"/> throws an
        /// <see cref="InvalidOperationException"/> when there are more.
        /// </summary>
        public int MaxCommands { get; set; } = 1_000_000;

        /// <summary>
        /// Gets or sets the longest field data (^FD, ^FV) in characters. The rest is cut off.
        /// </summary>
        public int MaxFieldDataLength { get; set; } = 16 * 1024;

        /// <summary>
        /// Gets or sets the size of the largest graphic (^GF, ~DG) in bytes, which have 8 dots each. Larger graphics
        /// are left out.
        /// </summary>
        public int MaxGraphicBytes { get; set; } = 4 * 1024 * 1024;

        /// <summary>
        /// Gets or sets the size of all decoded graphics, fonts and objects together in bytes. The ones that do not
        /// fit are left out.
        /// </summary>
        public int MaxDecodedBytes { get; set; } = 64 * 1024 * 1024;

        /// <summary>
        /// Gets or sets the number of elements in all labels and stored formats together, counting the elements of a
        /// recalled format again. <see cref="ZplAnalyzer.Analyze"/> throws an
        /// <see cref="InvalidOperationException"/> when there are more.
        /// </summary>
        public int MaxElements { get; set; } = FormatMerger.DefaultMaxElements;

        /// <summary>
        /// Gets or sets the token that stops <see cref="ZplAnalyzer.Analyze"/> with an
        /// <see cref="OperationCanceledException"/>. It is checked before every command.
        /// </summary>
        public CancellationToken CancellationToken { get; set; }
    }
}
