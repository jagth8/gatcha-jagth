using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace StatuaNagrod.EditorTools
{
    // Zakładka „Start”: główne menu Studio. Cztery duże kafelki z najczęstszymi czynnościami
    // (nowy baner, statua z dropami i grafiką, grafiki, podgląd statuy w prostej scenie) oraz skróty do reszty narzędzi.
    internal sealed class StudioStartTab : StudioTab
    {
        private bool creatingStatue;
        private string pendingNotice = string.Empty;

        public StudioStartTab(StudioContext context) : base(context)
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

            if (Ctx.StartStatueCreator)
            {
                creatingStatue = true;
                Ctx.StartStatueCreator = false;
            }

            if (creatingStatue)
            {
                page.Add(new StudioStatueCreator(OnStatueCreated, () =>
                {
                    creatingStatue = false;
                    ScheduleRebuild();
                }).Build());
                return;
            }

            if (!string.IsNullOrEmpty(pendingNotice))
            {
                page.Add(StudioUi.Callout(CalloutKind.Info, pendingNotice));
                pendingNotice = string.Empty;
            }

            StatueDefinition statue = Ctx.Statue;
            if (statue == null)
            {
                page.Add(StudioUi.Callout(CalloutKind.Warning,
                    Loc.T("W projekcie nie ma jeszcze żadnej statuy. Utwórz własną (przycisk „Nowa statua”) albo przykładowe dane, a potem dodawaj własne bannery, dropy i grafiki.")));
                VisualElement first = StudioUi.Row();
                first.Add(StudioUi.Btn(Loc.T("Nowa statua"), () =>
                {
                    creatingStatue = true;
                    ScheduleRebuild();
                }, Loc.T("Otwiera formularz nowej statuy z własnymi dropami, bannerami i ceną."), true));
                first.Add(StudioUi.Btn(Loc.T("Utwórz przykładowe dane"),
                    () => EditorApplication.ExecuteMenuItem("Tools/Statua Nagród/Utwórz przykładowe dane"),
                    Loc.T("Tworzy przykładową statuę, pule i nagrody, od których możesz zacząć.")));
                page.Add(first);
                return;
            }

            page.Add(BuildStatus(statue));

            page.Add(StudioUi.Text(Loc.T("Co chcesz zrobić?"), "sn-card-title"));
            VisualElement grid = StudioUi.Div("sn-start-grid");
            grid.Add(Tile(Loc.T("Dodaj nowy baner"),
                Loc.T("Nazwa, obrazek, wyróżnione dropy, punkty i gwarancja 50/50 w jednym formularzu."),
                () =>
                {
                    Ctx.StartBannerCreator = true;
                    Go(StudioTabIndex.Banners);
                }));
            grid.Add(Tile(Loc.T("Nowa statua"),
                Loc.T("Kolejna statua z własną pulą dropów, bannerami, ceną i walutą."),
                () =>
                {
                    creatingStatue = true;
                    ScheduleRebuild();
                }));
            grid.Add(Tile(Loc.T("Statua"),
                Loc.T("Dropy w puli i ich szanse, grafika statuy oraz własna waluta zamiast żetonów."),
                () => Go(StudioTabIndex.Statue)));
            grid.Add(Tile(Loc.T("Grafiki"),
                Loc.T("Własne obrazki banerów, nagród, pór roku, pul i materiałów oraz ramki rzadkości."),
                () => Go(StudioTabIndex.Art)));
            grid.Add(Tile(Loc.T("Przedmioty specjalne"),
                Loc.T("Złoty klucz i inne przedmioty, które otwierają skrzynkę z własną pulą i procentami rzadkości. Tu je tworzysz i znajdziesz."),
                () => Go(StudioTabIndex.Items)));
            grid.Add(Tile(Loc.T("Podgląd statuy"),
                Loc.T("Tworzy prostą scenę: tylko okno statuy i panel testowy do dodawania waluty, materiałów i przedmiotów."),
                StatuePreviewSceneBuilder.Create));
            page.Add(grid);

            page.Add(StudioUi.Text(Loc.T("Pozostałe narzędzia"), "sn-card-title", "sn-gap-top"));
            VisualElement more = StudioUi.Row();
            more.Add(Shortcut(Loc.T("Materiały"), StudioTabIndex.Materials));
            more.Add(Shortcut(Loc.T("Powiązania"), StudioTabIndex.Links));
            more.Add(Shortcut(Loc.T("Kalkulator"), StudioTabIndex.Calculator));
            more.Add(Shortcut(Loc.T("Symulator"), StudioTabIndex.Simulator));
            more.Add(Shortcut(Loc.T("Kontrola"), StudioTabIndex.Check));
            page.Add(more);

            page.Add(StudioGameSection.Build(Ctx, ShowMessage));
        }

        private void ShowMessage(string message)
        {
            pendingNotice = message ?? string.Empty;
            ScheduleRebuild();
        }

        private void OnStatueCreated(StatueDefinition statue, string message)
        {
            creatingStatue = false;
            pendingNotice = message;
            if (Ctx.SelectStatue != null)
                Ctx.SelectStatue(statue);
            ScheduleRebuild();
        }

        // Przebudowa po zakończeniu bieżącego kliknięcia, bo klikany przycisk leży w zawartości, którą podmieniamy.
        private void ScheduleRebuild()
        {
            Root.schedule.Execute(Rebuild);
        }

        private VisualElement BuildStatus(StatueDefinition statue)
        {
            VisualElement body;
            VisualElement card = StudioUi.Card(statue.DisplayName, out body);

            int drops = 0;
            if (statue.BasePool != null)
            {
                foreach (PoolEntry entry in statue.BasePool.Entries)
                {
                    if (entry != null && entry.reward != null)
                        drops++;
                }
            }

            int banners = 0;
            foreach (BannerDefinition banner in statue.Banners)
            {
                if (banner != null)
                    banners++;
            }

            body.Add(StudioUi.Wrapped(
                Loc.F("Dropy w puli: {0}. Bannery: {1}. Waluta: {2}. Koszt jednej próby: {3}.",
                    drops, banners, statue.CurrencyNames.Title, statue.CurrencyNames.Format(statue.TokenCostPerPull)),
                "sn-muted"));
            body.Add(StudioUi.Wrapped(
                Loc.T("Inną statuę wybierzesz na liście u góry okna."), "sn-muted", "sn-mini"));
            return card;
        }

        private static Button Tile(string title, string description, System.Action onClick)
        {
            var tile = new Button(onClick);
            tile.AddToClassList("sn-start-tile");

            Label titleLabel = StudioUi.Text(title, "sn-start-title");
            titleLabel.pickingMode = PickingMode.Ignore;
            tile.Add(titleLabel);

            Label descriptionLabel = StudioUi.Text(description, "sn-start-desc");
            descriptionLabel.pickingMode = PickingMode.Ignore;
            tile.Add(descriptionLabel);
            return tile;
        }

        private Button Shortcut(string label, int tabIndex)
        {
            Button button = StudioUi.Btn(label, () => Go(tabIndex));
            button.AddToClassList("sn-gap-right");
            return button;
        }

        // Przejście po zakończeniu bieżącego kliknięcia, bo klikany przycisk leży w zawartości, którą okno podmieni.
        private void Go(int tabIndex)
        {
            Root.schedule.Execute(() =>
            {
                if (Ctx.GoToTab != null)
                    Ctx.GoToTab(tabIndex);
            });
        }
    }
}
