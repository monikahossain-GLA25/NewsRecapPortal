using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.Data.SqlClient;
using Microsoft.Playwright;
using NewsRecapPortal.Helpers;
using NewsRecapPortal.Models.Admin.Market;
using NewsRecapPortal.Services;
using System.Data;
using System.Diagnostics;


using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Globalization;



namespace NewsRecapPortal.Controllers.Admin
{
    //[AutoValidateAntiforgeryToken]
    public class AdminNewsRecapController : BaseController
    {
		private readonly ISPService _sp;


      
        private readonly IWebHostEnvironment _env;          

        public AdminNewsRecapController(
            ISPService sp,
            IWebHostEnvironment env,                        
            ICompositeViewEngine viewEngine)
            : base(viewEngine)
        {
            _sp = sp;
            _env = env;                                   
        }

        [HttpGet]
		public IActionResult Index(DateTime? publishDate)
		{
			if (publishDate == null) publishDate = DateTime.Today;
			var objNewsRecap = new NewsRecap
			{
				NewsItems = GetNewsItems(publishDate),
				MarketActivities = GetTradeStatisitcsHistory(publishDate),
				MarketValuation = GetLatestMarketOverview(publishDate),
				CommodityPrice = GetLatestCommodityStatistics(publishDate),
				ExchangeRates = GetLatestCurrencyStatistics(publishDate),
				MarketTurnover = GetMarketTurnoverAsync(publishDate),
				TodayEvents = GetTodayEventsAsync(publishDate),
				IPOList = GetIPOListAsync(publishDate)
			};
			ViewBag.PublishDate = publishDate;

			return View(objNewsRecap);
		}

		[HttpPost]
		public IActionResult Preview(DateTime publishDate, List<NewsItemVM> editedItems)
		{
			if (editedItems == null || !editedItems.Any())
				return Content("No items to preview.");

            //  Filter only checked news
            var selectedItems = editedItems.Where(n => n.IsSelected).ToList();

            //TempData["SelectedNews"] =
            //    Newtonsoft.Json.JsonConvert.SerializeObject(selectedItems);

            //TempData.Keep("SelectedNews");

            if (!selectedItems.Any())
				return Content("No news items selected for preview.");

			var objNewsRecap = new NewsRecap
			{
				NewsItems = selectedItems,
				MarketActivities = GetTradeStatisitcsHistory(publishDate),
				MarketValuation = GetLatestMarketOverview(publishDate),
				CommodityPrice = GetLatestCommodityStatistics(publishDate),
				ExchangeRates = GetLatestCurrencyStatistics(publishDate),
				MarketTurnover = GetMarketTurnoverAsync(publishDate),
				TodayEvents = GetTodayEventsAsync(publishDate),
				IPOList = GetIPOListAsync(publishDate)
			};


            //timeformat
            var bdTime = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(
                DateTime.UtcNow,
                "Bangladesh Standard Time"
            ).ToString("dd MMM yyyy HH:mm");

            ViewBag.GeneratedTime = bdTime;

            ViewBag.PublishDate = publishDate;

            return View(objNewsRecap);

        
		}


