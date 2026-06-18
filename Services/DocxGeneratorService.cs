using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using NewsRecapPortal.Controllers.Admin;
using NewsRecapPortal.Models.Admin.Market;
using A = DocumentFormat.OpenXml.Drawing;
using DW = DocumentFormat.OpenXml.Drawing.Wordprocessing;
using PIC = DocumentFormat.OpenXml.Drawing.Pictures;

namespace NewsRecapPortal.Services
{
    /// <summary>
    /// Builds a Word (.docx) document from a NewsRecap model using the OpenXML SDK.
    /// Layout mirrors the Playwright-generated PDF: two-column market + news layout,
    /// green-bordered tables, header logos, page-number footer, and disclaimer section.
    /// </summary>
    public class DocxGeneratorService
    {
        private readonly IWebHostEnvironment _env;
        private uint _drawingId; // unique id per inline image

        public DocxGeneratorService(IWebHostEnvironment env) => _env = env;

        // =====================================================================
        //  PUBLIC ENTRY POINT
        // =====================================================================
        public byte[] GenerateNewsRecapDocx(NewsRecap model, DateTime publishDate, string generatedTime)
        {
            _drawingId = 1;

            using var ms = new MemoryStream();
            using (var doc = WordprocessingDocument.Create(ms, WordprocessingDocumentType.Document))
            {
                var mainPart = doc.AddMainDocumentPart();
                mainPart.Document = new Document();
                var body = new Body();
                mainPart.Document.Append(body);

                // ── Header part (logos) ──────────────────────────────────────
                var headerPart = mainPart.AddNewPart<HeaderPart>();
                BuildHeaderPart(headerPart);

                // ── Footer part (Page X of Y) ────────────────────────────────
                var footerPart = mainPart.AddNewPart<FooterPart>();
                BuildFooterPart(footerPart);

                // ── Body ─────────────────────────────────────────────────────
                body.Append(MakeTitleParagraph());
                body.Append(MakeDateBar(publishDate));
                body.Append(BuildTwoColumnTable(mainPart, model, publishDate));

                foreach (var el in BuildDisclaimerSection())
                    body.Append(el);

                body.Append(MakeParagraph(
                    $"Generated on: {generatedTime} (BD Time)",
                    fontSizePt: 9, align: JustificationValues.Right));

                // ── Section properties (page size, margins, link header/footer)
                var sectPr = new SectionProperties();
                sectPr.Append(new PageSize { Width = 12240, Height = 15840 });   // Letter portrait
                sectPr.Append(new PageMargin { Top = 720, Bottom = 720, Left = 864, Right = 864, Header = 576, Footer = 360 });
                sectPr.Append(new HeaderReference { Type = HeaderFooterValues.Default, Id = mainPart.GetIdOfPart(headerPart) });
                sectPr.Append(new FooterReference { Type = HeaderFooterValues.Default, Id = mainPart.GetIdOfPart(footerPart) });
                body.Append(sectPr);

                mainPart.Document.Save();
            }
            return ms.ToArray();
        }

        // =====================================================================
        //  HEADER: LankaBangla Financial Portal logo + LBS Securities logo
        // =====================================================================
        private void BuildHeaderPart(HeaderPart hp)
        {
            var header = new Header();
            string logo1 = Path.Combine(_env.WebRootPath, "images", "Financial_Portal_Logo.png");
            string logo2 = Path.Combine(_env.WebRootPath, "images", "LBS_Logo.png");

            // 3-cell borderless table: [Logo1]  [spacer]  [Logo2]
            var tbl = new Table();
            var tblPr = new TableProperties();
            tblPr.Append(NoBorders());
            tblPr.Append(new TableWidth { Type = TableWidthUnitValues.Pct, Width = "5000" });
            tbl.Append(tblPr);

            var row = new TableRow();

            // Cell 1 – left logo
            var c1 = new TableCell();
            var tcp1 = new TableCellProperties();
            tcp1.Append(new TableCellWidth { Type = TableWidthUnitValues.Pct, Width = "2000" });
            tcp1.Append(NoTCBorders());
            c1.Append(tcp1);
            var p1 = new Paragraph();
            if (File.Exists(logo1))
            {
                var ip = hp.AddImagePart(ImagePartType.Png);
                using var fs = File.OpenRead(logo1);
                ip.FeedData(fs);
                var r = new Run();
                r.Append(MakeImage(hp.GetIdOfPart(ip), 1600000L, 560000L));
                p1.Append(r);
            }
            c1.Append(p1);

            // Cell 2 – spacer
            var c2 = new TableCell();
            var tcp2 = new TableCellProperties();
            tcp2.Append(new TableCellWidth { Type = TableWidthUnitValues.Pct, Width = "1000" });
            tcp2.Append(NoTCBorders());
            c2.Append(tcp2);
            c2.Append(new Paragraph());

            // Cell 3 – right logo (right-aligned)
            var c3 = new TableCell();
            var tcp3 = new TableCellProperties();
            tcp3.Append(new TableCellWidth { Type = TableWidthUnitValues.Pct, Width = "2000" });
            tcp3.Append(NoTCBorders());
            c3.Append(tcp3);
            var p3 = new Paragraph();
            var pPr3 = new ParagraphProperties();
            pPr3.Append(new Justification { Val = JustificationValues.Right });
            p3.Append(pPr3);
            if (File.Exists(logo2))
            {
                var ip = hp.AddImagePart(ImagePartType.Png);
                using var fs = File.OpenRead(logo2);
                ip.FeedData(fs);
                var r = new Run();
                r.Append(MakeImage(hp.GetIdOfPart(ip), 1600000L, 560000L));
                p3.Append(r);
            }
            c3.Append(p3);

            row.Append(c1, c2, c3);
            tbl.Append(row);
            header.Append(tbl);
            hp.Header = header;
            hp.Header.Save();
        }

