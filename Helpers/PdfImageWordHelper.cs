
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using PdfiumViewer;
using System.Drawing.Imaging;

using A = DocumentFormat.OpenXml.Drawing;
using DW = DocumentFormat.OpenXml.Drawing.Wordprocessing;
using PIC = DocumentFormat.OpenXml.Drawing.Pictures;

namespace NewsRecapPortal.Helpers
{
    public static class PdfImageWordHelper
    {
        public static void CreateExactWordFromPdf(
            string pdfPath,
            string docxPath,
            string tempFolder,
            int dpi = 200)
        {
            Directory.CreateDirectory(tempFolder);

            using var pdfDocument = PdfDocument.Load(pdfPath);

            if (pdfDocument.PageCount == 0)
                throw new Exception("PDF has no pages.");

            var firstPageSize = pdfDocument.PageSizes[0];

            // PDF page size is in points. Word page size is in twips.
            uint pageWidthTwips = (uint)Math.Round(firstPageSize.Width * 20);
            uint pageHeightTwips = (uint)Math.Round(firstPageSize.Height * 20);

            using var wordDoc = WordprocessingDocument.Create(
                docxPath,
                WordprocessingDocumentType.Document);

            var mainPart = wordDoc.AddMainDocumentPart();
            mainPart.Document = new Document(new Body());

            var body = mainPart.Document.Body!;

            for (int pageIndex = 0; pageIndex < pdfDocument.PageCount; pageIndex++)
            {
                var pageSize = pdfDocument.PageSizes[pageIndex];

                int imageWidthPx = (int)Math.Round(pageSize.Width / 72.0 * dpi);
                int imageHeightPx = (int)Math.Round(pageSize.Height / 72.0 * dpi);

                using var image = pdfDocument.Render(
                    pageIndex,
                    imageWidthPx,
                    imageHeightPx,
                    dpi,
                    dpi,
                    PdfRenderFlags.Annotations);

                string imagePath = Path.Combine(
                    tempFolder,
                    $"page_{pageIndex + 1}.png");

                image.Save(imagePath, ImageFormat.Png);

                ImagePart imagePart = mainPart.AddImagePart(ImagePartType.Png);

                using (var stream = File.OpenRead(imagePath))
                {
                    imagePart.FeedData(stream);
                }

                string relationshipId = mainPart.GetIdOfPart(imagePart);

                long widthEmu = (long)Math.Round(pageSize.Width * 12700);
                long heightEmu = (long)Math.Round(pageSize.Height * 12700);

                body.Append(CreateImageParagraph(
                    relationshipId,
                    widthEmu,
                    heightEmu,
                    pageIndex + 1));

                if (pageIndex < pdfDocument.PageCount - 1)
                {
                    body.Append(new Paragraph(
                        new Run(
                            new Break { Type = BreakValues.Page })));
                }
            }

            body.Append(new SectionProperties(
                new PageSize
                {
                    Width = pageWidthTwips,
                    Height = pageHeightTwips
                },
                new PageMargin
                {
                    Top = 0,
                    Right = 0,
                    Bottom = 0,
                    Left = 0,
                    Header = 0,
                    Footer = 0,
                    Gutter = 0
                }));

            mainPart.Document.Save();
        }

        private static Paragraph CreateImageParagraph(
            string relationshipId,
            long widthEmu,
            long heightEmu,
            int imageId)
        {
            return new Paragraph(
                new ParagraphProperties(
                    new SpacingBetweenLines
                    {
                        Before = "0",
                        After = "0"
                    },
                    new Justification
                    {
                        Val = JustificationValues.Center
                    }),
                new Run(
                    new Drawing(
                        new DW.Inline(
                            new DW.Extent
                            {
                                Cx = widthEmu,
                                Cy = heightEmu
                            },
                            new DW.EffectExtent
                            {
                                LeftEdge = 0,
                                TopEdge = 0,
                                RightEdge = 0,
                                BottomEdge = 0
                            },
                            new DW.DocProperties
                            {
                                Id = (uint)imageId,
                                Name = $"PDF Page {imageId}"
                            },
                            new DW.NonVisualGraphicFrameDrawingProperties(
                                new A.GraphicFrameLocks
                                {
                                    NoChangeAspect = true
                                }),
                            new A.Graphic(
                                new A.GraphicData(
                                    new PIC.Picture(
                                        new PIC.NonVisualPictureProperties(
                                            new PIC.NonVisualDrawingProperties
                                            {
                                                Id = (uint)imageId,
                                                Name = $"page_{imageId}.png"
                                            },
                                            new PIC.NonVisualPictureDrawingProperties()),
                                        new PIC.BlipFill(
                                            new A.Blip
                                            {
                                                Embed = relationshipId,
                                                CompressionState = A.BlipCompressionValues.Print
                                            },
                                            new A.Stretch(
                                                new A.FillRectangle())),
                                        new PIC.ShapeProperties(
                                            new A.Transform2D(
                                                new A.Offset
                                                {
                                                    X = 0,
                                                    Y = 0
                                                },
                                                new A.Extents
                                                {
                                                    Cx = widthEmu,
                                                    Cy = heightEmu
                                                }),
                                            new A.PresetGeometry(
                                                new A.AdjustValueList())
                                            {
                                                Preset = A.ShapeTypeValues.Rectangle
                                            })))
                                {
                                    Uri = "http://schemas.openxmlformats.org/drawingml/2006/picture"
                                })))
                    {
                        DistanceFromTop = 0,
                        DistanceFromBottom = 0,
                        DistanceFromLeft = 0,
                        DistanceFromRight = 0
                    })));
        }
    }
}