using System;
using System.Collections.Generic;
using BinaryKits.Zpl.Label;
using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Viewer.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BinaryKits.Zpl.Viewer.UnitTest
{
    [TestClass]
    public class TemplateFormatMergerTest
    {
        [TestMethod]
        public void FormatMerging()
        {
            // Given
            const int FieldNumber = 999;
            ZplFont defaultFont = ZplConstants.Font.Default;

            LabelInfo templateFormat = new LabelInfo()
            {
                DownloadFormatName = "format",
                ZplElements = new[]
                {
                    new ZplFieldNumber(
                        FieldNumber, new ZplTextField(null, 50, 200, defaultFont))
                }
            };
            LabelInfo dataLabel = new LabelInfo()
            {
                ZplElements = new ZplElementBase[]
                {
                    new ZplTextField("one", 50, 100, defaultFont),
                    new ZplRecallFormat("format.zpl"),
                    new ZplRecallFieldNumber(FieldNumber, "two"),
                    new ZplTextField("three", 50, 300, defaultFont),
                }
            };
            List<LabelInfo> rawLabels = new List<LabelInfo> { templateFormat, dataLabel };

            FormatMerger formatMerger = new FormatMerger();

            // When
            List<LabelInfo> merged = formatMerger.MergeFormats(rawLabels);

            // Then
            Assert.HasCount(1, merged);
            ZplElementBase[] zplElements = merged[0].ZplElements;

            Assert.HasCount(3, zplElements);
            Assert.AreEqual("one", ((ZplTextField)zplElements[0]).Text);
            Assert.AreEqual("two", ((ZplTextField)zplElements[1]).Text);
            Assert.AreEqual("three", ((ZplTextField)zplElements[2]).Text);
        }

        /// <summary>
        /// Every recall fills its own copy of the format, also for barcodes and a field number of the label itself.
        /// </summary>
        [TestMethod]
        public void FormatCanBeRecalledMoreThanOnce()
        {
            const string format = "^XA^DFR:A.ZPL^FS^FO10,10^A0N,30^FN1^FS^FO10,60^BCN,60^FN2^FS^XZ";

            LabelInfo[] labels = Analyze(
                format +
                "^XA^XFR:A.ZPL^FS^FN1^FDone^FS^FN2^FD111^FS^XZ" +
                "^XA^XFR:A.ZPL^FS^FN1^FDtwo^FS^FN2^FD222^FS^XZ" +
                "^XA^FO10,10^A0N,30^FN1^FS^FN1^FDthree^FS^XZ");

            Assert.HasCount(3, labels);
            Assert.AreEqual("one", ((ZplTextField)labels[0].ZplElements[0]).Text);
            Assert.AreEqual("111", ((ZplBarcode128)labels[0].ZplElements[1]).Content);
            Assert.AreEqual("two", ((ZplTextField)labels[1].ZplElements[0]).Text);
            Assert.AreEqual("222", ((ZplBarcode128)labels[1].ZplElements[1]).Content);
            Assert.AreEqual("three", ((ZplTextField)labels[2].ZplElements[0]).Text);
        }

        [TestMethod]
        public void DownloadedFormatReplacesTheOneWithTheSameName()
        {
            LabelInfo[] labels = Analyze(
                "^XA^DFR:A.ZPL^FS^FO10,10^A0N,30^FN1^FS^XZ" +
                "^XA^XFR:A.ZPL^FS^FN1^FDone^FS^XZ" +
                "^XA^DFR:A.ZPL^FS^FO50,60^A0N,30^FN1^FS^XZ" +
                "^XA^XFR:A.ZPL^FS^FN1^FDtwo^FS^XZ");

            Assert.HasCount(2, labels);
            ZplTextField first = (ZplTextField)labels[0].ZplElements[0];
            ZplTextField second = (ZplTextField)labels[1].ZplElements[0];
            Assert.AreEqual((10, 10, "one"), (first.PositionX, first.PositionY, first.Text));
            Assert.AreEqual((50, 60, "two"), (second.PositionX, second.PositionY, second.Text));
        }

        private static LabelInfo[] Analyze(string zpl)
        {
            AnalyzeInfo analyzeInfo = new ZplAnalyzer(new PrinterStorage()).Analyze(zpl);

            Assert.IsEmpty(analyzeInfo.Errors, string.Join(Environment.NewLine, analyzeInfo.Errors));

            return analyzeInfo.LabelInfos;
        }

        [TestMethod]
        public void FormatNotFound()
        {
            LabelInfo dataLabel = new LabelInfo()
            {
                ZplElements = new ZplElementBase[]
                {
                    new ZplRecallFormat("format.zpl"),
                }
            };
            List<LabelInfo> rawLabels = new List<LabelInfo> { dataLabel };

            FormatMerger formatMerger = new FormatMerger();

            Assert.Throws<InvalidOperationException>(() => formatMerger.MergeFormats(rawLabels));
        }
    }
}
