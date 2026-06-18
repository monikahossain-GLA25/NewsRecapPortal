using Microsoft.Playwright;

namespace NewsRecapPortal.Services
{
    public class PdfService
    {
        
            public async Task<byte[]> GeneratePdfFromHtml(string htmlContent)
            {
                using var playwright = await Playwright.CreateAsync();

                var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
                {
                    Headless = true
                });

            //BDDATE_TIME 
            var bdTime = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(
                DateTime.UtcNow,
                "Bangladesh Standard Time"
            ).ToString("dd MMMM yyyy HH:mm:ss");


            var page = await browser.NewPageAsync();

                await page.SetContentAsync(htmlContent, new PageSetContentOptions
                {
                    WaitUntil = WaitUntilState.NetworkIdle
                });

                // Small delay for layout stability (important!)
                //await page.WaitForTimeoutAsync(60000);

            var pdfBytes = await page.PdfAsync(new PagePdfOptions
                {
                    Format = "A4",
                    PrintBackground = true


                //                 HeaderTemplate = @"
                //    <div style='width:100%; height:40px; font-size:16px; font-weight:bold;margin-bottom: 10px; color:#128137;  align-items:center;'>
                //        DAILY NEWS RECAP
                //    </div>
                //",





            });

                return pdfBytes;
            }
        
    }
}