        // =====================================================================
        //  FOOTER: centred "Page X of Y"
        // =====================================================================
        private static void BuildFooterPart(FooterPart fp)
        {
            var footer = new Footer();
            var p = new Paragraph();

            var pPr = new ParagraphProperties();
            pPr.Append(new Justification { Val = JustificationValues.Center });
            p.Append(pPr);

            // "Page "
            var r0 = new Run();
            r0.Append(new RunProperties(new FontSize { Val = "18" }));
            r0.Append(new Text("Page ") { Space = SpaceProcessingModeValues.Preserve });
            p.Append(r0);

            // PAGE field
            p.Append(FieldBegin());
            p.Append(FieldInstr(" PAGE "));
            p.Append(FieldSep());
            p.Append(FieldEnd());

            // " of "
            var r1 = new Run();
            r1.Append(new RunProperties(new FontSize { Val = "18" }));
            r1.Append(new Text(" of ") { Space = SpaceProcessingModeValues.Preserve });
            p.Append(r1);

            // NUMPAGES field
            p.Append(FieldBegin());
            p.Append(FieldInstr(" NUMPAGES "));
            p.Append(FieldSep());
            p.Append(FieldEnd());

            footer.Append(p);
            fp.Footer = footer;
            fp.Footer.Save();
        }

        // =====================================================================
        //  TITLE: "DAILY NEWS RECAP"
        // =====================================================================
        private static Paragraph MakeTitleParagraph()
        {
            var p = new Paragraph();
            var pPr = new ParagraphProperties();
            pPr.Append(new Justification { Val = JustificationValues.Center });
            pPr.Append(new SpacingBetweenLines { Before = "0", After = "40", Line = "240", LineRule = LineSpacingRuleValues.Auto });
            p.Append(pPr);

            var r = new Run();
            var rPr = new RunProperties();
            rPr.Append(new RunFonts { Ascii = "Calibri", HighAnsi = "Calibri" });
            rPr.Append(new Bold());
            rPr.Append(new Color { Val = "128137" });
            rPr.Append(new FontSize { Val = "44" }); // 22 pt
            r.Append(rPr);
            r.Append(new Text("DAILY NEWS RECAP"));
            p.Append(r);
            return p;
        }

        // =====================================================================
        //  DATE BAR: grey background, green top/bottom border
        // =====================================================================
        private static Paragraph MakeDateBar(DateTime publishDate)
        {
            var p = new Paragraph();
            var pPr = new ParagraphProperties();
            pPr.Append(new Justification { Val = JustificationValues.Right });
            pPr.Append(new ParagraphBorders(
                new TopBorder    { Val = BorderValues.Single, Color = "006400", Size = 12, Space = 0 },
                new BottomBorder { Val = BorderValues.Single, Color = "006400", Size = 12, Space = 0 }));
            pPr.Append(new Shading { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "e2e2e2" });
            pPr.Append(new SpacingBetweenLines { Before = "40", After = "40", Line = "240", LineRule = LineSpacingRuleValues.Auto });
            p.Append(pPr);

            var r = new Run();
            var rPr = new RunProperties();
            rPr.Append(new RunFonts { Ascii = "Calibri", HighAnsi = "Calibri" });
            rPr.Append(new Bold());
            rPr.Append(new FontSize { Val = "24" }); // 12 pt
            r.Append(rPr);
            r.Append(new Text(publishDate.ToString("dd MMM yyyy")));
            p.Append(r);
            return p;
        }