		[IgnoreAntiforgeryToken]
		[AllowAnonymous]
        [HttpPost]
        public async Task<IResult> GeneratePDF([FromBody] HtmlRequest request, [FromServices] PlaywrightService pwService)
        {
            try
            {
                if (!pwService.IsInitialized)
                    await pwService.InitializeAsync();

                // Access HttpContext directly via ControllerBase
                var cancellationToken = HttpContext.RequestAborted;                
				using (await pwService.AcquireAsync(cancellationToken))
				{
					var browser = pwService.Browser;

					await using var context = await browser.NewContextAsync(new() { BypassCSP = true });
					var page = await context.NewPageAsync();
					await page.SetViewportSizeAsync(1920, 1080);

					// Set HTML heading  content (FAILED _)
					await page.SetContentAsync(request.Html);
					//             string firstPageHeader = @"
					//<div style='

					//	text-align:center;


					//'>
					//	<span style='
					//		font-size:20pt;
					//		font-weight:bold;
					//		color:#006400;


					//	'>
					//		DAILY NEWS RECAP
					//	</span>
					//</div>
					//";

					//string firstPageHeader = @"
				 // <!-- Middle heading  -->
					//	<div style='flex:1; text-align:center;'>
					//		<span style='font-size:15pt; color:#128137; font-weight:bold; line-height:1;'>
					//			DAILY NEWS RECAP
					//		</span>
					//	</div>
					//";
					//request.Html = firstPageHeader + request.Html;

					await page.SetContentAsync(request.Html, new PageSetContentOptions
                    {
                        WaitUntil = WaitUntilState.DOMContentLoaded
                    });

                    await page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
					await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
					await page.WaitForFunctionAsync("document.fonts.ready");

					// External CSS
					//await page.AddStyleTagAsync(new PageAddStyleTagOptions { Url = request.Url });
					var globalCSS = string.Format(" body [font-size: {0}pt;] @page [size: {1} {2}; margin: 1.0in 0.6in 0.7in 0.6in;] ", request.FontSize, request.Format, request.Orientation).Replace("[", "{").Replace("]", "}");

					// CONTROL PARAGRAPH SPACING
					await page.AddStyleTagAsync(new PageAddStyleTagOptions { Content = globalCSS + request.Style });

					// Small delay for layout stability (important!)
					await page.WaitForTimeoutAsync(1000);

					//Base64 logos for reliable header rendering

				   string logo1 = Convert.ToBase64String(System.IO.File.ReadAllBytes(Path.Combine("wwwroot", "images", "Financial_Portal_Logo.png")));
                    var root = Directory.GetCurrentDirectory();
                    string logo2 = Convert.ToBase64String(
                        System.IO.File.ReadAllBytes(Path.Combine(root, "wwwroot", "images", "LBS_Logo.png"))
                    );
                    string headerHtml = $@"

					<div style='width:100%;display:flex; justify-content:space-between;align-items:center;'>
						<img src='data:image/png;base64,{logo1}' style='height:55px; object-fit:contain; margin-left:0.55in;' />
						<!--<h1 style='margin-left:0.6in;margin-top:0.3in;color: #006400;font-weight: bold;font-size:20pt;'>DAILY NEWS RECAP</h1>-->
					   

						<div style='height:55px; object-fit:contain;'></div>
						<img src='data:image/png;base64,{logo2}' style='height:55px; object-fit:contain;margin-right:0.55in;margin-top:0.1in;' />
						</div>
					</div>					
					";

					string footerHtml = @"
					<div style='width:100%; font-size:10px; text-align:center; color:#444;'>
						Page <span class='pageNumber'></span> of <span class='totalPages'></span>
					</div>";
      
                    // Generate PDF
                    var pdfBytes = await page.PdfAsync(new() { PrintBackground = true, DisplayHeaderFooter = true, PreferCSSPageSize = true, HeaderTemplate = headerHtml, FooterTemplate = footerHtml });
					await context.CloseAsync();

					return Results.File(pdfBytes, "application/pdf", $"NewsRecap_{DateTime.Now:yyyyMMdd}.pdf");
				}
            }
            catch (OperationCanceledException)
            {
                // Client disconnected or request canceled
                return Results.Problem("PDF generation canceled by client.", statusCode: 499); // 499 = client closed request
            }
            catch (Exception ex)
            {
                return Results.Problem(ex.Message);
            }
        }


        private string GetLibreOfficePath()
        {
            if (OperatingSystem.IsWindows())
            {
                string path = @"C:\Program Files\LibreOffice\program\soffice.exe";

                if (!System.IO.File.Exists(path))
                {
                    throw new FileNotFoundException(
                        "LibreOffice not found. Install LibreOffice first. Expected path: " + path);
                }

                return path;
            }

            return "libreoffice";
        }

       // [HttpPost]
       // [IgnoreAntiforgeryToken]
       // [AllowAnonymous]
       // public async Task<IActionResult> DownloadWord(
       //[FromBody] HtmlRequest request,
       //[FromServices] PlaywrightService pwService)
       // {
       //     string tempFolder = string.Empty;

       //     try
       //     {
       //         tempFolder = Path.Combine(
       //             Path.GetTempPath(),
       //             "NewsRecap_" + Guid.NewGuid().ToString("N"));

       //         Directory.CreateDirectory(tempFolder);

       //         string pdfPath = Path.Combine(tempFolder, "news-recap.pdf");
       //         string docxPath = Path.Combine(tempFolder, "news-recap.docx");
       //         string libreOfficeProfile = Path.Combine(tempFolder, "lo-profile");

       //         // 1. Generate same PDF as Download PDF button
       //         byte[] pdfBytes = await BuildPdfBytesAsync(request, pwService);

