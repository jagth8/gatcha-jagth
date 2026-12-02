using UnityEngine.UIElements;

namespace StatuaNagrod.EditorTools
{
    // Zakładka „Przedmioty”: lista przedmiotów specjalnych (np. złoty klucz), formularz nowego przedmiotu
    // i klucze eventowe z serwera. Przedmiot po utworzeniu trafia też na listę w scenie.
    internal sealed class StudioItemsTab : StudioTab
    {
        private string pendingNotice = string.Empty;

        public StudioItemsTab(StudioContext context) : base(context)
        {
        }

        public override void OnSearchChanged()
        {
            // Zakładka nie ma listy do filtrowania.
        }

        public override void Rebuild()
        {
            Content.Clear();
            VisualElement page = StudioUi.Div("sn-page");
            Content.Add(page);

            if (!string.IsNullOrEmpty(pendingNotice))
            {
                page.Add(StudioUi.Callout(CalloutKind.Ok, pendingNotice));
                pendingNotice = string.Empty;
            }

            page.Add(StudioUi.Wrapped(
                Loc.T("Jak to działa: 1. Utwórz przedmiot poniżej. 2. Dodatek sam wpisze go na listę w scenie. 3. W grze dajesz go graczowi przez AddSpecialItem(ID, ilość). 4. Gracz używa go w oknie statuy: Ekwipunek, kieszeń „Przedmioty kluczowe”, przycisk „Użyj”."),
                "sn-muted"));

            page.Add(StudioItemsSection.Build(Ctx, ShowMessage));
        }

        private void ShowMessage(string message)
        {
            pendingNotice = message ?? string.Empty;
            Root.schedule.Execute(Rebuild);
        }
    }
}