        // =====================================================================
        //  TWO-COLUMN TABLE
        //  Left  (48 %): all market tables
        //  Right (52 %): important news + events + IPO
        // =====================================================================
        private Table BuildTwoColumnTable(MainDocumentPart mainPart, NewsRecap model, DateTime publishDate)
        {
            var outerTbl = new Table();
            var outerPr = new TableProperties();
            outerPr.Append(NoBorders());
            outerPr.Append(new TableWidth { Type = TableWidthUnitValues.Pct, Width = "5000" });
            outerTbl.Append(outerPr);

            var row = new TableRow();

            // ── LEFT CELL ────────────────────────────────────────────────────
            var leftCell = new TableCell();
            var leftCp = new TableCellProperties();
            leftCp.Append(new TableCellWidth { Type = TableWidthUnitValues.Pct, Width = "2400" });
            leftCp.Append(new TableCellVerticalAlignment { Val = TableVerticalAlignmentValues.Top });
            leftCp.Append(NoTCBorders());
            leftCell.Append(leftCp);

            leftCell.Append(MakeSectionTitle("Market Summary"));

            if (model.MarketActivities?.Count >= 2)
                leftCell.Append(BuildIndexSummaryTable(model.MarketActivities));
            if (model.MarketActivities?.Count >= 2)
                leftCell.Append(BuildMarketActivitiesTable(model.MarketActivities, model.MarketValuation));
            if (model.MarketTurnover?.Count > 0)
                leftCell.Append(BuildTurnoverTable(model.MarketTurnover));
            if (model.MarketValuation?.Count >= 2)
                leftCell.Append(BuildMarketValuationTable(model.MarketValuation));
            if (model.CommodityPrice?.Count >= 2)
                leftCell.Append(BuildCommodityTable(model.CommodityPrice));
            if (model.ExchangeRates?.Count > 0)
                leftCell.Append(BuildExchangeRatesTable(model.ExchangeRates));

            leftCell.Append(MakeParagraph(
                "**Trailing P/E is calculated based on the latest twelve-month trailing earnings from continuing operations; " +
                "***Annualized P/E is computed using the most recent quarterly earnings; " +
                "*Changes in BPS  Source: DSE and LBS PLC Research and lankabd.com",
                fontSizePt: 7, italic: true, align: JustificationValues.Left));

            // ── RIGHT CELL ───────────────────────────────────────────────────
            var rightCell = new TableCell();
            var rightCp = new TableCellProperties();
            rightCp.Append(new TableCellWidth { Type = TableWidthUnitValues.Pct, Width = "2600" });
            rightCp.Append(new TableCellVerticalAlignment { Val = TableVerticalAlignmentValues.Top });
            rightCp.Append(NoTCBorders());
            rightCell.Append(rightCp);

            rightCell.Append(MakeSectionTitle("Important News"));

            if (model.NewsItems?.Count > 0)
            {
                var groups = model.NewsItems.GroupBy(n => n.NewsTypeName);
                foreach (var grp in groups)
                {
                    rightCell.Append(MakeNewsSectionHeader(grp.Key ?? ""));
                    foreach (var item in grp)
                    {
                        rightCell.Append(MakeParagraph(item.Title ?? "", bold: true, fontSizePt: 9));
                        if (!string.IsNullOrEmpty(item.SourceURL))
                            rightCell.Append(MakeParagraph(item.SourceURL, fontSizePt: 8, colorHex: "337ab7"));
                        if (!string.IsNullOrEmpty(item.Description))
                            rightCell.Append(MakeParagraph(
                                StripHtml(item.Description), fontSizePt: 8, align: JustificationValues.Both));
                        rightCell.Append(MakeHR());
                    }
                }
            }

            if (model.TodayEvents?.Count > 0)
                rightCell.Append(BuildTodayEventsTable(model.TodayEvents, publishDate));
            if (model.IPOList?.Count > 0)
                rightCell.Append(BuildIPOTable(model.IPOList, publishDate));

            row.Append(leftCell, rightCell);
            outerTbl.Append(row);
            return outerTbl;
        }

        // =====================================================================
        //  DATA TABLES
        // =====================================================================

        private static Table BuildIndexSummaryTable(List<TradeHistoryVM> d)
        {
            var t = StartTable("Index Summary", 5);
            t.Append(TR(TH(""), TH(d[0].TradingDate.ToString("dd-MMM-yyyy"), ra: true),
                TH(d[1].TradingDate.ToString("dd-MMM-yyyy"), ra: true), TH("Point Change", ra: true), TH("% Change", ra: true)));
            t.Append(TR(TD("DSEX"),
                TD(d[0].DSEX_Index.ToString("N2"), ra: true), TD(d[1].DSEX_Index.ToString("N2"), ra: true),
                TD((d[0].DSEX_Index - d[1].DSEX_Index).ToString("N2"), ra: true), TD($"{d[0].DSEX_Change}%", ra: true)));
            t.Append(TR(TD("DSE30"),
                TD(d[0].DS30_Index.ToString("N2"), ra: true), TD(d[1].DS30_Index.ToString("N2"), ra: true),
                TD((d[0].DS30_Index - d[1].DS30_Index).ToString("N2"), ra: true), TD($"{d[0].DS30_Change:N2}%", ra: true)));
            t.Append(TR(TD("DSES"),
                TD(d[0].DSES_Index.ToString("N2"), ra: true), TD(d[1].DSES_Index.ToString("N2"), ra: true),
                TD((d[0].DSES_Index - d[1].DSES_Index).ToString("N2"), ra: true), TD($"{d[0].DSES_Change:N2}%", ra: true)));
            return t;
        }

        private static Table BuildMarketActivitiesTable(List<TradeHistoryVM> d, List<MarketParameterVM>? v)
        {
            var t = StartTable("Market Activities", 4);
            t.Append(TR(TH(""), TH(d[0].TradingDate.ToString("dd-MMM-yyyy"), ra: true),
                TH(d[1].TradingDate.ToString("dd-MMM-yyyy"), ra: true), TH("% Change", ra: true)));

            static string Pct2(double a, double b) => b == 0 ? "0.00%" : $"{(a - b) / b * 100:N2}%";

            t.Append(TR(TD("Mkt. Turnover (BDT mn)"),
                TD(d[0].Value.ToString("N2"), ra: true), TD(d[1].Value.ToString("N2"), ra: true),
                TD(Pct2((double)d[0].Value, (double)d[1].Value), ra: true)));
            t.Append(TR(TD("Mkt. Turnover (USD mn)"),
                TD(d[0].ValueUSD.ToString("N2"), ra: true), TD(d[1].ValueUSD.ToString("N2"), ra: true),
                TD(Pct2((double)d[0].ValueUSD, (double)d[1].ValueUSD), ra: true)));
            t.Append(TR(TD("Total No. of Trade"),
                TD(d[0].Trade.ToString("N2"), ra: true), TD(d[1].Trade.ToString("N2"), ra: true),
                TD(Pct2(d[0].Trade, d[1].Trade), ra: true)));
            t.Append(TR(TD("Trade Volume (mn)"),
                TD(d[0].Volume.ToString("N2"), ra: true), TD(d[1].Volume.ToString("N2"), ra: true),
                TD(Pct2((double)d[0].Volume, (double)d[1].Volume), ra: true)));
            if (v?.Count >= 2)
                t.Append(TR(TD("Mkt. Velocity (last 22 trading)"),
                    TD(v[0].TurnoverVelocity ?? "", ra: true), TD(v[1].TurnoverVelocity ?? "", ra: true),
                    TD(v[0].TurnoverVelocity_ChangeValue ?? "", ra: true)));
            return t;
        }

