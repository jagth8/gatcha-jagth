using System;

namespace StatuaNagrod.EditorTools
{
    // Tłumaczenia: kalendarz i daty banerów. Klucz = polski tekst.
    internal static class LocTextsCalendar
    {
        internal static void Fill(Action<string, string, string> add)
        {
            add("Pora „{0}” ma niepoprawne daty kalendarza (zły format albo koniec przed początkiem). Dopóki ich nie poprawisz, pora nie ma kalendarza.",
                "Season \"{0}\" has invalid calendar dates (bad format or end before start). Until you fix them, the season has no calendar.",
                "季節「{0}」のカレンダー日付が正しくありません（形式が不正、または終了が開始より前）。修正するまで、この季節にはカレンダーがありません。");
            add("Wybierz datę",
                "Pick a date",
                "日付を選択");
            add("Bez limitu",
                "No limit",
                "制限なし");
            add("Godzina (HH:mm, UTC)",
                "Time (HH:mm, UTC)",
                "時刻（HH:mm、UTC）");
            add("Pn",
                "Mon",
                "月");
            add("Wt",
                "Tue",
                "火");
            add("Śr",
                "Wed",
                "水");
            add("Cz",
                "Thu",
                "木");
            add("Pt",
                "Fri",
                "金");
            add("So",
                "Sat",
                "土");
            add("Nd",
                "Sun",
                "日");
            add("Czas trwania (opcjonalnie)",
                "Duration (optional)",
                "期間（任意）");
            add("Baner pokaże się graczom tylko w tym okresie (czas UTC). Bez dat jest dostępny zawsze. Przydaje się do eventów: po dacie końca baner sam znika.",
                "The banner is shown to players only during this period (UTC). Without dates it is always available. Handy for events: after the end date the banner disappears on its own.",
                "バナーはこの期間（UTC）のみプレイヤーに表示されます。日付を指定しない場合は常に利用可能です。イベントに便利で、終了日を過ぎるとバナーは自動的に消えます。");
            add("Od",
                "From",
                "開始");
            add("Do",
                "To",
                "終了");
            add("Początek trwania",
                "Start of duration",
                "開始日時");
            add("Koniec trwania",
                "End of duration",
                "終了日時");
            add("Baner „{0}” ma niepoprawne daty trwania (zły format albo koniec przed początkiem). Dopóki ich nie poprawisz, baner jest zawsze aktywny.",
                "Banner “{0}” has invalid duration dates (bad format or end before start). Until you fix them, the banner is always active.",
                "バナー「{0}」の期間の日付が不正です（形式が誤っているか、終了が開始より前）。修正するまで、このバナーは常に有効です。");
        }
    }
}
