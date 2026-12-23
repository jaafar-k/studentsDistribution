using System.Globalization;
using System.Resources;

namespace StudentsDistribution.Server.Resources
{
    // User-facing API messages (Messages.resx + .fr/.ar satellites), resolved for CultureInfo.CurrentUICulture,
    // which request localization sets from Accept-Language. Static so exceptions and services built without DI can use it.
    public static class Messages
    {
        private static readonly ResourceManager _resources = new(typeof(Messages));

        public static string Get(string name, params object?[] args)
        {
            var format = _resources.GetString(name)
                ?? throw new ArgumentException($"Missing message resource '{name}'", nameof(name));
            return args.Length == 0 ? format : string.Format(CultureInfo.CurrentCulture, format, args);
        }

        /// <summary>French name for a French request; English otherwise. Falls back to the other name when empty.</summary>
        public static string SubjectName(string? englishName, string? frenchName)
        {
            bool french = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fr";
            var (preferred, fallback) = french ? (frenchName, englishName) : (englishName, frenchName);
            return !string.IsNullOrWhiteSpace(preferred) ? preferred : fallback ?? "";
        }

        // Only the UI culture follows the request; formatting culture stays the server's.
        // ar-LB (sent by the client) and ar both resolve to Messages.ar.resx.
        public static RequestLocalizationOptions CreateRequestLocalizationOptions()
        {
            string[] uiCultures = ["en", "fr", "ar-LB", "ar"];
            return new RequestLocalizationOptions
            {
                DefaultRequestCulture = new(CultureInfo.CurrentCulture, CultureInfo.GetCultureInfo("en")),
                SupportedCultures = [CultureInfo.CurrentCulture],
                SupportedUICultures = uiCultures.Select(CultureInfo.GetCultureInfo).ToList()
            };
        }
    }
}