        private static Table BuildTurnoverTable(List<MarketTurnoverVM> d)
        {
            var t = StartTable($"Turnover ({d[0].TradingDate:dd-MMM-yyyy})", 3);
            t.Append(TR(TH(""), TH("Turnover (mn)", ra: true), TH("% of Total Turnover", ra: true)));
            t.Append(TR(TDB("DSE Main Board (BDT mn)"), TDB(d[0].MainMarketTotalTurnover.ToString("N3"), ra: true), TDB($"{d[0].MainMarketPercentage:N2}%", ra: true)));
            const string G = "dae7da";
            t.Append(TRBG("Public",              d[0].PublicTurnover.ToString("N3"),       $"{d[0].PublicTurnoverPercentage:N2}%",  G));
            t.Append(TRBG("Block (BDT mn)",      d[0].BlockTurnover.ToString("N3"),        $"{d[0].BlockTurnoverPercentage:N2}%",   G));
            t.Append(TRBG("Mutual Fund (BDT mn)",d[0].MFTurnover.ToString("N3"),           $"{d[0].MFTurnoverPercentage:N2}%",      G));
            t.Append(TRBG("Corporate Bond (BDT mn)", d[0].CBTurnover.ToString("N3"),       $"{d[0].CBTurnoverPercentage:N2}%",      G));
            t.Append(TRBG("G-sec (BDT mn)",      d[0].GsecTotalTurnover.ToString("N3"),    $"{d[0].GsecMarketPercentage:N2}%",      G));
            t.Append(TR(TD("ATB Board (BDT mn)"), TD(d[0].AtbTurnover.ToString("N3"), ra: true),  TD($"{d[0].AtbMarketPercentage:N2}%",  ra: true)));
            t.Append(TR(TD("SME Board (BDT mn)"), TD(d[0].SmeTurnover.ToString("N3"), ra: true),  TD($"{d[0].SmeMarketPercentage:N2}%",  ra: true)));
            return t;
        }

        private static Table BuildMarketValuationTable(List<MarketParameterVM> d)
        {
            var t = StartTable("Market Valuation", 4);
            t.Append(TR(TH(""), TH(d[0].PublishDate.ToString("dd-MMM-yyyy"), ra: true), TH(d[1].PublishDate.ToString("dd-MMM-yyyy"), ra: true), TH("% Change", ra: true)));
            t.Append(TR(TD("Mkt. Capitalization (BDT bn)"), TD(Dec(d[0].MarketCap_BDT), ra: true), TD(Dec(d[1].MarketCap_BDT), ra: true), TD(d[0].MarketCap_BDT_ChangeValue ?? "", ra: true)));
            t.Append(TR(TD("Mkt. Capitalization (USD bn)"), TD(Dec(d[0].MarketCap_USD), ra: true), TD(Dec(d[1].MarketCap_USD), ra: true), TD(d[0].MarketCap_USD_ChangeValue ?? "", ra: true)));
            t.Append(TR(TD("Trailing Market P/E**"),        TD(Dec(d[0].TrailingMarketPE), ra: true), TD(Dec(d[1].TrailingMarketPE), ra: true), TD(d[0].TrailingMarketPE_ChangeValue ?? "", ra: true)));
            t.Append(TR(TD("Annualized Market P/E***"),     TD(Dec(d[0].MarketAnnualizedPE), ra: true), TD(Dec(d[1].MarketAnnualizedPE), ra: true), TD(d[0].MarketAnnualizedPE_ChangeValue ?? "", ra: true)));
            t.Append(TR(TD("Dividend Yield*"),              TD(d[0].DividendYield ?? "", ra: true), TD(d[1].DividendYield ?? "", ra: true), TD(d[0].DividendYield_ChangeValue ?? "", ra: true)));
            return t;
        }

