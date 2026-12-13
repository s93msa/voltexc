namespace VoltigeCore
{
    public static class AppConfig
    {
        public static string ConnectionString { get; set; }
        public static string BasePath { get; set; }

        // Derived paths. Slutar alltid med katalogavskiljare eftersom anroparna lägger till
        // filnamn med +. Path.Combine ger \ på Windows och / på Linux (container).
        public static string ContentRootPath => DirPath(BasePath, "voltexc", "WebApplication1");
        public static string StartlistOutputPath => DirPath(BasePath, "voltexc", "output");
        public static string OutputPath => DirPath(BasePath, "output");

        private static string DirPath(params string[] parts) =>
            Path.Combine(parts) + Path.DirectorySeparatorChar;

        // Sökvägar i databasen (t.ex. ScoreSheets.Excelfile = ..\mallar\x.xlsx) är skrivna för
        // Windows. Byt \ mot rätt avskiljare så att de fungerar även på Linux.
        public static string ResolveContentPath(string relativePath) =>
            Path.GetFullPath(Path.Combine(ContentRootPath,
                relativePath.Replace('\\', Path.DirectorySeparatorChar)));

        public static int ContestId { get; set; }
        public static bool IsTraHastTavling { get; set; }
        public static float HorsePointTraHastTavling { get; set; }

        // Sökväg till soffice(.exe). Tom = leta på standardplatser och i PATH.
        public static string? LibreOfficePath { get; set; }
    }
}
