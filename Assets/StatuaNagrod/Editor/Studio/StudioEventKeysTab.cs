using UnityEngine.UIElements;

namespace StatuaNagrod.EditorTools
{
    // Zakładka „Klucze eventowe”: adres serwera z kluczami, test adresu i przykład pliku JSON.
    internal sealed class StudioEventKeysTab : StudioTab
    {
        public StudioEventKeysTab(StudioContext context) : base(context)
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
            page.Add(StudioItemsSection.BuildKeys(Ctx, ShowMessage));
        }

        private void ShowMessage(string message)
        {
            Root.schedule.Execute(Rebuild);
        }
    }
}