        private static Table BuildCommodityTable(List<CommodityParameterVM> d)
        {
            var t = StartTable("Commodity Price", 4);
            t.Append(TR(TH(""), TH(d[0].PublishDate.ToString("dd-MMM-yyyy"), ra: true), TH(d[1].PublishDate.ToString("dd-MMM-yyyy"), ra: true), TH("% Change", ra: true)));
            t.Append(TR(TD("Spot Gold ($ per troy ounce)"),      TD(d[0].Spot_Gold.ToString("N2"), ra: true),      TD(d[1].Spot_Gold.ToString("N2"), ra: true),      TD(PctChg(d[0].Spot_Gold_ChangeValue, d[1].Spot_Gold), ra: true)));
            t.Append(TR(TD("ICE Brent Crude Oil ($ per barrel)"),TD(d[0].Brent_Crude_Oil.ToString("N2"), ra: true),TD(d[1].Brent_Crude_Oil.ToString("N2"), ra: true),TD(PctChg(d[0].Brent_Crude_Oil_ChangeValue, d[1].Brent_Crude_Oil), ra: true)));
            t.Append(TR(TD("ICE Cotton (\u00a2 per lb)"),         TD(d[0].ICE_Cotton.ToString("N2"), ra: true),     TD(d[1].ICE_Cotton.ToString("N2"), ra: true),     TD(PctChg(d[0].ICE_Cotton_ChangeValue, d[1].ICE_Cotton), ra: true)));
            t.Append(TR(TD("CBOT Wheat (\u00a2 per bushel)"),     TD(d[0].CBOT_Wheat.ToString("N2"), ra: true),     TD(d[1].CBOT_Wheat.ToString("N2"), ra: true),     TD(PctChg(d[0].CBOT_Wheat_ChangeValue, d[1].CBOT_Wheat), ra: true)));
            t.Append(TR(TD("ICE Sugar (\u00a2 per lb)"),          TD(d[0].ICE_Sugar.ToString("N2"), ra: true),      TD(d[1].ICE_Sugar.ToString("N2"), ra: true),      TD(PctChg(d[0].ICE_Sugar_ChangeValue, d[1].ICE_Sugar), ra: true)));
            return t;
        }

        private static Table BuildExchangeRatesTable(List<CurrencyStatisticsVM> d)
        {
            var t = StartTable("Exchange Rates", 3);
            t.Append(TR(TH("Rates in BDT"), TH("Buy", ra: true), TH("Sell", ra: true)));
            foreach (var row in d)
                t.Append(TR(TD(row.SymbolENG ?? ""), TD(row.Buy.ToString("N2"), ra: true), TD(row.Sell.ToString("N2"), ra: true)));
            return t;
        }

        private static Table BuildTodayEventsTable(List<TodayEventVM> events, DateTime dt)
        {
            var t = StartTable($"Today's Events \u2013 {dt:dd MMM yyyy}", 3);
            t.Append(TR(TH("Event"), TH("Count", ra: true), TH("Symbol")));
            foreach (var e in events)
                t.Append(TR(TD(e.EventType ?? ""), TD(e.TotalEvents.ToString(), ra: true), TD(e.Symbols ?? "")));
            return t;
        }

        private static Table BuildIPOTable(List<IPOVM> ipos, DateTime dt)
        {
            var t = StartTable($"IPOs Open on {dt:dd MMM yyyy}", 7);
            t.Append(TR(TH("Company"), TH("Board"), TH("Listing"), TH("Open"), TH("Close"), TH("Size", ra: true), TH("Offer Price", ra: true)));
            foreach (var ipo in ipos)
                t.Append(TR(
                    TD(ipo.CompanyName ?? ""), TD(ipo.Board ?? ""), TD(ipo.ListingMethod ?? ""),
                    TD(ipo.SubscriptionOpen.ToString("dd-MMM-yyyy")), TD(ipo.SubscriptionClose.ToString("dd-MMM-yyyy")),
                    TD(ipo.IPOSize.ToString(), ra: true), TD(ipo.OfferPrice.ToString(), ra: true)));
            return t;
        }

        // =====================================================================
        //  DISCLAIMER SECTION
        // =====================================================================
        private static IEnumerable<OpenXmlElement> BuildDisclaimerSection()
        {
            var list = new List<OpenXmlElement>();

            // Green top divider
            var divider = new Paragraph();
            var dPr = new ParagraphProperties();
            dPr.Append(new ParagraphBorders(
                new TopBorder { Val = BorderValues.Single, Color = "28a745", Size = 24, Space = 0 }));
            dPr.Append(new SpacingBetweenLines { Before = "40", After = "40" });
            divider.Append(dPr);
            list.Add(divider);

            list.Add(MakeParagraph("LBS PLC's Research Reports are Also Available On",
                bold: true, colorHex: "188653", fontSizePt: 13, align: JustificationValues.Center));
            list.Add(MakeParagraph("Bloomberg: LANB <GO>", fontSizePt: 9, align: JustificationValues.Center));
            list.Add(MakeParagraph(
                "LankaBangla Financial Portal: Live stock data of Dhaka Stock Exchange (DSE)",
                fontSizePt: 9, align: JustificationValues.Center));

            // "Disclaimer" heading with green shading
            var discHead = new Paragraph();
            var dhPr = new ParagraphProperties();
            dhPr.Append(new Shading { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "188653" });
            dhPr.Append(new SpacingBetweenLines { Before = "40", After = "40" });
            discHead.Append(dhPr);
            var dhRun = new Run();
            var dhRPr = new RunProperties();
            dhRPr.Append(new Bold()); dhRPr.Append(new Color { Val = "FFFFFF" });
            dhRPr.Append(new FontSize { Val = "28" }); dhRPr.Append(new RunFonts { Ascii = "Calibri", HighAnsi = "Calibri" });
            dhRun.Append(dhRPr);
            dhRun.Append(new Text("  Disclaimer"));
            discHead.Append(dhRun);
            list.Add(discHead);

            list.Add(MakeParagraph(
                "This document (\"the Report\") is published by LankaBangla Securities PLC (\"LBS PLC\") for information only for its clients. " +
                "All Information and analyses in this Report have been compiled from and analyzed on the basis of LBS PLC's own research of publicly available documentation and information. " +
                "LBS PLC has prepared the Report solely for informational purposes and it is consistent with the Rules and Regulations of SEC. " +
                "The information provided in the Report is not intended to, and does not encompass all the factors to be considered in a best execution analysis and related order routing determinations. " +
                "LBS PLC does not represent, warrant, or guarantee that the Report is accurate. LBS PLC disclaims liability for any direct, indirect, punitive, special, consequential, or incidental damages related to the Report or the use of the Report. " +
                "The information and data provided herein is the exclusive property of LBS PLC and cannot be redistributed in any form or manner without the prior written consent of LBS PLC. " +
                "This disclaimer applies to the Report in its entirety, irrespective of whether the Report is used or viewed in whole or in part.",
                fontSizePt: 9, align: JustificationValues.Both));

            list.Add(BuildDeptContactsTable());
            list.Add(MakeHR());
            list.Add(MakeParagraph("LankaBangla Securities PLC", bold: true, colorHex: "008000", fontSizePt: 9, align: JustificationValues.Center));
            list.Add(MakeParagraph("Capital Market Research Department (CMRD)", bold: true, fontSizePt: 9, align: JustificationValues.Center));
            list.Add(MakeParagraph("Corporate Office: A.A. Bhaban (Level-6), 23 Motijheel C/A, Dhaka-1000", fontSizePt: 9, align: JustificationValues.Center));
            list.Add(MakeParagraph("Phone: +880-2-9513794 (Ext-118)  |  Fax: +880-2-9563902", fontSizePt: 9, align: JustificationValues.Center));
            list.Add(MakeParagraph("Website: www.lbsbd.com  |  Email: research@lbsbd.com", fontSizePt: 9, align: JustificationValues.Center));
            return list;
        }

