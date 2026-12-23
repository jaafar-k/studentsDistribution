using System.Globalization;

using Microsoft.Extensions.Localization;

using StudentsDistribution.Shared;

namespace StudentsDistribution.Client.Shared
{
    public static class LocalizationExtensions
    {
        /// <summary>
        /// Formats "{key}.One" or "{key}.Other" with the count as {0}, followed by <paramref name="args"/>.
        /// Arabic resources word the Other form so it reads correctly for any number.
        /// </summary>
        public static string Plural(this IStringLocalizer localizer, string key, int count, params object[] args)
        {
            // French uses the singular for 0 too
            var one = count == 1 || (count == 0 && IsFrench);
            return localizer[$"{key}.{(one ? "One" : "Other")}", args.Prepend(count).ToArray()];
        }

        /// <summary>French name in the French UI; English otherwise, since the data has no Arabic names.</summary>
        public static string DisplayName(this SubjectViewModel subject)
            => DisplayName(subject.EnglishName, subject.FrenchName);

        /// <summary>Subject name for the UI language (see above), falling back to the other name when empty.</summary>
        public static string DisplayName(string? englishName, string? frenchName)
        {
            var (preferred, fallback) = IsFrench ? (frenchName, englishName) : (englishName, frenchName);
            return !string.IsNullOrWhiteSpace(preferred) ? preferred : fallback ?? "";
        }

        /// <summary>Exam date and time in the UI culture: long date for printouts, short date for tables.</summary>
        public static string ExamTime(this IStringLocalizer localizer, DateTime value, bool longDate = true)
            => localizer["Exam.DateTime", value.ToString(longDate ? "D" : "d"), value.ToString("t")];

        private static bool IsFrench => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fr";
    }
}
