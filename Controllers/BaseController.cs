using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace NewsRecapPortal.Controllers
{
    /// <summary>
    /// Base controller that adds RenderViewAsync — converts any Razor view
    /// to an HTML string. Supports both short names ("Preview") and
    /// tilde paths ("~/Views/AdminNewsRecap/Preview.cshtml").
    /// </summary>
    public abstract class BaseController : Controller
    {
        private readonly ICompositeViewEngine _viewEngine;

        protected BaseController(ICompositeViewEngine viewEngine)
        {
            _viewEngine = viewEngine;
        }

        /// <summary>
        /// Renders a Razor view to an HTML string.
        /// </summary>
        /// <param name="viewName">
        ///   Short name: "Preview"
        ///   OR tilde path: "~/Views/AdminNewsRecap/Preview.cshtml"
        /// </param>
        /// <param name="model">The view model.</param>
        /// <param name="partial">
        ///   true  = skip _Layout (recommended for HTML-to-DOCX export)
        ///   false = include _Layout
        /// </param>
        protected async Task<string> RenderViewAsync<TModel>(
            string viewName,
            TModel model,
            bool partial = false)
        {
            if (string.IsNullOrEmpty(viewName))
                throw new ArgumentNullException(nameof(viewName));

            ViewData.Model = model;

            // ── KEY FIX ──────────────────────────────────────────────────
            // FindView()  = resolves short names like "Preview"
            //               relative to the current controller's view folder
            // GetView()   = resolves tilde/absolute paths like
            //               "~/Views/AdminNewsRecap/Preview.cshtml"
            // Using the wrong one for the wrong format causes
            // "View not found" even when the file exists on disk.
            // ─────────────────────────────────────────────────────────────
            ViewEngineResult viewResult = IsTildePath(viewName)
                ? _viewEngine.GetView(
                      executingFilePath: null,
                      viewPath: viewName,
                      isMainPage: !partial)
                : _viewEngine.FindView(
                      context: ControllerContext,
                      viewName: viewName,
                      isMainPage: !partial);

            if (!viewResult.Success || viewResult.View == null)
            {
                var searched = string.Join(", ", viewResult.SearchedLocations ?? []);
                throw new FileNotFoundException(
                    $"View '{viewName}' not found. Searched: {searched}");
            }

            using var writer = new StringWriter();

            var viewContext = new ViewContext(
                ControllerContext,
                viewResult.View,
                ViewData,
                TempData,
                writer,
                new HtmlHelperOptions());

            await viewResult.View.RenderAsync(viewContext);

            return writer.GetStringBuilder().ToString();
        }

        // Returns true for paths starting with ~/ or /
        private static bool IsTildePath(string viewName)
            => viewName.StartsWith("~/", StringComparison.Ordinal)
            || viewName.StartsWith("/", StringComparison.Ordinal);
    }
}