        private static Table BuildDeptContactsTable()
        {
            var tbl = new Table();
            var pr = new TableProperties();
            pr.Append(NoBorders());
            pr.Append(new TableWidth { Type = TableWidthUnitValues.Pct, Width = "5000" });
            tbl.Append(pr);

            var row = new TableRow();
            row.Append(MakeDeptCell("RESEARCH DEPARTMENT",
                new[] { "Capital Market Research Department (CMRD)" },
                new[] { "research@lbsbd.com" }));
            row.Append(MakeDeptCell("FINANCIAL CONTENT MANAGEMENT",
                new[] { "www.lankabd.com" },
                new[] { "portal@lbsbd.com" }));
            row.Append(MakeDeptCell("INSTITUTIONAL & FOREIGN TRADE",
                new[] { "Rehan Muhammad", "Head of Institutional & Foreign Trade" },
                new[] { "rehan@lbsbd.com", "rmuhammad1@bloomberg.net" }));
            tbl.Append(row);
            return tbl;
        }

        private static TableCell MakeDeptCell(string title, string[] bodyLines, string[] contacts)
        {
            var tc = new TableCell();
            var tcp = new TableCellProperties();
            tcp.Append(new TableCellWidth { Type = TableWidthUnitValues.Pct, Width = "1666" });
            tcp.Append(new TableCellBorders(
                new LeftBorder   { Val = BorderValues.Single, Color = "008000", Size = 6, Space = 4 },
                new TopBorder    { Val = BorderValues.None },
                new BottomBorder { Val = BorderValues.None },
                new RightBorder  { Val = BorderValues.None },
                new InsideHorizontalBorder { Val = BorderValues.None },
                new InsideVerticalBorder   { Val = BorderValues.None }));
            tc.Append(tcp);

            tc.Append(MakeParagraph(title, bold: true, colorHex: "008000", fontSizePt: 8));
            foreach (var line in bodyLines)
                tc.Append(MakeParagraph(line, fontSizePt: 8));
            foreach (var c in contacts)
                tc.Append(MakeParagraph(c, fontSizePt: 8, colorHex: "337ab7"));
            return tc;
        }

        // =====================================================================
        //  TABLE FACTORY HELPERS
        // =====================================================================

        /// <summary>Creates a Table with green borders and a dark-green caption row.</summary>
        private static Table StartTable(string caption, int colSpan)
        {
            var tbl = new Table();
            var pr = new TableProperties();
            pr.Append(new TableBorders(
                new TopBorder    { Val = BorderValues.Single, Color = "006400", Size = 4, Space = 0 },
                new BottomBorder { Val = BorderValues.Single, Color = "006400", Size = 4, Space = 0 },
                new LeftBorder   { Val = BorderValues.Single, Color = "006400", Size = 4, Space = 0 },
                new RightBorder  { Val = BorderValues.Single, Color = "006400", Size = 4, Space = 0 },
                new InsideHorizontalBorder { Val = BorderValues.Single, Color = "006400", Size = 4, Space = 0 },
                new InsideVerticalBorder   { Val = BorderValues.None }));
            pr.Append(new TableWidth { Type = TableWidthUnitValues.Pct, Width = "5000" });
            tbl.Append(pr);

            // Caption row: dark-green background, white bold text, spanning all columns
            var capRow = new TableRow();
            var capCell = new TableCell();
            var capTcp = new TableCellProperties();
            capTcp.Append(new GridSpan { Val = colSpan });
            capTcp.Append(new Shading { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "0d6400" });
            capCell.Append(capTcp);
            var capP = new Paragraph();
            var capPPr = new ParagraphProperties();
            capPPr.Append(new SpacingBetweenLines { Before = "0", After = "0", Line = "240", LineRule = LineSpacingRuleValues.Auto });
            capP.Append(capPPr);
            var capR = new Run();
            var capRPr = new RunProperties();
            capRPr.Append(new Bold()); capRPr.Append(new Color { Val = "FFFFFF" });
            capRPr.Append(new FontSize { Val = "16" });   // 8 pt
            capRPr.Append(new RunFonts { Ascii = "Calibri", HighAnsi = "Calibri" });
            capR.Append(capRPr);
            capR.Append(new Text(caption));
            capP.Append(capR);
            capCell.Append(capP);
            capRow.Append(capCell);
            tbl.Append(capRow);

            return tbl;
        }

