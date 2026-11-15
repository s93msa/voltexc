using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using VoltigeCore.Business.Logic.Contest;
using VoltigeCore.Business.Logic.Excel;

namespace VoltigeCore.Business.Logic.Pdf
{
    // Ersätter printSheets.exe + createpdf{datum}.bat: konverterar alla utskriftsprotokoll
    // (output\utskrift_{datum}\{domarbord}\{klass}\*.xlsx) till PDF med LibreOffice och slår
    // ihop dem per klass i startordning till output\utskrift_{datum}\printPdf\{domarbord}_{klass}.pdf
    public class PdfPrintService
    {
        private const string PdfDir = "pdf";
        private const string MergedDir = "printPdf";

        public static List<string> CreatePrintPdfs()
        {
            var mergedPdfs = new List<string>();
            foreach (var (dateDir, classDir, mergedName) in GetClassDirectories().Where(x => Directory.Exists(x.ClassDir)))
            {
                var excelFiles = Directory.GetFiles(classDir, "*.xlsx")
                    .Where(f => !Path.GetFileName(f).StartsWith("~$"))
                    .OrderBy(StartNumber)
                    .ToList();
                if (excelFiles.Count == 0) continue;

                var pdfDir = Directory.CreateDirectory(Path.Combine(classDir, PdfDir)).FullName;
                var pdfFiles = LibreOfficePdfConverter.ConvertToPdf(excelFiles, pdfDir);
                var mergedPath = Path.Combine(Directory.CreateDirectory(Path.Combine(dateDir, MergedDir)).FullName, mergedName + ".pdf");
                MergePdfs(pdfFiles, mergedPath);
                mergedPdfs.Add(mergedPath);
            }
            return mergedPdfs;
        }

        // Samma kataloger som ExcelScorecardBaseService.GetOutputFilename skapar med fileNamePrefix (utskrift_)
        private static IEnumerable<(string DateDir, string ClassDir, string MergedName)> GetClassDirectories()
        {
            var contest = ContestService.GetContestInstance();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var step in contest.GetActiveStartListClassStep().OrderBy(x => x.StartOrder))
            {
                var dateDir = AppConfig.OutputPath + "utskrift_" + step.Date.ToShortDateString();
                var className = ExcelScorecardBaseService.SanitizeOutputPath(step.Name.Trim().Replace("–", "").Replace("/", ""));
                foreach (var judgeTable in step.JudgeTables.Select(x => x.JudgeTableName.ToString()))
                {
                    var classDir = Path.Combine(dateDir, judgeTable, className);
                    if (seen.Add(classDir))
                        yield return (dateDir, classDir, judgeTable + "_" + className);
                }
            }
        }

        private static int StartNumber(string fileName)
        {
            var match = Regex.Match(Path.GetFileName(fileName), @"\d+");
            return match.Success ? int.Parse(match.Value) : int.MaxValue;
        }

        private static void MergePdfs(List<string> pdfFiles, string mergedPath)
        {
            using var document = new PdfDocument();
            foreach (var pdfFile in pdfFiles)
            {
                using var input = PdfReader.Open(pdfFile, PdfDocumentOpenMode.Import);
                document.Version = input.Version;
                foreach (var page in input.Pages)
                    document.AddPage(page);
            }
            document.Options.CompressContentStreams = true;
            document.Options.NoCompression = false;
            document.Save(mergedPath);
        }
    }
}
