using CustomGameDataLoader;
using CustomResourcesLoader.Builders;

namespace UnsignedDirective.Codex
{
    /// <summary>
    /// Describes the shape of one codex page; the text comes from translations.json.
    /// </summary>
    /// <remarks>
    /// Translation keys: <c>wiki.&lt;EntryId&gt;.title / .header / .status / .text-1 .. text-N / .note</c>.
    /// The ".title" key is implied by the id passed to <see cref="WikiEntryBuilder.Create"/>.
    /// </remarks>
    internal sealed class CodexPage
    {
        public string Id { get; }

        /// <summary>Number of body paragraphs, i.e. the N in text-1 .. text-N.</summary>
        public int Paragraphs { get; }

        /// <summary>
        /// True for the vanilla Vortex LTD memo layout:
        /// <code>
        /// Heading        .header  - the ALL-CAPS department line
        /// Text           .status  - "Classification: ...", "Status: ...", etc.
        /// Text x N       .text-N  - body paragraphs
        /// NarrativeText  .note    - the drone annotation in the orange box at the bottom
        /// </code>
        /// False for plain pages, which only have body paragraphs.
        /// </summary>
        public bool IsMemo { get; }

        private CodexPage(string id, int paragraphs, bool isMemo)
        {
            Id = id;
            Paragraphs = paragraphs;
            IsMemo = isMemo;
        }

        public static CodexPage Plain(string id, int paragraphs) => new(id, paragraphs, isMemo: false);

        public static CodexPage Memo(string id, int paragraphs) => new(id, paragraphs, isMemo: true);

        public string Key(string suffix) => $"wiki.{Id}.{suffix}";

        public void Register(CustomGameDataRegistrar.IGameDataHelper helper)
        {
            WikiEntryBuilder builder = WikiEntryBuilder.Create(Id).ShowInKnowledgePanel(true);

            if (IsMemo)
            {
                builder.AddHeadingLocalized(Key("header"))
                       .AddTextLocalized(Key("status"));
            }

            for (int i = 1; i <= Paragraphs; i++)
            {
                builder.AddTextLocalized(Key($"text-{i}"));
            }

            if (IsMemo)
            {
                builder.AddNarrativeTextLocalized(Key("note"));
            }

            helper.AddOrReplaceWikiEntry(Id, builder.Build());
        }
    }
}