        private static TableRow TR(params TableCell[] cells)
        {
            var row = new TableRow();
            foreach (var c in cells) row.Append(c);
            return row;
        }

        /// <summary>Pale-green background row (turnover sub-rows).</summary>
        private static TableRow TRBG(string label, string val, string pct, string bg)
            => TR(TD(label, bg: bg), TD(val, ra: true, bg: bg), TD(pct, ra: true, bg: bg));

        /// <summary>Table Header cell – light-green background, bold 7pt.</summary>
        private static TableCell TH(string text, bool ra = false)
        {
            var tc = new TableCell();
            var tcp = new TableCellProperties();
            tcp.Append(new Shading { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "e9f6e9" });
            tc.Append(tcp);

            var p = new Paragraph();
            var pPr = new ParagraphProperties();
            pPr.Append(new Justification { Val = ra ? JustificationValues.Right : JustificationValues.Left });
            pPr.Append(new SpacingBetweenLines { Before = "0", After = "0", Line = "240", LineRule = LineSpacingRuleValues.Auto });
            p.Append(pPr);

            var r = new Run();
            var rPr = new RunProperties();
            rPr.Append(new Bold());
            rPr.Append(new FontSize { Val = "14" }); // 7 pt
            rPr.Append(new RunFonts { Ascii = "Calibri", HighAnsi = "Calibri" });
            r.Append(rPr);
            r.Append(new Text(text) { Space = SpaceProcessingModeValues.Preserve });
            p.Append(r);
            tc.Append(p);
            return tc;
        }

        /// <summary>Table Data cell – 8pt text, optional right-align or background.</summary>
        private static TableCell TD(string text, bool ra = false, string? bg = null, bool bold = false)
        {
            var tc = new TableCell();
            if (bg != null)
            {
                var tcp = new TableCellProperties();
                tcp.Append(new Shading { Val = ShadingPatternValues.Clear, Color = "auto", Fill = bg });
                tc.Append(tcp);
            }
            var p = new Paragraph();
            var pPr = new ParagraphProperties();
            pPr.Append(new Justification { Val = ra ? JustificationValues.Right : JustificationValues.Left });
            pPr.Append(new SpacingBetweenLines { Before = "0", After = "0", Line = "240", LineRule = LineSpacingRuleValues.Auto });
            p.Append(pPr);
            var r = new Run();
            var rPr = new RunProperties();
            rPr.Append(new FontSize { Val = "16" }); // 8 pt
            rPr.Append(new RunFonts { Ascii = "Calibri", HighAnsi = "Calibri" });
            if (bold) rPr.Append(new Bold());
            r.Append(rPr);
            r.Append(new Text(text) { Space = SpaceProcessingModeValues.Preserve });
            p.Append(r);
            tc.Append(p);
            return tc;
        }

        /// <summary>Bold table data cell.</summary>
        private static TableCell TDB(string text, bool ra = false) => TD(text, ra: ra, bold: true);

        // =====================================================================
        //  PARAGRAPH HELPERS
        // =====================================================================

        private static Paragraph MakeParagraph(
        string text,
        bool bold = false,
        string? colorHex = null,
        int fontSizePt = 9,
        JustificationValues? align = null,
        bool italic = false)
        {
            var p = new Paragraph();

            var pPr = new ParagraphProperties();
            pPr.Append(new Justification
            {
                Val = align ?? JustificationValues.Left
            });

            pPr.Append(new SpacingBetweenLines
            {
                Before = "0",
                After = "40",
                Line = "240",
                LineRule = LineSpacingRuleValues.Auto
            });

            p.Append(pPr);

            var r = new Run();
            var rPr = new RunProperties();

            rPr.Append(new RunFonts
            {
                Ascii = "Calibri",
                HighAnsi = "Calibri"
            });

            rPr.Append(new FontSize
            {
                Val = (fontSizePt * 2).ToString()
            });

            if (bold)
                rPr.Append(new Bold());

            if (italic)
                rPr.Append(new Italic());

            if (colorHex != null)
                rPr.Append(new Color { Val = colorHex });

            r.Append(rPr);

            r.Append(new Text(text)
            {
                Space = SpaceProcessingModeValues.Preserve
            });

            p.Append(r);

            return p;
        }

