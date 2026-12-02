using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace StatuaNagrod.EditorTools
{
    // Numery zakładek okna Studio (kolejność w pasku po lewej). Używa ich nawigacja z zakładki „Start”.
    internal static class StudioTabIndex
    {
        public const int Start = 0;
        public const int Statue = 1;
        public const int Banners = 2;
        public const int Art = 3;
        public const int Materials = 4;
        public const int Links = 5;
        public const int Calculator = 6;
        public const int Simulator = 7;
        public const int Check = 8;
        public const int Items = 9;
        public const int EventKeys = 10;
        public const int Seasons = 11;
    }

    // Wspólny stan okna Studio: wybrana statua, pora i wpisany tekst wyszukiwania.
    internal sealed class StudioContext
    {
        public StatueDefinition Statue;
        public string SeasonId = string.Empty;

        // Baner wybrany w zakładce „Bannery” (ID). Używa go Symulator. Puste = losowanie bez banera.
        public string BannerId = string.Empty;

        // Przejście do innej zakładki (ustawia okno Studio). Używa go zakładka „Start”.
        public Action<int> GoToTab;

        // Ustawiane przez „Start”: zakładka Bannery po otwarciu od razu pokazuje kreator „Dodaj nowy baner”.
        public bool StartBannerCreator;

        // Ustawiane przez przyciski „Nowa statua” (nagłówek, zakładka Statua): strona Start po otwarciu od razu pokazuje kreator.
        public bool StartStatueCreator;

        // Odświeża listę statui w oknie i wybiera świeżo utworzoną (ustawia okno Studio).
        public Action<StatueDefinition> SelectStatue;

        // Podgląd z nagłówka okna: poziom (np. Ognika) i mnożnik ilości używane przez Kalkulator i Symulator.
        // Nie zmieniają danych ani zapisu gry.
        public int OgnikLevel;
        public int QuantityMultiplier = 1;

        // Nazwa poziomu nadana przez autora w statui; bez niej „Poziom”.
        public string LevelName
        {
            get
            {
                string name = Statue != null && Statue.RateUp != null ? Statue.RateUp.levelName : null;
                return string.IsNullOrWhiteSpace(name) ? Loc.T("Poziom") : name.Trim();
            }
        }

        public PullModifiers Modifiers
        {
            get { return new PullModifiers(OgnikLevel, QuantityMultiplier); }
        }

        // Dopisek do Kalkulatora i Symulatora, gdy podgląd Ognika albo mnożnika jest włączony. Pusty, gdy oba są domyślne.
        public string PreviewNote
        {
            get
            {
                if (OgnikLevel <= 0 && QuantityMultiplier <= 1)
                    return string.Empty;

                string note = Loc.T("Podgląd z nagłówka okna:");
                if (OgnikLevel > 0)
                    note += " " + Loc.F("{0} poz. {1} (zwiększona szansa nagród z sekcji „Zwiększona szansa”)", LevelName, OgnikLevel);
                if (QuantityMultiplier > 1)
                    note += (OgnikLevel > 0 ? "," : string.Empty) + " " + Loc.F("ilość nagród ×{0}", QuantityMultiplier);
                return note + Loc.T(". Ustaw 0 i 1, żeby zobaczyć czystą pulę.");
            }
        }

        public string Search = string.Empty;
        public readonly List<StatueDefinition> Statues = new List<StatueDefinition>();
    }

    // Jedna zakładka okna Studio. Root to element wstawiany do okna (zwykle przewijany),
    // a Content to miejsce, w które zakładka dodaje swoje elementy.
    internal abstract class StudioTab
    {
        protected StudioTab(StudioContext context, bool scrollable = true)
        {
            Ctx = context;
            if (scrollable)
            {
                var scroll = new ScrollView(ScrollViewMode.Vertical);
                scroll.AddToClassList("sn-tab");
                Root = scroll;
                Content = scroll.contentContainer;
            }
            else
            {
                Root = StudioUi.Div("sn-tab");
                Content = Root;
            }
        }

        protected StudioContext Ctx { get; }

        public VisualElement Root { get; }

        protected VisualElement Content { get; }

        // Buduje zawartość od nowa. Wołane po zmianie statuy, pory, projektu albo po Ctrl+Z.
        public abstract void Rebuild();

        // Zmiana tekstu w polu wyszukiwania. Domyślnie przebudowuje całą zakładkę.
        public virtual void OnSearchChanged()
        {
            Rebuild();
        }

        public virtual void Dispose()
        {
        }
    }
}
