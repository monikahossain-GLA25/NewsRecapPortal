using NewsRecapPortal.Models.Admin.Market;
using System;
using System.ComponentModel.DataAnnotations;

namespace NewsRecapPortal.Models.Admin.Market
{

    [Serializable]
    public class MarketOverviewVM
    {
        public long Id { get; set; }
        public DateTime PublishDate { get; set; }
        public int ExchangeID { get; set; }
        public string? CategoryValue { get; set; }
        public string? ChangeValue { get; set; }
        public int DisplayOrder { get; set; }
        public long CategoryId { get; set; }
    }

    [Serializable]
    public class MarketParameterVM
    {
        public long Id { get; set; }
        public DateTime PublishDate { get; set; }
        public int ExchangeID { get; set; }

        [Display(Name = "Annualized Market PE")]
        public string? MarketAnnualizedPE { get; set; }
        public string? MarketAnnualizedPE_ChangeValue { get; set; }
        public int MarketAnnualizedPE_DisplayOrder { get; set; }

        public string? TrailingMarketPE { get; set; }
        public string? TrailingMarketPE_ChangeValue { get; set; }
        public int? TrailingMarketPE_DisplayOrder { get; set; }

        public string? TurnoverVelocity { get; set; }
        public string? TurnoverVelocity_ChangeValue { get; set; }
        public int TurnoverVelocity_DisplayOrder { get; set; }

        public string? MarketRSI_14days { get; set; }
        public string? MarketRSI_14days_ChangeValue { get; set; }
        public int MarketRSI_14days_DisplayOrder { get; set; }

        public string? MarketMFI_14days { get; set; }
        public string? MarketMFI_14days_ChangeValue { get; set; }
        public int MarketMFI_14days_DisplayOrder { get; set; }

        public string? DividendYield { get; set; }
        public string? DividendYield_ChangeValue { get; set; }
        public int DividendYield_DisplayOrder { get; set; }

        public string? MarketCap_BDT { get; set; }
        public string? MarketCap_BDT_ChangeValue { get; set; }
        public int MarketCap_BDT_DisplayOrder { get; set; }

        public string? MarketCap_USD { get; set; }
        public string? MarketCap_USD_ChangeValue { get; set; }
        public int MarketCap_USD_DisplayOrder { get; set; }

        public string? MarketCaptoGDPRatio { get; set; }
        public string? MarketCaptoGDPRatio_ChangeValue { get; set; }
        public int MarketCaptoGDPRatio_DisplayOrder { get; set; }
    }
    public class TradeHistoryVM
    {
        public long Id { get; set; }

        public DateTime TradingDate { get; set; }

        // Index values
        public decimal DSEX_Index { get; set; }
        public decimal DSEX_Change { get; set; }

        public decimal DS30_Index { get; set; }
        public decimal DS30_Change { get; set; }

        public decimal DSES_Index { get; set; }
        public decimal DSES_Change { get; set; }

        // Market activity
        public decimal Value { get; set; }      // BDT turnover
        public decimal ValueUSD { get; set; }   // USD turnover

        public int Trade { get; set; }

        public decimal Volume { get; set; }
    }
    [Serializable]
    public class CommodityParameterVM
    {
        public long Id { get; set; }
        public DateTime PublishDate { get; set; }
        public int ExchangeID { get; set; }

        public decimal Brent_Crude_Oil { get; set; }
        public decimal Brent_Crude_Oil_ChangeValue { get; set; }
        public int Brent_Crude_Oil_DisplayOrder { get; set; }

        public decimal Spot_Gold { get; set; }
        public decimal Spot_Gold_ChangeValue { get; set; }
        public int Spot_Gold_DisplayOrder { get; set; }

        public decimal ICE_Sugar { get; set; }
        public decimal ICE_Sugar_ChangeValue { get; set; }
        public int ICE_Sugar_DisplayOrder { get; set; }

        public decimal ICE_Cotton { get; set; }
        public decimal ICE_Cotton_ChangeValue { get; set; }
        public int ICE_Cotton_DisplayOrder { get; set; }

        public decimal CBOT_Wheat { get; set; }
        public decimal CBOT_Wheat_ChangeValue { get; set; }
        public int CBOT_Wheat_DisplayOrder { get; set; }
    }

    [Serializable]
    public partial class CurrencyStatisticsVM
    {
        public DateTime PublishDate { get; set; }
        public float Buy { get; set; }
        public float Sell { get; set; }
        public long CurrencyID { get; set; }
        public string Source { get; set; }
        public string SymbolENG { get; set; }
    }

    [Serializable]
    public class NewsItemVM
    {
        public long Id { get; set; }
        public string? Title { get; set; }
        public string? SourceName { get; set; }
        public DateTime NewsDateTime { get; set; }
        public string? Description { get; set; }
        public string? SourceURL { get; set; }
        public string? NewsTypeName { get; set; }
        public bool IsSelected { get; set; }
    }

    [Serializable]
    public class MarketTurnoverVM
    {
        public DateTime TradingDate { get; set; }
        public double TotalTurnover { get; set; }

        public double MainMarketTotalTurnover { get; set; }
        public double MainMarketPercentage { get; set; }

        public double PublicTurnover { get; set; }
        public double PublicTurnoverPercentage { get; set; }

        public double BlockTurnover { get; set; }
        public double BlockTurnoverPercentage { get; set; }

        public double MFTurnover { get; set; }
        public double MFTurnoverPercentage { get; set; }

        public double CBTurnover { get; set; }
        public double CBTurnoverPercentage { get; set; }

        public decimal GsecTotalTurnover { get; set; }
        public double GsecMarketPercentage { get; set; }

        public decimal AtbTurnover { get; set; }
        public double AtbMarketPercentage { get; set; }

        public decimal SmeTurnover { get; set; }
        public double SmeMarketPercentage { get; set; }
    }

    [Serializable]
    public class TodayEventVM
    {
        public string EventType { get; set; }
        public int TotalEvents { get; set; }
        public string Symbols { get; set; }
    }

    [Serializable]
    public class IPOVM
    {
        public string CompanyName { get; set; }

        public string Board { get; set; }
        public int StockID { get; set; }
        public DateTime SubscriptionOpen { get; set; }
        public DateTime SubscriptionClose { get; set; }

        public string ListingMethod { get; set; }
        public float IPOSize { get; set; } //in db it real data type 

        public float OfferPrice { get; set; } //in db it real data type
        public string IPOSummaryURL { get; set; }
    }
    
}