       //         await System.IO.File.WriteAllBytesAsync(
       //             pdfPath,
       //             pdfBytes,
       //             HttpContext.RequestAborted);

       //         // 2. Convert generated PDF to DOCX using LibreOffice headless
       //         await LibreOfficeHelper.ConvertPdfToDocxAsync(
       //             pdfPath,
       //             tempFolder,
       //             libreOfficeProfile,
       //             HttpContext.RequestAborted);

       //         if (!System.IO.File.Exists(docxPath))
       //             throw new Exception("DOCX file was not generated.");

       //         byte[] docxBytes = await System.IO.File.ReadAllBytesAsync(
       //             docxPath,
       //             HttpContext.RequestAborted);

       //         var bdDate = TimeZoneInfo
       //             .ConvertTimeBySystemTimeZoneId(
       //                 DateTime.UtcNow,
       //                 "Bangladesh Standard Time")
       //             .ToString("dd MMM yyyy");

       //         return File(
       //             docxBytes,
       //             "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
       //             $"LBS PLC Daily News Recap {bdDate}.docx");
       //     }
       //     catch (Exception ex)
       //     {
       //         return StatusCode(
       //             500,
       //             "Word generation failed: " + ex.Message);
       //     }
       //     finally
       //     {
       //         try
       //         {
       //             if (!string.IsNullOrWhiteSpace(tempFolder) &&
       //                 Directory.Exists(tempFolder))
       //             {
       //                 Directory.Delete(tempFolder, recursive: true);
       //             }
       //         }
       //         catch
       //         {
       //             // Ignore cleanup errors
       //         }
       //     }
       // }

