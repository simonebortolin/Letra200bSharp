using SkiaSharp;

namespace Letra200bSharp
{
    /// <summary>
    /// The fonts labels can be rendered with: the system's, plus any the app brings along - a
    /// browser doesn't expose the system's fonts at all, so there the bundled ones are all there is.
    /// </summary>
    public static class FontCatalog
    {
        private static readonly Dictionary<string, (byte[] Regular, byte[] Bold)> Bundled = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>Every available family name, sorted.</summary>
        public static string[] Families =>
            SKFontManager.Default.FontFamilies.Concat(Bundled.Keys).Where(f => !string.IsNullOrEmpty(f)).Distinct().OrderBy(f => f).ToArray();

        /// <summary>Makes a font shipped with the app available under <paramref name="family"/>.</summary>
        public static void Register(string family, byte[] regular, byte[] bold) => Bundled[family] = (regular, bold);

        /// <summary>
        /// Creates a font. Bundled families have no italic cut, so theirs is slanted synthetically.
        /// On a system with no fonts of its own, an unknown family falls back to a bundled one -
        /// otherwise a label saved on another platform would render blank.
        /// </summary>
        internal static SKFont CreateFont(string family, SKFontStyle style, float size)
        {
            if (!Bundled.TryGetValue(family, out var files))
            {
                if (Bundled.Count == 0 || SKFontManager.Default.FontFamilyCount > 0)
                {
                    using var system = SKTypeface.FromFamilyName(family, style);
                    return new SKFont(system, size);
                }

                files = Bundled.Values.First();
            }

            using var data = SKData.CreateCopy(style.Weight >= (int)SKFontStyleWeight.SemiBold ? files.Bold : files.Regular);
            using var typeface = SKTypeface.FromData(data);
            return new SKFont(typeface, size) { SkewX = style.Slant == SKFontStyleSlant.Upright ? 0f : -0.25f };
        }
    }
}
