using System.Collections.Generic;

namespace StatuaNagrod.EditorTools
{
    // Kontrola okien czasowych banerów (i pór): zły tekst daty albo koniec przed początkiem.
    public static class ScheduleValidator
    {
        public static List<ProjectIssue> Validate(IReadOnlyList<BannerDefinition> banners)
        {
            var result = new List<ProjectIssue>();
            foreach (BannerDefinition banner in banners)
            {
                if (banner == null)
                    continue;

                bool invalid;
                DateWindow.Parse(banner.StartUtc, banner.EndUtc, out invalid);
                if (invalid)
                {
                    result.Add(Issue(banner, Loc.F("Baner „{0}” ma niepoprawne daty trwania (zły format albo koniec przed początkiem). Dopóki ich nie poprawisz, baner jest zawsze aktywny.", banner.DisplayName)));
                }
            }
            return result;
        }

        public static List<ProjectIssue> ValidateSeasons(IReadOnlyList<SeasonDefinition> seasons)
        {
            var result = new List<ProjectIssue>();
            foreach (SeasonDefinition season in seasons)
            {
                if (season == null)
                    continue;

                if (season.HasInvalidWindow)
                    result.Add(Issue(season, Loc.F("Pora „{0}” ma niepoprawne daty kalendarza (zły format albo koniec przed początkiem). Dopóki ich nie poprawisz, pora nie ma kalendarza.", season.DisplayName)));
            }
            return result;
        }

        internal static ProjectIssue Issue(UnityEngine.Object target, string message)
        {
            return new ProjectIssue(
                new ValidationIssue(IssueSeverity.Warning, IssueCode.InvalidDateWindow, string.Empty, string.Empty, string.Empty, string.Empty, -1, message), target);
        }
    }
}