        [HttpPost]
        [IgnoreAntiforgeryToken]
        [AllowAnonymous]
        [RequestSizeLimit(100_000_000)]
        public async Task<IActionResult> ConvertPdfToWord([FromForm] IFormFile pdfFile)
        {
            string tempFolder = string.Empty;

            try
            {
                if (pdfFile == null || pdfFile.Length == 0)
                    return BadRequest("PDF file was not received.");

                tempFolder = Path.Combine(
                    Path.GetTempPath(),
                    "PdfToWord_" + Guid.NewGuid().ToString("N"));

                Directory.CreateDirectory(tempFolder);

                string pdfPath = Path.Combine(tempFolder, "preview.pdf");
                string docxPath = Path.Combine(tempFolder, "preview.docx");
                string userProfile = Path.Combine(tempFolder, "lo-profile");

                Directory.CreateDirectory(userProfile);

                await using (var stream = new FileStream(pdfPath, FileMode.Create))
                {
                    await pdfFile.CopyToAsync(stream, HttpContext.RequestAborted);
                }

                string libreOffice = GetLibreOfficePath();

                string profileUri = "file:///" +
                    userProfile.Replace("\\", "/").TrimEnd('/');

                var psi = new ProcessStartInfo
                {
                    FileName = libreOffice,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                psi.ArgumentList.Add("--headless");
                psi.ArgumentList.Add("--nologo");
                psi.ArgumentList.Add("--norestore");
                psi.ArgumentList.Add("--nofirststartwizard");
                psi.ArgumentList.Add($"-env:UserInstallation={profileUri}");

                // PDF import
                psi.ArgumentList.Add("--infilter=writer_pdf_import");

                // PDF → DOCX
                psi.ArgumentList.Add("--convert-to");
                psi.ArgumentList.Add("docx:Office Open XML Text");

                psi.ArgumentList.Add(pdfPath);
                psi.ArgumentList.Add("--outdir");
                psi.ArgumentList.Add(tempFolder);

                using var process = Process.Start(psi);

                if (process == null)
                    return StatusCode(500, "LibreOffice process could not start.");

                string stdout = await process.StandardOutput.ReadToEndAsync();
                string stderr = await process.StandardError.ReadToEndAsync();

                await process.WaitForExitAsync(HttpContext.RequestAborted);

                if (!System.IO.File.Exists(docxPath))
                {
                    return StatusCode(
                        500,
                        $"LibreOffice did not create DOCX. ExitCode: {process.ExitCode}. Output: {stdout}. Error: {stderr}");
                }

                // Important fix:
                // LibreOffice PDF-to-DOCX creates large white cover rectangles.
                // They hide the text in Word. Remove only those blank full-page covers.
                RemoveLibreOfficeWhiteCoverShapes(docxPath);

                byte[] docxBytes = await System.IO.File.ReadAllBytesAsync(
                    docxPath,
                    HttpContext.RequestAborted);

                return File(
                    docxBytes,
                    "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                    "LBS PLC Daily News Recap.docx");
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Word conversion failed: " + ex.Message);
            }
            finally
            {
                try
                {
                    if (!string.IsNullOrWhiteSpace(tempFolder) &&
                        Directory.Exists(tempFolder))
                    {
                        Directory.Delete(tempFolder, recursive: true);
                    }
                }
                catch
                {
                    
                }
            }
        }



        private static void RemoveLibreOfficeWhiteCoverShapes(string docxPath)
        {
            string tempPath = docxPath + ".tmp";

            if (System.IO.File.Exists(tempPath))
                System.IO.File.Delete(tempPath);

            System.IO.File.Copy(docxPath, tempPath, overwrite: true);

            using (var archive = ZipFile.Open(tempPath, ZipArchiveMode.Update))
            {
                var xmlEntryNames = archive.Entries
                    .Where(e =>
                        e.FullName.Equals("word/document.xml", StringComparison.OrdinalIgnoreCase) ||
                        Regex.IsMatch(e.FullName, @"^word/(header|footer)\d+\.xml$", RegexOptions.IgnoreCase))
                    .Select(e => e.FullName)
                    .ToList();

                foreach (string entryName in xmlEntryNames)
                {
                    var entry = archive.GetEntry(entryName);
                    if (entry == null)
                        continue;

                    string xml;

                    using (var reader = new StreamReader(entry.Open(), Encoding.UTF8))
                    {
                        xml = reader.ReadToEnd();
                    }

                    string cleanedXml = RemoveWhitePageCoverShapesFromXml(xml);

                    if (cleanedXml == xml)
                        continue;

                    entry.Delete();

                    var newEntry = archive.CreateEntry(entryName, CompressionLevel.Optimal);

                    using (var writer = new StreamWriter(newEntry.Open(), new UTF8Encoding(false)))
                    {
                        writer.Write(cleanedXml);
                    }
                }
            }

            System.IO.File.Delete(docxPath);
            System.IO.File.Move(tempPath, docxPath);
        }

        private static string RemoveWhitePageCoverShapesFromXml(string xml)
        {
            var pictRegex = new Regex(
                @"<w:pict>\s*<v:shape\b(?<attrs>[^>]*)>[\s\S]*?</v:shape>\s*</w:pict>",
                RegexOptions.IgnoreCase | RegexOptions.Compiled);

            return pictRegex.Replace(xml, match =>
            {
                string block = match.Value;
                string attrs = match.Groups["attrs"].Value;

                bool isWhiteShape =
                    attrs.Contains("fillcolor=\"white\"", StringComparison.OrdinalIgnoreCase) ||
                    attrs.Contains("fillcolor=\"#ffffff\"", StringComparison.OrdinalIgnoreCase) ||
                    attrs.Contains("fillcolor=\"#fff\"", StringComparison.OrdinalIgnoreCase);

                if (!isWhiteShape)
                    return block;

    
                if (block.Contains("<v:imagedata", StringComparison.OrdinalIgnoreCase))
                    return block;

    
                if (block.Contains("<v:textbox", StringComparison.OrdinalIgnoreCase))
                    return block;

                string style = GetAttributeValue(attrs, "style");

                double widthPt = GetPointValueFromStyle(style, "width");
                double heightPt = GetPointValueFromStyle(style, "height");

                if (widthPt >= 400 && heightPt >= 500)
                    return string.Empty;

                return block;
            });
        }

        private static string GetAttributeValue(string attrs, string attributeName)
        {
            var match = Regex.Match(
                attrs,
                attributeName + "\\s*=\\s*\"(?<value>[^\"]*)\"",
                RegexOptions.IgnoreCase);

            return match.Success ? match.Groups["value"].Value : string.Empty;
        }

        private static double GetPointValueFromStyle(string style, string propertyName)
        {
            var match = Regex.Match(
                style,
                @"(?:^|;)\s*" + Regex.Escape(propertyName) + @"\s*:\s*(?<value>[0-9.]+)pt",
                RegexOptions.IgnoreCase);

            if (!match.Success)
                return 0;

            if (double.TryParse(
                match.Groups["value"].Value,
                NumberStyles.Any,
                CultureInfo.InvariantCulture,
                out double value))
            {
                return value;
            }

            return 0;
        }


        #region Private Method(s)
        private IList<NewsItemVM> GetNewsItems(DateTime? publishDate)
		{
			string sqlText = @"SELECT NI.Id, NI.Title, Ni.SourceName, NI.SourceURL, NI.Description, Ni.NewsDateTime, NT.NewsTypeName
								 FROM NewsItem NI
								INNER JOIN NewsType NT ON NI.NewsTypeId = NT.Id
								WHERE CAST(NI.NewsDateTime as DATE) = CAST(@PublishDate as DATE)
								ORDER BY NI.NewsTypeId, NI.NewsDateTime, NI.Id; ";

			var paramList = new List<SqlParameter>();
			paramList.Add(new SqlParameter("@PublishDate", publishDate?.ToString("yyyy-MM-dd")));
			return _sp.GetDataFromQuery<NewsItemVM>(sqlText, paramList);
		}

		/// <summary>
		/// Market Valuation
		/// </summary>
		/// <returns></returns>
		private List<MarketParameterVM> GetLatestMarketOverview(DateTime? publishDate)
		{
			string sqlText = @";WITH MarketData AS (
									SELECT mv.CategoryId,
										pc.CategoryName,
										CAST(mv.PublishDate as DATE) PublishDate,
										mv.CategoryValue,																			   
										mv.ChangeValue as Change

									FROM MarketOverview mv with(nolock)    
									INNER JOIN ProjectCategory pc with(nolock) ON mv.CategoryId = pc.Id 
									INNER JOIN (SELECT TOP (2) PublishDate FROM MarketOverview with(nolock) WHERE PublishDate < CAST(@PublishDate as DATE)  GROUP BY publishDate ORDER BY publishDate DESC) as b ON b.publishDate = mv.publishDate
									WHERE pc.IsActive = 1  AND mv.ExchangeID= 1
									  AND CategoryId IN (1,2,6,8,9,10033)
								),
								PivotPoints AS
								(
									SELECT PublishDate, [1] AS MarketAnnualizedPE, [2] as TurnoverVelocity, [6] as DividendYield, [8] as MarketCap_BDT, [9] as MarketCap_USD, [10033] AS TrailingMarketPE
									FROM (SELECT PublishDate, CategoryId,CategoryValue FROM MarketData) AS src
									PIVOT (MAX(CategoryValue) FOR CategoryId IN ([1],[2],[6],[8],[9],[10033])) AS p
								),
								PivotChange AS
								(
									SELECT PublishDate, [1] AS MarketAnnualizedPE_ChangeValue, [2] as TurnoverVelocity_ChangeValue, [6] as DividendYield_ChangeValue, [8] as MarketCap_BDT_ChangeValue, [9] as MarketCap_USD_ChangeValue, [10033] AS TrailingMarketPE_ChangeValue
									FROM (SELECT PublishDate, CategoryId,Change FROM MarketData) AS src
									PIVOT (MAX(Change) FOR CategoryId IN ([1],[2],[6],[8],[9],[10033])) AS p
								)
								SELECT 
									a.PublishDate, 
									a.MarketAnnualizedPE,a.DividendYield, a.MarketCap_BDT, a.MarketCap_USD, a.TurnoverVelocity,a.TrailingMarketPE,
									b.MarketAnnualizedPE_ChangeValue, b.DividendYield_ChangeValue, b.MarketCap_BDT_ChangeValue, b.MarketCap_USD_ChangeValue, b.TurnoverVelocity_ChangeValue, b.TrailingMarketPE_ChangeValue
								FROM PivotPoints a
								JOIN PivotChange b ON a.PublishDate = b.PublishDate
								ORDER BY a.PublishDate DESC; ";

			var paramList = new List<SqlParameter>();
			paramList.Add(new SqlParameter("@PublishDate", publishDate?.ToString("yyyy-MM-dd")));
			return _sp.GetDataFromQuery<MarketParameterVM>(sqlText, paramList);
		}

		/// <summary>
		/// Exchange Rates 
		/// </summary>
		/// <returns></returns>
		private List<CurrencyStatisticsVM> GetLatestCurrencyStatistics(DateTime? publishDate)
		{
			string sqlText = @"  SELECT  cs.Date as PublishDate, cs.Buy,  cs.Sell, cs.CurrencyID,  cs.Source, c.SymbolENG
								  FROM CurrencyStatistics cs with(nolock) 
								 inner join Currency c with(nolock) on cs.CurrencyID = c.Id
								 WHERE c.IsActive = 1 and c.IsDisplayInHome = 1 
								   AND cs.CurrencyID IN (10,11,12)
								   AND CAST(cs.Date as DATE) = (
										 SELECT top(1) CAST(PROCESSDATE as DATE) 
										   FROM LB_CALENDARPROCESS 
										  WHERE PROCESSTYPE=2 
										    AND  CAST(PROCESSDATE as DATE) < CAST(@PublishDate as DATE)
										  ORDER BY PROCESSDATE desc
								   )
								 ORDER BY c.DisplayOrder, c.IsoCode;  ";

			var paramList = new List<SqlParameter>();
			paramList.Add(new SqlParameter("@PublishDate", publishDate?.ToString("yyyy-MM-dd")));
			return _sp.GetDataFromQuery<CurrencyStatisticsVM>(sqlText, paramList);
		}

		/// <summary>
		/// Commodity Price
		/// </summary>
		/// <returns></returns>
		private List<CommodityParameterVM> GetLatestCommodityStatistics(DateTime? publishDate)
		{
			string sqlText = @";WITH MarketData AS (
										SELECT c.Id as CategoryId, c.Name as CommodityName, cs.Date as PublishDate, cs.Price as CategoryValue, cs.PriceChange as Change
										FROM CommodityStatistics cs
										INNER JOIN Commodity c ON cs.CommodityID = c.Id
										INNER JOIN (SELECT TOP (2) [Date] FROM CommodityStatistics with(nolock) WHERE [Date] < CAST(@PublishDate as DATE)  GROUP BY [Date] ORDER BY [Date] DESC) as b ON cs.[Date] = b.[Date]
										WHERE c.Id IN (9,10,11,12,14) 
									),
									PivotPoints AS
									(
										SELECT PublishDate, 
											CAST([9] AS NUMERIC(24, 2)) AS Brent_Crude_Oil, 
											CAST([10] AS NUMERIC(24, 2)) as CBOT_Wheat, 
											CAST([11] AS NUMERIC(24, 2)) as Spot_Gold, 
											CAST([12] AS NUMERIC(24, 2)) as ICE_Sugar, 
											CAST([14] AS NUMERIC(24, 2)) as ICE_Cotton
										FROM (SELECT PublishDate, CategoryId,CategoryValue FROM MarketData) AS src
										PIVOT (MAX(CategoryValue) FOR CategoryId IN ([9],[10],[11],[12],[14])) AS p
									),
									PivotChange AS
									(
										SELECT PublishDate, 
											CAST([9] AS NUMERIC(24, 2)) AS Brent_Crude_Oil_ChangeValue, 
											CAST([10] AS NUMERIC(24, 2)) as CBOT_Wheat_ChangeValue, 
											CAST([11] AS NUMERIC(24, 2)) as Spot_Gold_ChangeValue, 
											CAST([12] AS NUMERIC(24, 2)) as ICE_Sugar_ChangeValue, 
											CAST([14] AS NUMERIC(24, 2)) as ICE_Cotton_ChangeValue
										FROM (SELECT PublishDate, CategoryId,Change FROM MarketData) AS src
										PIVOT (MAX(Change) FOR CategoryId IN ([9],[10],[11],[12],[14])) AS p
									)
									SELECT 
										a.PublishDate, 
										a.Brent_Crude_Oil,a.Spot_Gold, a.ICE_Sugar, a.ICE_Cotton, a.CBOT_Wheat,
										b.Brent_Crude_Oil_ChangeValue, b.Spot_Gold_ChangeValue, b.ICE_Sugar_ChangeValue, b.ICE_Cotton_ChangeValue, b.CBOT_Wheat_ChangeValue
									FROM PivotPoints a
									JOIN PivotChange b
										ON a.PublishDate = b.PublishDate
									ORDER BY a.PublishDate DESC; ";

			var paramList = new List<SqlParameter>();
			paramList.Add(new SqlParameter("@PublishDate", publishDate?.ToString("yyyy-MM-dd")));
			return _sp.GetDataFromQuery<CommodityParameterVM>(sqlText, paramList);
		}

