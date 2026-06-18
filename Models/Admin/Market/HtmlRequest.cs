namespace NewsRecapPortal.Models.Admin.Market
{
    public class HtmlRequest
    {
        public string Html { get; set; } = string.Empty;
        public string Style { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string Unit { get; set; } = "in";
        public string Orientation { get; set; } = "portrait";
        public string Format { get; set; } = "A4";
        public string FontSize { get; set; } = "10";
    }
}
