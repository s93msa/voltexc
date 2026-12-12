using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using VoltigeCore.Business.Logic.Contest;
using VoltigeCore.Models;

namespace VoltigeCore.Business.Logic.Pdf
{
    public class pdfbatfileService
    {
        public static Dictionary<DateTime, Dictionary<JudgeTableNames, List<string>>> GetStartListNames()
        {
            var startListNamesPerJudgetable = new Dictionary<DateTime, Dictionary<JudgeTableNames, List<string>>>();
            var contest = ContestService.GetContestInstance();
            foreach (var startListClassStep in contest.GetActiveStartListClassStep().OrderBy(x => x.StartOrder))
            {
                var startListClassDate = startListClassStep.Date.Date;
                if (!startListNamesPerJudgetable.ContainsKey(startListClassDate))
                    startListNamesPerJudgetable.Add(startListClassDate, new Dictionary<JudgeTableNames, List<string>>());

                var startListClass = startListNamesPerJudgetable[startListClassDate];
                foreach (var judgeTableEntry in startListClassStep.JudgeTables)
                {
                    var judgeTable = judgeTableEntry.JudgeTableName;
                    if (!startListNamesPerJudgetable[startListClassDate].ContainsKey(judgeTable))
                        startListNamesPerJudgetable[startListClassDate].Add(judgeTable, new List<string>());
                    startListClass[judgeTable].Add(startListClassStep.Name.Trim().Replace("–", ""));
                }
            }
            return startListNamesPerJudgetable;
        }

        // Fast datumformat (inte ToShortDateString) så att filnamnet blir detsamma oavsett
        // serverns kultur, t.ex. i en Linux-container.
        public static string GetBatfileName(DateTime date) => $"createpdf{date:yyyy-MM-dd}.bat";

        // Skapar bat-filen i minnet så att den kan laddas ner och köras på användarens
        // Windows-dator. printSheets.exe körs aldrig på servern.
        // Returnerar null om det inte finns några startlistor.
        public static byte[]? CreateBatfile(Dictionary<JudgeTableNames, List<string>> startlistNames)
        {
            var rows = new List<string>();
            foreach (var judgeTable in startlistNames)
            {
                foreach (var startlistclassName in judgeTable.Value)
                    rows.Add(judgeTable.Key + "\\" + startlistclassName);
            }
            if (rows.Count == 0) return null;

            var sb = new StringBuilder();
            foreach (var row in rows)
            {
                var relPath = row.Replace("/", "");
                // cmd.exe kräver CRLF oavsett vilket OS servern kör på
                sb.Append("..\\..\\printSheets\\printSheets.exe \"" + relPath + "\"\r\n");
            }
            // ibm850 är OEM-teckentabellen som cmd.exe använder, så att å/ä/ö blir rätt
            return Encoding.GetEncoding("ibm850").GetBytes(sb.ToString());
        }
    }
}
