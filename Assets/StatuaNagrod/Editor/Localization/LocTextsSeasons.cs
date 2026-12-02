using System;

namespace StatuaNagrod.EditorTools
{
    // Tłumaczenia: zakładka „Pory roku” w Studio. Klucz = polski tekst.
    internal static class LocTextsSeasons
    {
        internal static void Fill(Action<string, string, string> add)
        {
            add("Pory roku",
                "Seasons",
                "季節");
            add("Pory roku (np. Wiosna, Lato) dają statui osobne pule i grafiki na każdą porę. Tu tworzysz katalog pór i same pory. Ikony pór ustawisz w zakładce Grafiki, a pule pór w zakładce Statua.",
                "Seasons (e.g. Spring, Summer) give a statue separate pools and art for each season. Here you create the season catalog and the seasons themselves. Set season icons in the Art tab and season pools in the Statue tab.",
                "季節（春、夏など）ごとに、像に別々のプールとグラフィックを持たせられます。ここで季節カタログと季節を作成します。季節アイコンは「グラフィック」タブ、季節ごとのプールは「像」タブで設定します。");
            add("Katalog pór roku",
                "Season catalog",
                "季節カタログ");
            add("W projekcie nie ma jeszcze katalogu pór roku. Utwórz go jednym kliknięciem.",
                "The project has no season catalog yet. Create it with one click.",
                "プロジェクトにはまだ季節カタログがありません。ワンクリックで作成できます。");
            add("Utwórz katalog pór roku",
                "Create season catalog",
                "季節カタログを作成");
            add("Utworzono katalog pór roku.",
                "Season catalog created.",
                "季節カタログを作成しました。");
            add("Twoje pory roku",
                "Your seasons",
                "あなたの季節");
            add("Katalog nie ma jeszcze żadnej pory.",
                "The catalog has no seasons yet.",
                "カタログにはまだ季節がありません。");
            add("Nowa pora roku",
                "New season",
                "新しい季節");
            add("Nazwa (np. Wiosna)",
                "Name (e.g. Spring)",
                "名前（例：春）");
            add("Kolor",
                "Color",
                "色");
            add("Ikona pory",
                "Season icon",
                "季節のアイコン");
            add("Ikona obok nazwy pory w oknie statuy. Puste = sam tekst.",
                "Icon next to the season name in the statue window. Empty = text only.",
                "像ウィンドウで季節名の横に表示するアイコン。空欄＝テキストのみ。");
            add("Wpisz nazwę pory.",
                "Enter a season name.",
                "季節の名前を入力してください。");
            add("Dodaj porę",
                "Add season",
                "季節を追加");
            add("Dodano porę „{0}”.",
                "Season “{0}” added.",
                "季節「{0}」を追加しました。");
            add("Dodaj 4 pory: Wiosna, Lato, Jesień, Zima",
                "Add 4 seasons: Spring, Summer, Autumn, Winter",
                "4つの季節を追加：春・夏・秋・冬");
            add("Dodano cztery pory roku.",
                "Four seasons added.",
                "4つの季節を追加しました。");
            add("W projekcie nie ma katalogu pór roku, więc nie ma czego tu ustawiać. Utwórz go w zakładce Pory roku.",
                "The project has no season catalog, so there is nothing to set here. Create one in the Seasons tab.",
                "プロジェクトに季節カタログがないため、ここで設定するものはありません。「季節」タブで作成してください。");
        }
    }
}
