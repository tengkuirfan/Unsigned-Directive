namespace UnsignedDirective
{
    internal sealed class ModLogger
    {
        public static readonly ModLogger Root = new(null);

        private readonly string _prefix;

        private ModLogger(string? tag) => _prefix = tag == null ? UnsignedDirectiveMod.ModName : $"{UnsignedDirectiveMod.ModName} [{tag}]";

        public static ModLogger For(string tag) => new(tag);

        public void Info(string message) => UnsignedDirectiveMod.Logger.Info?.Log($"{_prefix}: {message}");
        public void Error(string message) => UnsignedDirectiveMod.Logger.Error?.Log($"{_prefix}: {message}");
    }
}
