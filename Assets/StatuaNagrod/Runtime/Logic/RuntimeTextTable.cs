using System.Collections.Generic;

namespace StatuaNagrod
{
    // Tabela tłumaczeń okna gracza: polski tekst → { angielski, japoński }.
    // Teksty z {0}, {1} to szablony: znaczniki muszą zostać w tłumaczeniu (szyk zdania może być inny).
    public static class RuntimeTextTable
    {
        public static readonly Dictionary<string, string[]> Entries = Build();

        private static Dictionary<string, string[]> Build()
        {
            var t = new Dictionary<string, string[]>();
            Add(t, "Ekwipunek", "Inventory", "インベントリ");
            Add(t, "Materiały", "Materials", "素材");
            Add(t, "Waluta", "Currency", "通貨");
            Add(t, "Przedmioty kluczowe", "Key items", "大切なもの");
            Add(t, "Klucze eventowe", "Event keys", "イベントキー");
            Add(t, "Sortuj:", "Sort:", "並べ替え:");
            Add(t, "Nazwa", "Name", "名前");
            Add(t, "Ilość", "Amount", "数量");
            Add(t, "Odśwież klucze", "Refresh keys", "キーを更新");
            Add(t, "Wróć", "Back", "戻る");
            Add(t, "Użyj", "Use", "使う");
            Add(t, "Tu jeszcze nic nie ma.", "Nothing here yet.", "まだ何もありません。");
            Add(t, "Nieznany przedmiot.", "Unknown item.", "不明なアイテムです。");
            Add(t, "Pobieram klucze z serwera…", "Fetching keys from the server…", "サーバーからキーを取得中…");
            Add(t, "Klucze pobrane (nowe lub przedłużone: {0}).", "Keys fetched (new or extended: {0}).", "キーを取得しました(新規または延長: {0})。");
            Add(t, "Nie udało się pobrać kluczy: {0}", "Could not fetch keys: {0}", "キーを取得できませんでした: {0}");
            Add(t, "zostało dni: {0}", "days left: {0}", "残り日数: {0}");
            Add(t, "zostało godz.: {0}", "hours left: {0}", "残り時間: {0}");
            Add(t, "mniej niż godzina", "less than an hour", "1時間未満");
            Add(t, "do {0}", "until {0}", "{0} まで");

            Add(t, "Saldo:", "Balance:", "所持:");
            Add(t, "Pula: {0}", "Pool: {0}", "プール: {0}");
            Add(t, "pora {0}", "season {0}", "シーズン {0}");
            Add(t, "Koszt: {0} za próbę  •  ×{1} = {2}", "Cost: {0} per draw  •  ×{1} = {2}", "コスト: 1回 {0}  •  ×{1} = {2}");
            Add(t, "Losuj ×1", "Draw ×1", "1回引く");
            Add(t, "Losuj ×10", "Draw ×10", "10回引く");
            Add(t, "Losuj ×{0}", "Draw ×{0}", "{0}回引く");
            Add(t, "Zamknij (Esc)", "Close (Esc)", "閉じる (Esc)");
            Add(t, "Wymiana", "Exchange", "交換");
            Add(t, "Nagroda", "Reward", "報酬");
            Add(t, "Nagroda (przewiń kółkiem myszy)", "Reward (scroll with the mouse wheel)", "報酬(マウスホイールでスクロール)");
            Add(t, "Szansa", "Chance", "確率");
            Add(t, "W gwarancji", "In guarantee", "天井対象");
            Add(t, "Ostatni wynik", "Last result", "前回の結果");
            Add(t, "Ostatni wynik (seria ×{0})", "Last result (series ×{0})", "前回の結果(連続 ×{0})");
            Add(t, "Tu pojawi się wynik losowania.", "The draw result will appear here.", "ここに抽選結果が表示されます。");
            Add(t, "Tu pojawi się wynik użycia materiałów.", "The result of using materials will appear here.", "ここに素材を使った結果が表示されます。");
            Add(t, "Tu pojawi się wynik wymiany.", "The exchange result will appear here.", "ここに交換の結果が表示されます。");
            Add(t, "Losowanie…", "Drawing…", "抽選中…");
            Add(t, "gwarancja", "guarantee", "天井");
            Add(t, "bonus pory", "season bonus", "シーズンボーナス");
            Add(t, "Baner:", "Banner:", "バナー:");
            Add(t, "punkty: <b>{0}</b>  (+{1} za próbę)", "points: <b>{0}</b>  (+{1} per draw)", "ポイント: <b>{0}</b>  (1回につき +{1})");
            Add(t, "ilość ×{0}", "amount ×{0}", "数量 ×{0}");
            Add(t, "Naciśnij [{0}]: {1}", "Press [{0}]: {1}", "[{0}] を押す: {1}");
            Add(t, "Poziom {0}", "Level {0}", "レベル {0}");
            Add(t, "{0} poz. {1}", "{0} lvl {1}", "{0} Lv.{1}");
            Add(t, "{0}: większa szansa na {1}.", "{0}: higher chance of {1}.", "{0}: {1} の確率アップ。");
            Add(t, "Ilość nagród ×{0}.", "Reward amount ×{0}.", "報酬の数量 ×{0}。");

            Add(t, "Materiały: {0}", "Materials: {0}", "素材: {0}");
            Add(t, "Pula z włożonych materiałów", "Pool from the inserted materials", "投入した素材のプール");
            Add(t, "Użyj materiałów", "Use materials", "素材を使う");
            Add(t, "Powtórz z tymi samymi", "Repeat with the same", "同じ素材でもう一度");
            Add(t, "Sztuk: {0}/{1}  •  rodzajów: {2}/{3}  •  losowanie jest darmowe", "Pieces: {0}/{1}  •  kinds: {2}/{3}  •  the draw is free", "個数: {0}/{1}  •  種類: {2}/{3}  •  抽選は無料");
            Add(t, "masz ×{0}", "you have ×{0}", "所持 ×{0}");
            Add(t, "Potwór: {0}", "Monster: {0}", "モンスター: {0}");
            Add(t, "Losowań: {0}", "Draws: {0}", "抽選回数: {0}");
            Add(t, "pula ustawiona ręcznie dla tej kombinacji", "pool set by hand for this combination", "この組み合わせは手動設定のプール");
            Add(t, "(z mieszanki)", "(from the mix)", "(ミックス)");
            Add(t, "Włóż materiały, a statua policzy pulę.", "Insert materials and the statue will work out the pool.", "素材を入れると、像がプールを計算します。");
            Add(t, "Włóż co najmniej jeden materiał.", "Insert at least one material.", "素材を1つ以上入れてください。");
            Add(t, "Do statuy można włożyć najwyżej {0}.", "You can insert at most {0} into the statue.", "像に入れられるのは最大 {0} です。");
            Add(t, "Każdy materiał można włożyć tylko raz.", "Each material can be inserted only once.", "同じ素材は1回しか入れられません。");
            Add(t, "Ta statua nie przyjmuje materiału „{0}”.", "This statue does not accept the material “{0}”.", "この像は素材「{0}」を受け付けません。");
            Add(t, "Ta statua nie przyjmuje materiałów.", "This statue does not accept materials.", "この像は素材を受け付けません。");
            Add(t, "Za dużo sztuk: najwyżej {0} naraz.", "Too many pieces: at most {0} at once.", "個数が多すぎます。一度に最大 {0} 個です。");
            Add(t, "Za dużo sztuk: statua przyjmuje najwyżej {0} naraz, a włożono {1}.", "Too many pieces: the statue takes at most {0} at once, but {1} were inserted.", "個数が多すぎます。像は一度に最大 {0} 個ですが、{1} 個入っています。");
            Add(t, "Brakuje materiału „{0}”: potrzeba {1}, masz {2}.", "Missing material “{0}”: need {1}, you have {2}.", "素材「{0}」が足りません。必要 {1}、所持 {2}。");
            Add(t, "Ilość materiału „{0}” musi wynosić co najmniej 1.", "The amount of material “{0}” must be at least 1.", "素材「{0}」の数量は1以上にしてください。");
            Add(t, "Materiał „{0}” ma dropy tylko w mieszance: włóż go razem z innym materiałem (albo z tym, którego wymaga drop).", "Material “{0}” drops only in a mix: insert it together with another material (or the one the drop requires).", "素材「{0}」はミックスでのみドロップします。別の素材(またはドロップが要求する素材)と一緒に入れてください。");
            Add(t, "Materiał „{0}” nie ma żadnych dropów: ustaw suwaki w oknie edytora.", "Material “{0}” has no drops: set the sliders in the editor window.", "素材「{0}」にはドロップがありません。エディタウィンドウでスライダーを設定してください。");
            Add(t, "Materiał „{0}” ma {1}.", "Material “{0}” has {1}.", "素材「{0}」: {1}。");
            Add(t, "Ręczna pula dla zestawu „{0}” ma {1}.", "The manual pool for the set “{0}” has {1}.", "セット「{0}」の手動プールに問題があります: {1}。");
            Add(t, "Ręczna pula dla zestawu „{0}” nie ma żadnego dropu z siłą większą od 0.", "The manual pool for the set “{0}” has no drop with a strength above 0.", "セット「{0}」の手動プールに、強さ0より大きいドロップがありません。");
            Add(t, "drop bez przypisanej nagrody (wybierz nagrodę w oknie edytora)", "a drop with no reward assigned (pick a reward in the editor window)", "報酬が割り当てられていないドロップ(エディタウィンドウで報酬を選んでください)");
            Add(t, "drop z ilością mniejszą niż 1 (ustaw ilość w oknie edytora)", "a drop with an amount below 1 (set the amount in the editor window)", "数量が1未満のドロップ(エディタウィンドウで数量を設定してください)");

            Add(t, "Ostatnia wymiana", "Last exchange", "前回の交換");
            Add(t, "Wymiana: {0}", "Exchange: {0}", "交換: {0}");
            Add(t, "Punkty: {0}", "Points: {0}", "ポイント: {0}");
            Add(t, "+{0} za każdą próbę losowania", "+{0} for every draw", "抽選1回ごとに +{0}");
            Add(t, "{0} pkt", "{0} pts", "{0} pt");
            Add(t, "Wymień", "Exchange", "交換する");
            Add(t, "Ta statua nie ma aktywnego banera, więc nie ma czego wymieniać.", "This statue has no active banner, so there is nothing to exchange.", "この像には有効なバナーがないため、交換できるものがありません。");
            Add(t, "Liczba wymian musi wynosić co najmniej 1.", "The number of exchanges must be at least 1.", "交換回数は1以上にしてください。");
            Add(t, "Baner „{0}” nie ma takiej oferty wymiany.", "Banner “{0}” has no such exchange offer.", "バナー「{0}」にそのような交換はありません。");
            Add(t, "Za mało punktów: ta wymiana kosztuje {0}, a masz {1}.", "Not enough points: this exchange costs {0} and you have {1}.", "ポイントが足りません。この交換には {0} 必要ですが、所持は {1} です。");

            Add(t, "Za mało {0}: brakuje {1} (koszt {2}, saldo {3}).", "Not enough {0}: {1} missing (cost {2}, balance {3}).", "{0} が足りません。{1} 不足(コスト {2}、所持 {3})。");
            Add(t, "Za mało {0}: ta operacja kosztuje {1}, a masz {2}.", "Not enough {0}: this costs {1} and you have {2}.", "{0} が足りません。この操作には {1} 必要ですが、所持は {2} です。");
            Add(t, "Liczba prób musi wynosić co najmniej 1.", "The number of draws must be at least 1.", "抽選回数は1以上にしてください。");
            Add(t, "Gwarancja aktywna: następna próba przyznaje nagrodę {0} lub lepszą.", "Guarantee active: the next draw awards a {0} reward or better.", "天井発動中: 次の抽選で {0} 以上の報酬が確定します。");
            Add(t, "Gwarancja: nagroda {0} lub lepsza najpóźniej w {1}. próbie od teraz.", "Guarantee: a {0} reward or better by draw {1} from now at the latest.", "天井: 今から最大 {1} 回目までに {0} 以上の報酬が確定します。");
            Add(t, "Seria ×{0} może ją uruchomić.", "A ×{0} series can trigger it.", "×{0} の連続抽選で発動する可能性があります。");
            Add(t, "Szansa na nagrodę {0} lub lepszą rośnie: teraz {1} (zwykle {2}).", "The chance of a {0} reward or better is rising: now {1} (normally {2}).", "{0} 以上の報酬の確率が上昇中: 現在 {1}(通常 {2})。");
            Add(t, "Szansa na nagrodę {0} lub lepszą zaczyna rosnąć po {1} nietrafieniach z rzędu.", "The chance of a {0} reward or better starts rising after {1} misses in a row.", "{0} 以上の報酬の確率は、{1} 回連続で外れると上がり始めます。");

            Add(t, "Poczekaj chwilę: poprzednie losowanie dopiero się zakończyło.", "Wait a moment: the previous draw has only just finished.", "少々お待ちください。前の抽選が終わったばかりです。");
            Add(t, "Poczekaj chwilę: poprzednia operacja dopiero się zakończyła.", "Wait a moment: the previous operation has only just finished.", "少々お待ちください。前の操作が終わったばかりです。");
            Add(t, "Nie ma jeszcze czego powtórzyć: najpierw użyj materiałów.", "Nothing to repeat yet: use materials first.", "繰り返せるものがありません。先に素材を使ってください。");
            Add(t, "materiały i nagrody pozostały bez zmian", "materials and rewards are unchanged", "素材と報酬は変わっていません");
            Add(t, "przedmiot i nagroda pozostały bez zmian", "the item and the reward are unchanged", "アイテムと報酬は変わっていません");
            Add(t, "punkty i nagrody pozostały bez zmian", "points and rewards are unchanged", "ポイントと報酬は変わっていません");
            Add(t, "żetony i nagrody pozostały bez zmian", "tokens and rewards are unchanged", "トークンと報酬は変わっていません");
            Add(t, "nieznany błąd", "unknown error", "不明なエラー");
            Add(t, "nieznany powód", "unknown reason", "不明な理由");
            Add(t, "Nie udało się zapisać gry ({0}). Przywrócono poprzedni stan: {1}.", "Could not save the game ({0}). The previous state was restored: {1}.", "ゲームを保存できませんでした({0})。前の状態に戻しました: {1}。");
            Add(t, "Nie udało się zapisać gry: {0}", "Could not save the game: {0}", "ゲームを保存できませんでした: {0}");
            Add(t, "Wczytano zapis gry.", "Save loaded.", "セーブデータを読み込みました。");
            Add(t, "Wczytano kopię zapasową: {0}.", "Backup loaded: {0}.", "バックアップを読み込みました: {0}。");
            Add(t, "Nie udało się wczytać zapisu ({0}). Uszkodzone pliki odłożono z dopiskiem „.uszkodzony”, gra startuje od nowa.", "Could not load the save ({0}). Damaged files were set aside with the suffix “.uszkodzony”; the game starts fresh.", "セーブデータを読み込めませんでした({0})。壊れたファイルは「.uszkodzony」を付けて退避し、ゲームは最初から始まります。");
            Add(t, "Brak zapisu, nowa gra.", "No save found, new game.", "セーブデータがないため、新しいゲームを始めます。");
            Add(t, "Serwer zwrócił pustą odpowiedź.", "The server returned an empty response.", "サーバーが空の応答を返しました。");
            Add(t, "Odpowiedź serwera jest za duża (limit 64 KB).", "The server response is too large (64 KB limit).", "サーバーの応答が大きすぎます(上限 64 KB)。");
            Add(t, "Odpowiedź serwera nie jest poprawnym JSON-em.", "The server response is not valid JSON.", "サーバーの応答が正しい JSON ではありません。");
            Add(t, "Nieobsługiwana wersja formatu: {0} (oczekiwano {1}).", "Unsupported format version: {0} (expected {1}).", "未対応の形式バージョン: {0}(想定 {1})。");
            Add(t, "StatueWindow: w scenie brakuje komponentu PlayerStateHolder. Dodaj go albo użyj menu Tools → Statua Nagród → Utwórz scenę demo.", "StatueWindow: the scene has no PlayerStateHolder component. Add it or use the menu Tools → Statua Nagród → Create demo scene.", "StatueWindow: シーンに PlayerStateHolder コンポーネントがありません。追加するか、メニュー Tools → Statua Nagród → デモシーンを作成 を使ってください。");

            // Rzadkości i odmiana rzeczowników (angielski: pierwsza i ostatnia forma, japoński: ostatnia forma).
            Add(t, "zwykła", "common", "コモン");
            Add(t, "niezwykła", "uncommon", "アンコモン");
            Add(t, "rzadka", "rare", "レア");
            Add(t, "legendarna", "legendary", "レジェンダリー");
            Add(t, "raz", "time", "回");
            Add(t, "razy", "times", "回");
            Add(t, "losowanie", "draw", "回");
            Add(t, "losowania", "draws", "回");
            Add(t, "losowań", "draws", "回");
            Add(t, "żeton", "token", "トークン");
            Add(t, "żetony", "tokens", "トークン");
            Add(t, "żetonów", "tokens", "トークン");
            Add(t, "Żetony", "Tokens", "トークン");
            Add(t, "materiał", "material", "素材");
            Add(t, "materiały", "materials", "素材");
            Add(t, "materiałów", "materials", "素材");
            return t;
        }

        private static void Add(Dictionary<string, string[]> table, string polish, string english, string japanese)
        {
            table[polish] = new[] { english, japanese };
        }
    }
}
