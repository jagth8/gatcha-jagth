using System;

namespace StatuaNagrod.EditorTools
{
    // Tłumaczenia: szczegóły pory (kalendarz, dodatkowe nagrody, banery). Klucz = polski tekst.
    internal static class LocTextsSeasonDetails
    {
        internal static void Fill(Action<string, string, string> add)
        {
            add("Kiedy trwa (opcjonalnie)",
                "When it runs (optional)",
                "期間（任意）");
            add("W tym okresie (czas UTC) pora włącza się sama, niezależnie od ręcznego przełączania. Puste pola = pora bez kalendarza.",
                "During this period (UTC) the season switches on by itself, regardless of manual switching. Empty fields = season without a calendar.",
                "この期間（UTC）中、手動切り替えに関係なく季節が自動的に有効になります。空欄 = カレンダーなしの季節。");
            add("Dodatkowe nagrody w tej porze",
                "Bonus rewards in this season",
                "この季節のボーナス報酬");
            add("Po każdym losowaniu statua rzuca osobno na każdą z tych nagród (poza zwykłą pulą), ale tylko gdy ta pora obowiązuje.",
                "After every draw the statue rolls separately for each of these rewards (outside the normal pool), but only while this season applies.",
                "抽選のたびに、像はこれらの報酬それぞれについて（通常のプールとは別に）個別に抽選します。この季節が有効な間のみです。");
            add("Szansa %",
                "Chance %",
                "確率 %");
            add("Ta pora nie ma dodatkowych nagród.",
                "This season has no bonus rewards.",
                "この季節にはボーナス報酬がありません。");
            add("Dodaj dodatkową nagrodę",
                "Add a bonus reward",
                "ボーナス報酬を追加");
            add("Banery w tej porze",
                "Banners in this season",
                "この季節のバナー");
            add("Zaznaczony baner jest widoczny tylko w zaznaczonych porach. Baner bez żadnego zaznaczenia jest widoczny zawsze.",
                "A ticked banner is visible only in the ticked seasons. A banner with no ticks is always visible.",
                "チェックしたバナーは、チェックした季節にのみ表示されます。どこにもチェックのないバナーは常に表示されます。");
            add("W projekcie nie ma jeszcze banerów. Utworzysz je w zakładce Bannery.",
                "There are no banners in the project yet. You create them in the Banners tab.",
                "プロジェクトにはまだバナーがありません。バナータブで作成します。");
            add("Pory: baner jest widoczny w każdej porze. Przypiszesz go do pór w zakładce „Pory roku”.",
                "Seasons: the banner is visible in every season. You assign it to seasons in the Seasons tab.",
                "季節: このバナーはすべての季節で表示されます。季節タブで季節に割り当てます。");
            add("Pory: {0}. Zmienisz to w zakładce „Pory roku”.",
                "Seasons: {0}. You change this in the Seasons tab.",
                "季節: {0}。変更は季節タブで行います。");
            add("Dzień pory zaczyna się domyślnie o 7:00 czasu z Twojego komputera (teraz to {0} UTC). Czasy w kalendarzu są w UTC.",
                "By default a season day starts at 7:00 of your computer's time (that is {0} UTC now). Calendar times are UTC.",
                "1日は既定で、お使いのコンピューターの時刻の7:00に始まります（現在は {0} UTC）。カレンダーの時刻はUTCです。");
            add("Ile dni trwa pora",
                "How many days the season lasts",
                "季節の日数");
            add("Wpisz liczbę dni (czas rzeczywisty). Koniec pory ustawi się sam: początek + tyle dni. Najpierw wybierz początek.",
                "Enter the number of days (real time). The end is set automatically: start + that many days. Pick the start first.",
                "日数（実時間）を入力すると、終了は開始＋その日数に自動設定されます。先に開始を選んでください。");
            add("Ustaw koniec",
                "Set the end",
                "終了を設定");
            add("Koniec = początek + podana liczba dni, o sekundę przed następnym początkiem dnia.",
                "End = start + the given number of days, one second before the next day starts.",
                "終了 = 開始 + 指定日数（次の日の開始の1秒前）。");
            add("Dodaj nagrodę z listy",
                "Add a reward from the list",
                "リストから報酬を追加");
            add("Szukaj nagrody",
                "Search rewards",
                "報酬を検索");
            add("Są jeszcze inne nagrody: zawęź wyszukiwanie.",
                "There are more rewards: narrow the search.",
                "他にも報酬があります。検索を絞り込んでください。");
            add("Dodaj",
                "Add",
                "追加");
            add("Termin banera = termin pory",
                "Banner dates = season dates",
                "バナー期間 = 季節期間");
            add("Przepisuje daty tej pory do banera: baner będzie aktywny tylko w tym terminie.",
                "Copies this season's dates to the banner: the banner will be active only in this period.",
                "この季節の日付をバナーにコピーします。バナーはこの期間のみ有効になります。");
            add("termin banera: bez limitu",
                "banner dates: no limit",
                "バナー期間: 制限なし");
            add("termin banera: {0} – {1}",
                "banner dates: {0} – {1}",
                "バナー期間: {0} – {1}");
            add("Dokładne daty w UTC (zaawansowane)",
                "Exact dates in UTC (advanced)",
                "正確な日付（UTC・上級者向け）");
            add("Używane tylko wtedy, gdy nie wybrano pierwszego dnia powyżej. Te same daty obowiązują wszystkich graczy.",
                "Used only when no first day is chosen above. The same dates apply to all players.",
                "上で初日を選んでいない場合のみ使用されます。同じ日付がすべてのプレイヤーに適用されます。");
            add("Pora zaczyna się o ustalonej godzinie (domyślnie 7:00) czasu każdego gracza, według zegara jego urządzenia, i trwa tyle dni, ile wpiszesz.",
                "The season starts at a fixed hour (7:00 by default) of each player's time, by their device clock, and lasts the number of days you enter.",
                "季節は各プレイヤーの端末の時計で決まった時刻（既定は7:00）に始まり、入力した日数だけ続きます。");
            add("Pierwszy dzień",
                "First day",
                "初日");
            add("Czas rzeczywisty. 0 = pora bez końca.",
                "Real time. 0 = season without an end.",
                "実時間。0 = 終了なし。");
            add("Dzień zaczyna się o godzinie (0-23)",
                "Day starts at hour (0-23)",
                "1日の開始時刻（0〜23）");
            add("bez końca",
                "no end",
                "終了なし");
            add("U Ciebie pora trwa od {0} do {1} (zegar tego komputera).",
                "On your computer the season runs from {0} to {1}.",
                "このコンピューターの時計では、季節は {0} から {1} までです。");
            add("Wszystkie ustawienia pory",
                "All season settings",
                "季節のすべての設定");
            add("Ta pora nie ma kalendarza: włącza ją tylko ręczne przełączanie w grze.",
                "This season has no calendar: only manual switching in the game turns it on.",
                "この季節にはカレンダーがありません。ゲーム内の手動切り替えでのみ有効になります。");
            add("Ta pora trwa teraz (według kalendarza).",
                "This season is running now (according to its calendar).",
                "この季節は現在（カレンダーに従って）進行中です。");
            add("Ta pora jeszcze nie trwa. Zacznie się {0}.",
                "This season is not running yet. It starts {0}.",
                "この季節はまだ始まっていません。開始: {0}。");
            add("Ta pora już się skończyła ({0}).",
                "This season has already ended ({0}).",
                "この季節はすでに終了しました（{0}）。");
            add("W tym okresie trwa inna pora z późniejszym początkiem.",
                "Another season with a later start is running in this period.",
                "この期間は、開始が後の別の季節が進行中です。");
        }
    }
}