		/// <summary>
		/// INDEX SUMMARY, Market Activities 
		/// </summary>
		/// <returns></returns>
		private List<TradeHistoryVM> GetTradeStatisitcsHistory(DateTime? publishDate)
		{
			string sqlText = @";WITH MarketData AS (
									SELECT TOP (6)  CAST(idx.IDX_DATE_TIME as date) AS [TradingDate], 
													tblTrd.TotalVolumeMN as Volume, 
													tblTrd.TotalValueMN as [Value], 
													tblTrd.TotalTrades as Trade,
													idx.IDX_INDEX_ID AS [index],
													CAST(ROUND(idx.IDX_CAPITAL_VALUE_CLOSE, 2) AS NUMERIC(20, 2)) AS Points, 
													CASE WHEN idx.IDX_CAPITAL_VALUE_OPEN = 0 THEN 0
															ELSE CAST(ROUND((((idx.IDX_CAPITAL_VALUE_CLOSE - idx.IDX_CAPITAL_VALUE_OPEN) / idx.IDX_CAPITAL_VALUE_OPEN) * 100), 2) AS NUMERIC(5, 2)) 
													END [change],
													(select Sell from CurrencyStatistics WHERE CurrencyID=10 AND CAST([Date] as date) = CAST(idx.IDX_DATE_TIME as date)) USD
									FROM IDXSUMMARY idx  with(nolock)
									INNER JOIN ExchangeIndex exi with(nolock) ON idx.ExchangeID = exi.ExchangeID AND idx.IDX_INDEX_ID = exi.IndexCode
									INNER JOIN
											(
												SELECT	CAST(TRD_LM_DATE_TIME as date) AS [Date],
														CAST(ROUND(TRD_TOTAL_VOLUME / 1000000.00, 2) AS NUMERIC(24, 2)) AS TotalVolumeMN,
														CAST(ROUND(TRD_TOTAL_VALUE, 2) AS NUMERIC(24, 2)) AS TotalValueMN,
														CAST(TRD_TOTAl_TRADES AS NUMERIC(24, 2)) AS TotalTrades
												FROM TRDSUMMARY t
												WHERE ExchangeID = 1

											) AS tblTrd ON CONVERT(date, idx.IDX_DATE_TIME) = tblTrd.Date
									WHERE idx.ExchangeID = 1
									  AND CAST(idx.IDX_DATE_TIME as date) < CAST(@PublishDate as date)
									ORDER BY idx.IDX_DATE_TIME DESC
								),
								PivotPoints AS
								(
									SELECT TradingDate, Trade, Volume, Value, USD, [DSEX] AS DSEX_Index, [DSES] AS DSES_Index, [DS30] AS DS30_Index
									FROM (SELECT [TradingDate], Trade, Volume, Value, USD, [Index], Points FROM MarketData) AS src
									PIVOT (MAX(Points) FOR [Index] IN ([DSEX], [DSES], [DS30])) AS p
								),
								PivotChange AS
								(
									SELECT TradingDate, Trade, Volume, Value, [DSEX] AS DSEX_Change, [DSES] AS DSES_Change, [DS30] AS DS30_Change
									FROM (SELECT [TradingDate], Trade, Volume, Value, [Index], Change FROM MarketData) AS src
									PIVOT (MAX(Change) FOR [Index] IN ([DSEX], [DSES], [DS30])) AS p
								)
								SELECT 
									a.TradingDate, a.Trade, a.Volume, a.Value, CAST(ROUND(a.Value / a.USD, 2) AS NUMERIC(24, 2)) as ValueUSD,
									a.DSEX_Index, a.DSES_Index, a.DS30_Index,
									b.DSEX_Change, b.DSES_Change, b.DS30_Change
								FROM PivotPoints a
								JOIN PivotChange b ON a.[TradingDate] = b.[TradingDate]
								ORDER BY a.[TradingDate] DESC; ";

