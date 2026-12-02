using System.Collections.Generic;
using UnityEngine.UIElements;

namespace StatuaNagrod.EditorTools
{
    // Zakładka „Kontrola”: sprawdza wszystkie statuy, pule, nagrody i materiały naraz (ProjectValidator).
    internal sealed class StudioCheckTab : StudioTab
    {
        private List<ProjectIssue> issues;

        public StudioCheckTab(StudioContext context) : base(context)
        {
        }

        public override void Rebuild()
        {
            issues = ProjectValidator.ValidateAll();
            Render();
        }

        public override void OnSearchChanged()
        {
            Render();
        }

        private void Render()
        {
            Content.Clear();
            VisualElement page = StudioUi.Div("sn-page");
            Content.Add(page);

            VisualElement top = StudioUi.Row();
            top.Add(StudioUi.Btn(Loc.T("Sprawdź cały projekt"), () =>
            {
                issues = ProjectValidator.ValidateAll();
                Render();
            }, null, true));
            page.Add(top);

            if (issues == null || issues.Count == 0)
            {
                page.Add(StudioUi.Callout(CalloutKind.Ok,
                    Loc.T("Nie znaleziono żadnych problemów w statuach, pulach, nagrodach i materiałach.")));
                return;
            }

            int errors = 0;
            int warnings = 0;
            foreach (ProjectIssue item in issues)
            {
                if (item.Issue.Severity == IssueSeverity.Error)
                    errors++;
                else
                    warnings++;
            }

            VisualElement stats = StudioUi.Div("sn-stats", "sn-gap-top");
            stats.Add(StudioUi.Stat(errors.ToString(), Loc.T("Błędy")));
            stats.Add(StudioUi.Stat(warnings.ToString(), Loc.T("Ostrzeżenia")));
            page.Add(stats);

            foreach (ProjectIssue item in issues)
            {
                if (!SearchText.Matches(Ctx.Search, item.Issue.Message, item.Issue.StatueName, item.Issue.PoolName))
                    continue;

                CalloutKind kind = item.Issue.Severity == IssueSeverity.Error ? CalloutKind.Error : CalloutKind.Warning;
                page.Add(StudioUi.CalloutWithPing(kind, item.Issue.Message, item.Target));
            }
        }
    }
}
