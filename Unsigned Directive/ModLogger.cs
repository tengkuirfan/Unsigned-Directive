namespace UnsignedDirective
{
    /// <summary>
    /// Prefixes every log line with the mod name and an optional subsystem tag,
    /// e.g. "Unsigned Directive [ros1]: hooked ...".
    /// </summary>
    /// <remarks>
    /// Each subsystem keeps one as a static field: <c>private static readonly ModLogger Log = ModLogger.For("badge");</c>
    /// Everything is null-safe, so logging before the mod constructor has run is a no-op rather than a crash.
    /// </remarks>
    internal sealed class ModLogger
    {
        public static readonly ModLogger Root = new(null);

        private readonly string _prefix;

        private ModLogger(string? tag)
        {
            _prefix = tag == null ? UnsignedDirectiveMod.ModName : $"{UnsignedDirectiveMod.ModName} [{tag}]";
        }

        public static ModLogger For(string tag)
        {
            return new ModLogger(tag);
        }

        public void Info(string message)
        {
            UnsignedDirectiveMod.Logger?.Info?.Log($"{_prefix}: {message}");
        }

        public void Warning(string message)
        {
            UnsignedDirectiveMod.Logger?.Warning?.Log($"{_prefix}: {message}");
        }

        public void Error(string message)
        {
            UnsignedDirectiveMod.Logger?.Error?.Log($"{_prefix}: {message}");
        }
    }
}