			var paramList = new List<SqlParameter>();
			paramList.Add(new SqlParameter("@PublishDate", publishDate?.ToString("yyyy-MM-dd")));
			return _sp.GetDataFromQuery<TradeHistoryVM>(sqlText, paramList);
		}

		/// <summary>
		/// Market Turnover
		/// </summary>
		/// <param name="publishDate"></param>
		/// <returns></returns>
		public List<MarketTurnoverVM> GetMarketTurnoverAsync(DateTime? publishDate)
		{
			var paramList = new List<SqlParameter>();
			paramList.Add(new SqlParameter("@ExchangeID", 1));
			paramList.Add(new SqlParameter("@TradingDate", publishDate?.ToString("yyyy-MM-dd")));
			var list = _sp.GetListFromSP<MarketTurnoverVM>("dbo.Get_TurnoverStatistics_Ext", paramList);
			return list;
		}

		/// <summary>
		/// Events (Today)
		/// </summary>
		/// <param name="publishDate"></param>
		/// <returns></returns>
		public List<TodayEventVM> GetTodayEventsAsync(DateTime? publishDate)
		{
			string sqlText = @"declare @fromDate varchar(11) = CAST(@PublishDate as DATE);
								declare @toDate varchar(11) = CAST(@PublishDate as DATE);
       			
								;WITH NEvent AS (
									SELECT	e.EventTypeId, e.EventDate, e.EventStartDate, IIF(e.IsDateRange = 1, ISNULL(e.EventEndDate, @toDate), e.EventEndDate) EventEndDate, 
											e.ExchangeID, s.Symbol
									FROM [Event] e with(nolock)
									INNER JOIN Stock s with(nolock) ON e.StockID = s.Id
									INNER JOIN Company c with(nolock) ON s.CompanyID = c.Id
								)
								SELECT et.TypeName AS EventType,
										COUNT(e.EventTypeId) AS TotalEvents,
										STRING_AGG(ISNULL(Symbol, '-'), ', ') AS Symbols
								FROM NEvent e
								INNER JOIN EventType et ON e.EventTypeId = et.Id
								WHERE   (
								CONVERT(DATE, EventDate) BETWEEN CONVERT(DATE, @fromDate) AND CONVERT(DATE, @toDate)                                
								OR (
									CONVERT(DATE, EventStartDate) BETWEEN CONVERT(DATE, @fromDate) AND CONVERT(DATE, @toDate)
									OR
									CONVERT(DATE, EventEndDate) BETWEEN CONVERT(DATE, @fromDate) AND CONVERT(DATE, @toDate)
									OR
									CONVERT(DATE, @fromDate) BETWEEN CONVERT(DATE, EventStartDate) AND CONVERT(DATE, EventEndDate)
									OR
									CONVERT(DATE, @toDate) BETWEEN CONVERT(DATE, EventStartDate) AND CONVERT(DATE, EventEndDate)
								) )         
								GROUP BY et.TypeName, et.Sequence
								ORDER BY et.Sequence ASC;";

			var paramList = new List<SqlParameter>();
			paramList.Add(new SqlParameter("@PublishDate", publishDate?.ToString("yyyy-MM-dd")));
			return _sp.GetDataFromQuery<TodayEventVM>(sqlText, paramList);
		}

