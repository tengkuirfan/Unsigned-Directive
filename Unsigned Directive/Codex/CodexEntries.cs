using CustomGameDataLoader;

namespace UnsignedDirective.Codex
{
    /// <summary>
    /// The Vortex LTD codex pages this mod adds.
    /// </summary>
    /// <remarks>
    /// The ids are what scenarios/unsigned-directive.json references in its WikiConfiguration.
    /// All copy lives in translations.json; see <see cref="CodexPage"/> for the key convention.
    /// <para>
    /// To add a page: add an id constant, add a line to <see cref="Pages"/>, write its keys in
    /// translations.json, and reference the id from the scenario's WikiConfiguration.
    /// </para>
    /// </remarks>
    internal static class CodexEntries
    {
        public const string UnscheduledContinuation = "WKVortexLTD_UnscheduledContinuation";
        public const string IterationNotes = "WKVortexLTD_IterationNotes";
        public const string InvestorsNotes = "WKVortexLTD_InvestorsNotes";
        public const string PuzzlezInitiative = "WKVortexLTD_PuzzlezInitiative";
        public const string ResearchFunding = "WKVortexLTD_ResearchFunding";
        public const string SentimentAnalysis = "WKVortexLTD_SentimentAnalysis";

        private static readonly ModLogger Log = ModLogger.For("codex");

        private static readonly CodexPage[] Pages =
        {
            // the scenario intro, pointed at by ResearchConfig.IntroductionWikiEntryId.
            // registered as its own entry so the vanilla Hexagonal welcome page stays untouched.
            CodexPage.Plain(UnscheduledContinuation, paragraphs: 3),

            CodexPage.Memo(IterationNotes, paragraphs: 5),
            CodexPage.Memo(InvestorsNotes, paragraphs: 3),
            CodexPage.Memo(PuzzlezInitiative, paragraphs: 6),
            CodexPage.Memo(ResearchFunding, paragraphs: 5),
            CodexPage.Memo(SentimentAnalysis, paragraphs: 6),
        };

        public static int Count => Pages.Length;

        public static void RegisterAll(CustomGameDataRegistrar.IGameDataHelper helper)
        {
            foreach (CodexPage page in Pages)
            {
                page.Register(helper);
            }

            Log.Info($"Registered {Count} codex entries.");
        }
    }
}
