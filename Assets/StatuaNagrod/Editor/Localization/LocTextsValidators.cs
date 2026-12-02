using System;

namespace StatuaNagrod.EditorTools
{
    // Tłumaczenia komunikatów kontroli (PoolValidator, ProjectValidator). Klucz = polski tekst.
    internal static class LocTextsValidators
    {
        internal static void Fill(Action<string, string, string> add)
        {
            add("brak ID statuy. Wpisz stałe ID w statui, np. statue_testowa.",
                "no statue ID. Enter a permanent ID on the statue, e.g. statue_test.",
                "像のIDがありません。像に固定IDを入力してください（例: statue_test）。");
            add("koszt jednej próby musi wynosić co najmniej 1 żeton (jest {0}).",
                "the cost of one pull must be at least 1 token (it is {0}).",
                "1回の抽選コストは1トークン以上にしてください（現在 {0}）。");
            add("liczba prób w przycisku ×10 musi wynosić co najmniej 1 (jest {0}).",
                "the number of pulls in the ×10 button must be at least 1 (it is {0}).",
                "×10ボタンの抽選回数は1以上にしてください（現在 {0}）。");
            add("pula nie ma żadnych wpisów. Dodaj nagrody w oknie Statua Nagród (zakładka Pula) albo przypisz pulę w polu Base Pool statuy.",
                "the pool has no entries. Add rewards in the Statua Nagród window (Pool tab) or assign a pool in the statue's Base Pool field.",
                "プールに項目がありません。Statua Nagród ウィンドウ（プールタブ）で報酬を追加するか、像の Base Pool フィールドにプールを割り当ててください。");
            add("wpis {0} („{1}”)",
                "entry {0} (“{1}”)",
                "項目 {0}（「{1}」）");
            add("wpis {0}: brak ID nagrody. Przypisz nagrodę i sprawdź, czy ma wpisane ID.",
                "entry {0}: no reward ID. Assign a reward and check that it has an ID.",
                "項目 {0}: 報酬IDがありません。報酬を割り当て、IDが入力されているか確認してください。");
            add("wpisy {0} i {1} mają tę samą nagrodę („{2}”). Jej szansa to suma wag obu wpisów.",
                "entries {0} and {1} have the same reward (“{2}”). Its chance is the sum of both entries' weights.",
                "項目 {0} と {1} は同じ報酬（「{2}」）です。その確率は両方の重みの合計になります。");
            add("{0}: waga jest ujemna ({1}). Ustaw wagę 0 lub większą.",
                "{0}: the weight is negative ({1}). Set a weight of 0 or more.",
                "{0}: 重みが負の値です（{1}）。0以上にしてください。");
            add("{0}: ilość musi wynosić co najmniej 1 (jest {1}).",
                "{0}: the amount must be at least 1 (it is {1}).",
                "{0}: 数量は1以上にしてください（現在 {1}）。");
            add("suma wag wynosi 0, nic nie może wypaść. Ustaw wagę większą od 0 w co najmniej jednym wpisie.",
                "the total weight is 0, nothing can drop. Set a weight above 0 in at least one entry.",
                "重みの合計が0のため、何も出ません。少なくとも1つの項目で重みを0より大きくしてください。");
            add("próg gwarancji N musi wynosić co najmniej 2 (jest {0}).",
                "the guarantee threshold N must be at least 2 (it is {0}).",
                "天井のしきい値Nは2以上にしてください（現在 {0}）。");
            add("gwarancja jest włączona (rzadkość „{0}” lub lepsza), ale pula nie ma takiej nagrody z wagą (albo własną wagą gwarancji) większą od 0. Dodaj taką nagrodę albo wyłącz gwarancję.",
                "the guarantee is on (rarity “{0}” or better), but the pool has no such reward with a weight (or its own guarantee weight) above 0. Add such a reward or turn the guarantee off.",
                "天井が有効です（レアリティ「{0}」以上）が、重み（または天井用の重み）が0より大きいその報酬がプールにありません。該当する報酬を追加するか、天井をオフにしてください。");
            add("miękka gwarancja jest ustawiona, ale gwarancja jest wyłączona, więc podbicie szansy nie działa. Włącz gwarancję albo wyłącz miękką gwarancję.",
                "the soft guarantee is set, but the guarantee is off, so the chance boost does not work. Turn the guarantee on or turn the soft guarantee off.",
                "ソフト天井は設定されていますが天井がオフのため、確率アップは機能しません。天井をオンにするか、ソフト天井をオフにしてください。");
            add("miękka gwarancja ma błędne ustawienia (start {0}, krok {1} pkt proc.), więc podbicie szansy nie działa. Start musi wynosić co najmniej 1, a krok być większy od 0.",
                "the soft guarantee has invalid settings (start {0}, step {1} percentage points), so the chance boost does not work. The start must be at least 1 and the step greater than 0.",
                "ソフト天井の設定が正しくありません（開始 {0}、ステップ {1} ポイント）。確率アップは機能しません。開始は1以上、ステップは0より大きくしてください。");
            add("miękka gwarancja zaczyna się po {0} nietrafieniach, ale twarda gwarancja działa już po {1}, więc podbicie nigdy nie zadziała. Ustaw start na najwyżej {2}.",
                "the soft guarantee starts after {0} misses, but the hard guarantee already triggers after {1}, so the boost will never apply. Set the start to {2} at most.",
                "ソフト天井は{0}回ハズレの後に始まりますが、天井は{1}回で発動するため、確率アップは働きません。開始を最大でも{2}にしてください。");
            add("Statua „{0}” (ID: {1}), pula „{2}”",
                "Statue “{0}” (ID: {1}), pool “{2}”",
                "像「{0}」（ID: {1}）、プール「{2}」");
            add(", pora {0}",
                ", season {0}",
                "、季節 {0}");
            add("jeden ze slotów pór nie ma ID pory, więc gra go pominie. Wpisz ID (np. A) w polu Season Id albo zostaw slot bez puli.",
                "one of the season slots has no season ID, so the game will skip it. Enter an ID (e.g. A) in the Season Id field or leave the slot without a pool.",
                "季節スロットの1つに季節IDがないため、ゲームはスキップします。Season Id フィールドにID（例: A）を入力するか、スロットのプールを空にしてください。");
            add("ID pory „{0}” występuje w dwóch slotach. Gra użyje pierwszego z nich, drugi jest ignorowany.",
                "season ID “{0}” appears in two slots. The game will use the first one and ignore the second.",
                "季節ID「{0}」が2つのスロットにあります。ゲームは最初のものを使い、2つ目は無視します。");
            add("ID pory „{0}” nie występuje w katalogu pór (znane: {1}). Sprawdź literówkę albo dodaj porę do katalogu; gra i tak użyje tego slotu dla pory o takim ID.",
                "season ID “{0}” is not in the season catalog (known: {1}). Check for a typo or add the season to the catalog; the game will still use this slot for a season with that ID.",
                "季節ID「{0}」は季節カタログにありません（登録済み: {1}）。入力ミスを確認するか、季節をカタログに追加してください。ゲームはこのスロットを、そのIDの季節にそのまま使います。");
            add("baner „{0}” nie ma ID, więc gra nie może go wybrać. Wpisz stałe ID w polu Id banera.",
                "banner “{0}” has no ID, so the game cannot select it. Enter a permanent ID in the banner's Id field.",
                "バナー「{0}」にIDがないため、ゲームは選択できません。バナーの Id フィールドに固定IDを入力してください。");
            add("ID banera „{0}” występuje dwa razy. Gra użyje pierwszego, drugi jest ignorowany.",
                "banner ID “{0}” appears twice. The game will use the first one and ignore the second.",
                "バナーID「{0}」が2回出てきます。ゲームは最初のものを使い、2つ目は無視します。");
            add("baner „{0}”: wyróżniona nagroda „{1}” nie leży w puli, z której losuje ten baner, więc nigdy nie wypadnie. Dodaj ją do puli albo usuń z wyróżnionych.",
                "banner “{0}”: the featured reward “{1}” is not in the pool this banner draws from, so it will never drop. Add it to the pool or remove it from the featured rewards.",
                "バナー「{0}」: ピックアップ報酬「{1}」がこのバナーの抽選元プールにないため、出ることはありません。プールに追加するか、ピックアップ報酬から外してください。");
            add("baner „{0}” ma ustawiony udział wyróżnionych, ale lista wyróżnionych nagród jest pusta, więc nic nie zmienia.",
                "banner “{0}” has a featured share set, but its list of featured rewards is empty, so it changes nothing.",
                "バナー「{0}」にはピックアップの割合が設定されていますが、ピックアップ報酬のリストが空のため、何も変わりません。");
            add("baner „{0}”: oferta wymiany nr {1} nie ma nagrody albo ma koszt lub ilość mniejszą niż 1, więc gra ją pominie.",
                "banner “{0}”: exchange offer no. {1} has no reward or has a cost or amount below 1, so the game will skip it.",
                "バナー「{0}」: 交換オファー {1} 番に報酬がないか、コストまたは数量が1未満のため、ゲームはスキップします。");
            add("reguła zwiększonej szansy nr {0} nie ma przypisanej nagrody, więc nic nie zmienia.",
                "increased-chance rule no. {0} has no reward assigned, so it changes nothing.",
                "確率アップのルール {0} 番に報酬が割り当てられていないため、何も変わりません。");
            add("{0} (ID: {1})",
                "{0} (ID: {1})",
                "{0}（ID: {1}）");
            add("reguła zwiększonej szansy dla {0} ma 0 % na poziom, więc nic nie zmienia.",
                "the increased-chance rule for {0} has 0 % per level, so it changes nothing.",
                "{0} の確率アップのルールはレベルごとに0％のため、何も変わりません。");
            add("nagroda {0} ma dwie reguły zwiększonej szansy. Działa pierwsza, druga jest ignorowana.",
                "the reward {0} has two increased-chance rules. The first one applies, the second is ignored.",
                "報酬 {0} に確率アップのルールが2つあります。最初のものが適用され、2つ目は無視されます。");
            add("reguła zwiększonej szansy dotyczy nagrody {0}, której nie ma w żadnej puli tej statuy, więc nic nie zmienia. Dodaj ją do puli albo usuń regułę.",
                "the increased-chance rule refers to the reward {0}, which is in none of this statue's pools, so it changes nothing. Add it to a pool or remove the rule.",
                "確率アップのルールが報酬 {0} を指していますが、この像のどのプールにもないため、何も変わりません。プールに追加するか、ルールを削除してください。");
            add("zwiększona szansa jest włączona, ale lista reguł jest pusta, więc poziom niczego nie zmienia.",
                "increased chance is on, but the list of rules is empty, so the level changes nothing.",
                "確率アップは有効ですが、ルールのリストが空のため、レベルを上げても何も変わりません。");
            add("„{0}”",
                "“{0}”",
                "「{0}」");
            add("Statua „{0}” (ID: {1}): to samo ID ma też statua {2}. ID statuy musi być unikalne, bo po nim zapisuje się licznik gwarancji.",
                "Statue “{0}” (ID: {1}): the statue {2} has the same ID. A statue ID must be unique, because the guarantee counter is saved under it.",
                "像「{0}」（ID: {1}）: 像 {2} も同じIDです。天井カウンターはIDで保存されるため、像のIDは一意にしてください。");
            add("Nagroda „{0}” (ID: {1}): to samo ID ma też nagroda {2}. ID nagrody musi być unikalne, bo po nim zapisuje się ekwipunek.",
                "Reward “{0}” (ID: {1}): the reward {2} has the same ID. A reward ID must be unique, because the inventory is saved under it.",
                "報酬「{0}」（ID: {1}）: 報酬 {2} も同じIDです。インベントリはIDで保存されるため、報酬のIDは一意にしてください。");
            add("Statua „{0}” (ID: {1}): {2}",
                "Statue “{0}” (ID: {1}): {2}",
                "像「{0}」（ID: {1}）: {2}");
        }
    }
}
