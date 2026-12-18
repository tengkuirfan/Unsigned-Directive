using CustomGameDataLoader;

namespace UnsignedDirective.Codex
{
    internal static class CodexEntries
    {
        private const string Prefix = "WKVortexLTD_";

        private static readonly ModLogger Log = ModLogger.For("codex");

        // Order here = order in the codex. Add/remove/reorder lines freely.
        private static readonly CodexPage[] Pages =
        {
            Plain("UnscheduledContinuation", paragraphs: 3), // Intro
            Memo("IterationNotes",           paragraphs: 5),
            Memo("InvestorsNotes",           paragraphs: 3),
            Memo("PuzzlezInitiative",        paragraphs: 6),
            Memo("ResearchFunding",          paragraphs: 5),
            Memo("SentimentAnalysis",        paragraphs: 6),
        };

        private static CodexPage Plain(string id, int paragraphs) => CodexPage.Plain(Prefix + id, paragraphs);
        private static CodexPage Memo(string id, int paragraphs)  => CodexPage.Memo(Prefix + id, paragraphs);

        public static void RegisterAll(CustomGameDataRegistrar.IGameDataHelper helper)
        {
            foreach (var page in Pages)
                page.Register(helper);

            Log.Info($"Registered {Pages.Length} codex entries.");
        }
    }
}
