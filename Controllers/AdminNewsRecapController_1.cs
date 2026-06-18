using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Data.SqlClient;
using NewsRecapPortal.Models.Admin.Market;
using NewsRecapPortal.Services;
using Newtonsoft.Json;
using System.Data;

namespace NewsRecapPortal.Controllers
{
    [AutoValidateAntiforgeryToken]
 
    public class AdminNewsRecapController_1 : Controller
    {
        private readonly ISPService _sp;
        private readonly PdfService _pdfService;
        private readonly ITempDataProvider _tempDataProvider;
        private readonly ICompositeViewEngine _viewEngine;
        private readonly IServiceProvider _serviceProvider;

        public AdminNewsRecapController_1(ISPService sp,
            PdfService pdfService,
            ITempDataProvider tempDataProvider,
            ICompositeViewEngine viewEngine,
            IServiceProvider serviceProvider
           )
        {
            _sp = sp;
            _pdfService = pdfService;
            _tempDataProvider = tempDataProvider;
            _viewEngine = viewEngine;
            _serviceProvider = serviceProvider;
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
        //public IActionResult Preview(DateTime publishDate, List<NewsItemVM> editedItems)
        //{
        //    if (editedItems == null || !editedItems.Any())
        //        return Content("No items to preview.");

        //    //  Filter only checked news
        //    var selectedItems = editedItems.Where(n => n.IsSelected).ToList();
        //    if (!selectedItems.Any())
        //        return Content("No news items selected for preview.");

        //    var objNewsRecap = new NewsRecap
        //    {
        //        NewsItems = selectedItems,
        //        MarketActivities = GetTradeStatisitcsHistory(publishDate),
        //        MarketValuation = GetLatestMarketOverview(publishDate),
        //        CommodityPrice = GetLatestCommodityStatistics(publishDate),
        //        ExchangeRates = GetLatestCurrencyStatistics(publishDate),
        //        MarketTurnover = GetMarketTurnoverAsync(publishDate),
        //        TodayEvents = GetTodayEventsAsync(publishDate),
        //        IPOList = GetIPOListAsync(publishDate)
        //    };
        //    ViewBag.PublishDate = publishDate;
        //    return View(objNewsRecap);
        //
        //  }
        private async Task<string> RenderViewToString(string viewName, object model)
        {
            ViewData.Model = model;

            using var sw = new StringWriter();

            var viewResult = _viewEngine.FindView(ControllerContext, viewName, false);

            if (viewResult.View == null)
                throw new ArgumentNullException($"{viewName} not found");

            var viewContext = new ViewContext(
                ControllerContext,
                viewResult.View,
                ViewData,
                TempData,
                sw,
                new HtmlHelperOptions()
            );

            await viewResult.View.RenderAsync(viewContext);

            return sw.ToString();
        }
        private async Task<string> RenderViewToStringAsync(string viewName, object model)
        {
            var actionContext = new ActionContext(HttpContext, RouteData, ControllerContext.ActionDescriptor);

            using var sw = new StringWriter();

            var viewResult = _viewEngine.FindView(actionContext, viewName, false);

            if (!viewResult.Success)
                throw new Exception($"View {viewName} not found.");

            var viewDictionary = new ViewDataDictionary(
                new EmptyModelMetadataProvider(),
                new ModelStateDictionary())
            {
                Model = model
            };

            var tempData = new TempDataDictionary(HttpContext, _tempDataProvider);

            var viewContext = new ViewContext(
                actionContext,
                viewResult.View,
                viewDictionary,
                tempData,
                sw,
                new HtmlHelperOptions()
            );

            await viewResult.View.RenderAsync(viewContext);

            return sw.ToString();
        }
        [HttpPost]
        public async Task<IActionResult> Preview(DateTime publishDate, List<NewsItemVM> editedItems)
        {
            if (editedItems == null || !editedItems.Any())
                return Content("No items to preview.");

            //  Filter only selected
            var selectedItems = editedItems.Where(n => n.IsSelected).ToList();

            if (!selectedItems.Any())
                return Content("No news items selected for preview.");

            // r existing model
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

            ViewBag.PublishDate = publishDate;

            // Convert  Preview.cshtml into HTML string
            //  Render Razor View to HTML
            var htmlContent = await RenderViewToString("Preview", objNewsRecap);
            //  STEP 1: Generate BD time (24-hour) as per munur vaia's time recommendations
            var bdTime = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(
                DateTime.UtcNow,
                "Bangladesh Standard Time"
            ).ToString("dd MMMM yyyy HH:mm:ss");
            //  STEP 2: inject into HTML
            htmlContent = htmlContent.Replace("{{GENERATED_TIME}}", bdTime);
            //  Generate PDF
            var pdfBytes = await _pdfService.GeneratePdfFromHtml(htmlContent);
            // Return PDF file
            return File(pdfBytes, "application/pdf", $"NewsPreview_{publishDate:yyyyMMdd}.pdf");
        }
        [HttpPost]
        public async Task<IActionResult> PreviewPdf(DateTime publishDate)
        {
            var selectedJson = TempData["SelectedNews"]?.ToString();

            if (string.IsNullOrEmpty(selectedJson))
                return Content("No news data found for PDF.");

            var selectedItems = Newtonsoft.Json.JsonConvert
                .DeserializeObject<List<NewsItemVM>>(selectedJson);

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

            ViewBag.PublishDate = publishDate;

            ////  Render Razor View to HTML
         
            var html = await RenderViewToStringAsync("Preview", objNewsRecap);

            //  BD time
            var bdTime = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(
                DateTime.UtcNow,
                "Bangladesh Standard Time"
            ).ToString("dd MMMM yyyy HH:mm:ss");

            // i  inject time here 
            html = html.Replace("{{GENERATED_TIME}}", bdTime);

            // Generate PDF
            var pdfBytes = await _pdfService.GeneratePdfFromHtml(html);
            return File(pdfBytes, "application/pdf", $"NewsRecap_{publishDate:yyyyMMdd}.pdf");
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
    public class NewsRecap
    {
        public IList<NewsItemVM> NewsItems { get; set; }
        public List<MarketParameterVM> MarketValuation { get; set; }
        public List<CurrencyStatisticsVM> ExchangeRates { get; set; }
        public List<CommodityParameterVM> CommodityPrice { get; set; }
        public List<TradeHistoryVM> MarketActivities { get; set; }
        public List<MarketTurnoverVM> MarketTurnover { get; set; }
        public List<TodayEventVM> TodayEvents { get; set; }
        public List<IPOVM> IPOList { get; set; }
    }
}