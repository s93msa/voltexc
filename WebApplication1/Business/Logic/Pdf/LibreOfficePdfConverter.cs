using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace VoltigeCore.Business.Logic.Pdf
{
    // Konverterar xlsx till PDF med LibreOffice i headless-läge (soffice --convert-to pdf).
    // Kräver bara att LibreOffice är installerat, inte Excel. Fungerar på Windows och Linux.
    public static class LibreOfficePdfConverter
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(5);

        public static List<string> ConvertToPdf(IReadOnlyList<string> excelFiles, string pdfDir)
        {
            var soffice = FindSoffice();
            var pdfFiles = excelFiles
                .Select(f => Path.Combine(pdfDir, Path.GetFileNameWithoutExtension(f) + ".pdf"))
                .ToList();
            // Ta bort gamla PDF:er så att kontrollen nedan inte luras av en tidigare körning
            pdfFiles.ForEach(File.Delete);

            // Egen profilkatalog per körning så att parallella körningar (eller en öppen
            // LibreOffice på samma konto) inte låser varandra.
            var profileDir = Path.Combine(Path.GetTempPath(), "voltige-lo-" + Guid.NewGuid().ToString("N"));
            try
            {
                var startInfo = new ProcessStartInfo(soffice)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                };
                startInfo.ArgumentList.Add("-env:UserInstallation=" + new Uri(profileDir + Path.DirectorySeparatorChar).AbsoluteUri);
                startInfo.ArgumentList.Add("--headless");
                startInfo.ArgumentList.Add("--norestore");
                startInfo.ArgumentList.Add("--nolockcheck");
                startInfo.ArgumentList.Add("--convert-to");
                startInfo.ArgumentList.Add("pdf");
                startInfo.ArgumentList.Add("--outdir");
                startInfo.ArgumentList.Add(pdfDir);
                foreach (var excelFile in excelFiles)
                    startInfo.ArgumentList.Add(excelFile);

                using var process = Process.Start(startInfo)
                    ?? throw new InvalidOperationException($"Kunde inte starta {soffice}");
                var stdout = process.StandardOutput.ReadToEndAsync();
                var stderr = process.StandardError.ReadToEndAsync();
                if (!process.WaitForExit(Timeout))
                {
                    process.Kill(entireProcessTree: true);
                    throw new TimeoutException($"LibreOffice tog mer än {Timeout.TotalMinutes} minuter för {pdfDir}");
                }

                // soffice returnerar 0 även när enskilda filer misslyckas, så kontrollera varje fil
                var missing = pdfFiles.Where(f => !File.Exists(f)).ToList();
                if (missing.Count > 0)
                    throw new InvalidOperationException(
                        $"LibreOffice skapade inte {string.Join(", ", missing.Select(Path.GetFileName))}.\n{stdout.Result}\n{stderr.Result}");

                return pdfFiles;
            }
            finally
            {
                try { Directory.Delete(profileDir, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
        }

        private static string FindSoffice()
        {
            if (!string.IsNullOrWhiteSpace(AppConfig.LibreOfficePath))
                return AppConfig.LibreOfficePath;

            var candidates = OperatingSystem.IsWindows()
                ? new[]
                {
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"LibreOffice\program\soffice.exe"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"LibreOffice\program\soffice.exe"),
                }
                : new[] { "/usr/bin/soffice", "/usr/lib/libreoffice/program/soffice", "/opt/libreoffice/program/soffice", "/Applications/LibreOffice.app/Contents/MacOS/soffice" };

            var found = candidates.FirstOrDefault(File.Exists) ?? FindInPath(OperatingSystem.IsWindows() ? "soffice.exe" : "soffice");
            return found ?? throw new InvalidOperationException(
                "LibreOffice hittades inte. Installera LibreOffice eller ange AppSettings:LibreOfficePath i appsettings.json.");
        }

        private static string? FindInPath(string fileName) =>
            (Environment.GetEnvironmentVariable("PATH") ?? "")
                .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
                .Select(dir => Path.Combine(dir, fileName))
                .FirstOrDefault(File.Exists);
    }
}