		/// <summary>
		/// IPO List
		/// </summary>
		/// <param name="publishDate"></param>
		/// <returns></returns>
		public List<IPOVM> GetIPOListAsync(DateTime? publishDate)
		{
			string sqlText = @"	SELECT  c.NameENG AS CompanyName,
										c.Board,
										i.ListingMethod,
										i.SubscriptionOpen,
										i.SubscriptionClose,
										i.IPOSize,
										i.OfferPrice
								 FROM Company c
								INNER JOIN Stock s ON c.Id = s.CompanyID
								INNER JOIN IPO as i ON s.Id = i.StockID
								WHERE CAST(@PublishDate AS DATE) BETWEEN CAST(i.SubscriptionOpen AS DATE) AND CAST(i.SubscriptionClose AS DATE)
								ORDER BY i.SubscriptionOpen DESC;";

			var paramList = new List<SqlParameter>();
			paramList.Add(new SqlParameter("@PublishDate", publishDate?.ToString("yyyy-MM-dd")));
			var list = _sp.GetDataFromQuery<IPOVM>(sqlText, paramList);
			return list;
		}
        #endregion
    }
    public class HtmlRequest
    {
        public string Html { get; set; } = default!;
        public string Style { get; set; } = default!;
        public string Url { get; set; } = default!;
        public string Unit { get; set; } = default!;
        public string Orientation { get; set; } = default!;
        public string Format { get; set; } = default!;
        public string FontSize { get; set; } = "10";
    }
    public class NewsRecap
	{
		public IList<NewsItemVM> NewsItems { get; set; } = default!;
		public List<MarketParameterVM> MarketValuation { get; set; } = default!;
        public List<CurrencyStatisticsVM> ExchangeRates { get; set; } = default!;
        public List<CommodityParameterVM> CommodityPrice { get; set; } = default!;
        public List<TradeHistoryVM> MarketActivities { get; set; } = default!;
        public List<MarketTurnoverVM> MarketTurnover { get; set; } = default!;
        public List<TodayEventVM> TodayEvents { get;set; } = default!;
        public List<IPOVM> IPOList { get; set; } = default!;
    }
}