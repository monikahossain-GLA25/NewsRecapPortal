
using System.Diagnostics;

namespace NewsRecapPortal.Helpers
{
    public static class LibreOfficeHelper
    {
        private static readonly SemaphoreSlim LibreOfficeLock = new(1, 1);

        public static string GetLibreOfficePath()
        {
            if (OperatingSystem.IsWindows())
            {
                string[] possiblePaths =
                {
                    @"C:\Program Files\LibreOffice\program\soffice.exe",
                    @"C:\Program Files (x86)\LibreOffice\program\soffice.exe"
                };

                foreach (var path in possiblePaths)
                {
                    if (File.Exists(path))
                        return path;
                }

                throw new FileNotFoundException(
                    "LibreOffice was not found. Install LibreOffice and check soffice.exe path.");
            }

            return "libreoffice";
        }

        public static async Task ConvertPdfToDocxAsync(
            string pdfPath,
            string outputFolder,
            string userProfileFolder,
            CancellationToken cancellationToken)
        {
            await LibreOfficeLock.WaitAsync(cancellationToken);

            try
            {
                string libreOffice = GetLibreOfficePath();

                Directory.CreateDirectory(outputFolder);
                Directory.CreateDirectory(userProfileFolder);

                string profileUri = "file:///" +
                    userProfileFolder.Replace("\\", "/").TrimEnd('/');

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

                // Important: PDF import filter
                psi.ArgumentList.Add("--infilter=writer_pdf_import");

                // Convert PDF to DOCX
                psi.ArgumentList.Add("--convert-to");
                psi.ArgumentList.Add("docx:Office Open XML Text");

                psi.ArgumentList.Add(pdfPath);
                psi.ArgumentList.Add("--outdir");
                psi.ArgumentList.Add(outputFolder);

                using var process = Process.Start(psi);

                if (process == null)
                    throw new Exception("Failed to start LibreOffice process.");

                Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync();
                Task<string> stderrTask = process.StandardError.ReadToEndAsync();

                try
                {
                    await process.WaitForExitAsync(cancellationToken);
                }
                catch
                {
                    if (!process.HasExited)
                        process.Kill(entireProcessTree: true);

                    throw;
                }

                string stdout = await stdoutTask;
                string stderr = await stderrTask;

                if (process.ExitCode != 0)
                {
                    throw new Exception(
                        $"LibreOffice failed. Exit code: {process.ExitCode}. Output: {stdout}. Error: {stderr}");
                }

                string expectedDocxPath = Path.Combine(
                    outputFolder,
                    Path.GetFileNameWithoutExtension(pdfPath) + ".docx");

                if (!File.Exists(expectedDocxPath))
                {
                    throw new Exception(
                        $"LibreOffice did not create DOCX file. Output: {stdout}. Error: {stderr}");
                }
            }
            finally
            {
                LibreOfficeLock.Release();
            }
        }
    }
}