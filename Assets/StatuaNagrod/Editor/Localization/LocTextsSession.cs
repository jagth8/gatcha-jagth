using System;

namespace StatuaNagrod.EditorTools
{
    // Tłumaczenia: zapis i odczyt sesji symulatora (zakładka Symulator) oraz komunikaty błędów pliku sesji. Klucz = polski tekst.
    internal static class LocTextsSession
    {
        internal static void Fill(Action<string, string, string> add)
        {
            add("Zapisz sesję…",
                "Save session…",
                "セッションを保存…");
            add("Zapisuje ustawienia i wynik ostatniej symulacji do pliku JSON, żeby do niego wrócić albo porównać go z inną symulacją.",
                "Saves the settings and the result of the last simulation to a JSON file, so you can come back to it or compare it with another simulation.",
                "直近のシミュレーションの設定と結果をJSONファイルに保存します。後で戻ったり、別のシミュレーションと比較したりできます。");
            add("Wczytaj sesję…",
                "Load session…",
                "セッションを読み込み…");
            add("Wczytuje zapisaną sesję: ustawia liczbę prób i ziarno z pliku oraz pokazuje porównanie z bieżącym wynikiem.",
                "Loads a saved session: sets the number of trials and the seed from the file and shows a comparison with the current result.",
                "保存したセッションを読み込みます。ファイルの試行回数とシードを設定し、現在の結果との比較を表示します。");
            add("Zapis sesji",
                "Saving the session",
                "セッションの保存");
            add("Najpierw uruchom symulację, potem zapisz jej sesję.",
                "Run a simulation first, then save its session.",
                "先にシミュレーションを実行してから、そのセッションを保存してください。");
            add("Zapisz sesję symulatora",
                "Save simulator session",
                "シミュレーターのセッションを保存");
            add("Nie udało się zapisać pliku: {0}",
                "Could not save the file: {0}",
                "ファイルを保存できませんでした: {0}");
            add("Statua Nagród: sesja symulatora zapisana: {0}",
                "Statua Nagród: simulator session saved: {0}",
                "Statua Nagród: シミュレーターのセッションを保存しました: {0}");
            add("Wczytaj sesję symulatora",
                "Load simulator session",
                "シミュレーターのセッションを読み込み");
            add("Wczytanie sesji",
                "Loading the session",
                "セッションの読み込み");
            add("Nie udało się odczytać pliku: {0}",
                "Could not read the file: {0}",
                "ファイルを読み込めませんでした: {0}");
            add("Wczytana sesja: statua „{0}”, pula „{1}”, {2}",
                "Loaded session: statue \"{0}\", pool \"{1}\", {2}",
                "読み込んだセッション: 像「{0}」、プール「{1}」、{2}");
            add("Zapisano: {0}",
                "Saved: {0}",
                "保存日時: {0}");
            add("Baner: {0}  •  poziom: {1}  •  mnożnik ilości: ×{2}",
                "Banner: {0}  •  level: {1}  •  quantity multiplier: ×{2}",
                "バナー: {0}  •  レベル: {1}  •  数量倍率: ×{2}");
            add("Liczba prób i ziarno zostały ustawione z pliku. Uruchom symulację, żeby zobaczyć porównanie z zapisaną sesją.",
                "The number of trials and the seed were set from the file. Run the simulation to see the comparison with the saved session.",
                "試行回数とシードをファイルから設定しました。シミュレーションを実行すると、保存したセッションとの比較が表示されます。");
            add("Zapisana sesja ma inne ustawienia (statua, pora, baner, poziom albo mnożnik) niż bieżący raport, więc różnice mogą wynikać także z nich.",
                "The saved session has different settings (statue, season, banner, level or multiplier) than the current report, so the differences may also come from them.",
                "保存したセッションは、現在のレポートと設定（像、季節、バナー、レベル、倍率）が異なるため、差はそれらによる可能性もあります。");
            add("Kopiuj zapisany raport do schowka",
                "Copy the saved report to the clipboard",
                "保存したレポートをクリップボードにコピー");
            add("Zamknij wczytaną sesję",
                "Close the loaded session",
                "読み込んだセッションを閉じる");
            add("Rzadkie lub lepsze: zapisane {0}, teraz {1} ({2})",
                "Rare or better: saved {0}, now {1} ({2})",
                "レア以上: 保存時 {0}、現在 {1}（{2}）");
            add("Zapisane",
                "Saved",
                "保存時");
            add("Teraz",
                "Now",
                "現在");
            add("Różnica",
                "Difference",
                "差");
            add("Plik jest pusty.",
                "The file is empty.",
                "ファイルが空です。");
            add("To nie jest poprawny plik sesji symulatora (uszkodzony JSON).",
                "This is not a valid simulator session file (broken JSON).",
                "シミュレーターのセッションファイルとして正しくありません（JSONが壊れています）。");
            add("To nie jest plik sesji symulatora Statuy Nagród.",
                "This is not a Statua Nagród simulator session file.",
                "Statua Nagród のシミュレーターのセッションファイルではありません。");
            add("Plik pochodzi z nowszej wersji dodatku (format {0}, ta wersja zna format {1}). Zaktualizuj dodatek.",
                "The file comes from a newer version of the add-on (format {0}, this version knows format {1}). Update the add-on.",
                "このファイルはアドオンの新しいバージョンのものです（形式 {0}、このバージョンが扱えるのは形式 {1}）。アドオンを更新してください。");
            add("Plik sesji ma nieprawidłowe dane (liczba prób albo lista nagród).",
                "The session file has invalid data (the number of trials or the reward list).",
                "セッションファイルのデータが不正です（試行回数または報酬リスト）。");
        }
    }
}
