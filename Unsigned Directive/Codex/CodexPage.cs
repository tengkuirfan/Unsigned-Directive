using CustomGameDataLoader;
using CustomResourcesLoader.Builders;

namespace UnsignedDirective.Codex
{
    /// Translation keys: <c>wiki.&lt;EntryId&gt;.title / .header / .status / .text-1 ... text-N / .note</c>.
    internal sealed class CodexPage
    {
        private string Id { get; }

        private int Paragraphs { get; }

        /// True for the vanilla Vortex LTD memo layout:
        /// Heading        .header  - the ALL-CAPS department line
        /// Text           .status  - "Classification: ...", "Status: ...", etc.
        /// Text x N       .text-N  - body paragraphs
        /// NarrativeText  .note    - the drone annotation in the orange box at the bottom
        private bool IsMemo { get; }

        private CodexPage(string id, int paragraphs, bool isMemo)
        {
            Id = id;
            Paragraphs = paragraphs;
            IsMemo = isMemo;
        }

        public static CodexPage Plain(string id, int paragraphs) => new(id, paragraphs, isMemo: false);
        public static CodexPage Memo(string id, int paragraphs) => new(id, paragraphs, isMemo: true);

        private string Key(string suffix) => $"wiki.{Id}.{suffix}";

        public void Register(CustomGameDataRegistrar.IGameDataHelper helper)
        {
            var builder = WikiEntryBuilder.Create(Id).ShowInKnowledgePanel(true);

            if (IsMemo) builder.AddHeadingLocalized(Key("header")).AddTextLocalized(Key("status"));
            for (var i = 1; i <= Paragraphs; i++) builder.AddTextLocalized(Key($"text-{i}"));
            if (IsMemo) builder.AddNarrativeTextLocalized(Key("note"));

            helper.AddOrReplaceWikiEntry(Id, builder.Build());
        }
    }
}