        private static Paragraph MakeSectionTitle(string text)
        {
            var p = new Paragraph();
            var pPr = new ParagraphProperties();
            pPr.Append(new Justification { Val = JustificationValues.Left });
            pPr.Append(new Shading { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "f9f9f9" });
            pPr.Append(new SpacingBetweenLines { Before = "40", After = "40", Line = "240", LineRule = LineSpacingRuleValues.Auto });
            p.Append(pPr);
            var r = new Run();
            var rPr = new RunProperties();
            rPr.Append(new Bold());
            rPr.Append(new FontSize { Val = "24" }); // 12 pt
            rPr.Append(new RunFonts { Ascii = "Calibri", HighAnsi = "Calibri" });
            r.Append(rPr);
            r.Append(new Text(text));
            p.Append(r);
            return p;
        }

        private static Paragraph MakeNewsSectionHeader(string text)
        {
            var p = new Paragraph();
            var pPr = new ParagraphProperties();
            pPr.Append(new Shading { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "e9f6e9" });
            pPr.Append(new SpacingBetweenLines { Before = "40", After = "40", Line = "240", LineRule = LineSpacingRuleValues.Auto });
            p.Append(pPr);
            var r = new Run();
            var rPr = new RunProperties();
            rPr.Append(new Bold());
            rPr.Append(new Color { Val = "006400" });
            rPr.Append(new FontSize { Val = "28" }); // 14 pt
            rPr.Append(new RunFonts { Ascii = "Calibri", HighAnsi = "Calibri" });
            r.Append(rPr);
            r.Append(new Text(text));
            p.Append(r);
            return p;
        }

        private static Paragraph MakeHR()
        {
            var p = new Paragraph();
            var pPr = new ParagraphProperties();
            pPr.Append(new ParagraphBorders(
                new BottomBorder { Val = BorderValues.Single, Color = "cccccc", Size = 4, Space = 0 }));
            pPr.Append(new SpacingBetweenLines { Before = "20", After = "20" });
            p.Append(pPr);
            return p;
        }

        // =====================================================================
        //  BORDER HELPERS
        // =====================================================================
        private static TableBorders NoBorders() => new TableBorders(
            new TopBorder    { Val = BorderValues.None },
            new BottomBorder { Val = BorderValues.None },
            new LeftBorder   { Val = BorderValues.None },
            new RightBorder  { Val = BorderValues.None },
            new InsideHorizontalBorder { Val = BorderValues.None },
            new InsideVerticalBorder   { Val = BorderValues.None });

        private static TableCellBorders NoTCBorders() => new TableCellBorders(
            new TopBorder    { Val = BorderValues.None },
            new BottomBorder { Val = BorderValues.None },
            new LeftBorder   { Val = BorderValues.None },
            new RightBorder  { Val = BorderValues.None },
            new InsideHorizontalBorder { Val = BorderValues.None },
            new InsideVerticalBorder   { Val = BorderValues.None });

        // =====================================================================
        //  FOOTER FIELD HELPERS
        // =====================================================================
        private static Run FieldBegin() => new Run(new FieldChar { FieldCharType = FieldCharValues.Begin });
        private static Run FieldInstr(string code) => new Run(new FieldCode(code) { Space = SpaceProcessingModeValues.Preserve });
        private static Run FieldSep()  => new Run(new FieldChar { FieldCharType = FieldCharValues.Separate });
        private static Run FieldEnd()  => new Run(new FieldChar { FieldCharType = FieldCharValues.End });

        // =====================================================================
        //  INLINE IMAGE (for header logos)
        // =====================================================================
        private Drawing MakeImage(string relId, long wEmu, long hEmu)
        {
            uint id = _drawingId++;
            return new Drawing(
                new DW.Inline(
                    new DW.Extent { Cx = wEmu, Cy = hEmu },
                    new DW.EffectExtent { LeftEdge = 0L, TopEdge = 0L, RightEdge = 0L, BottomEdge = 0L },
                    new DW.DocProperties { Id = id, Name = $"img{id}" },
                    new DW.NonVisualGraphicFrameDrawingProperties(
                        new A.GraphicFrameLocks { NoChangeAspect = true }),
                    new A.Graphic(
                        new A.GraphicData(
                            new PIC.Picture(
                                new PIC.NonVisualPictureProperties(
                                    new PIC.NonVisualDrawingProperties { Id = 0U, Name = $"pic{id}" },
                                    new PIC.NonVisualPictureDrawingProperties()),
                                new PIC.BlipFill(
                                    new A.Blip { Embed = relId },
                                    new A.Stretch(new A.FillRectangle())),
                                new PIC.ShapeProperties(
                                    new A.Transform2D(
                                        new A.Offset { X = 0L, Y = 0L },
                                        new A.Extents { Cx = wEmu, Cy = hEmu }),
                                    new A.PresetGeometry(
                                        new A.AdjustValueList()) { Preset = A.ShapeTypeValues.Rectangle })))
                        { Uri = "http://schemas.openxmlformats.org/drawingml/2006/picture" }))
                { DistanceFromTop = 0U, DistanceFromBottom = 0U, DistanceFromLeft = 0U, DistanceFromRight = 0U });
        }

        // =====================================================================
        //  NUMERIC UTILITIES
        // =====================================================================
        private static string Dec(string? v)
            => string.IsNullOrEmpty(v) ? "" : decimal.TryParse(v, out var d) ? d.ToString("N2") : v;

        private static string PctChg(decimal change, decimal prev)
            => prev == 0 ? "0.00%" : $"{change / prev * 100:N2}%";

        private static string StripHtml(string html)
            => string.IsNullOrEmpty(html)
                ? ""
                : System.Text.RegularExpressions.Regex.Replace(html, "<[^>]+>", " ").Trim();
    }
}
