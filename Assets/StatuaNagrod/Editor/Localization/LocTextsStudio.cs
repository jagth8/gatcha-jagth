using System;

namespace StatuaNagrod.EditorTools
{
    // Tłumaczenia (angielski, japoński) dla okna Studio. Klucz = polski tekst z kodu.
    internal static class LocTextsStudio
    {
        internal static void Fill(Action<string, string, string> add)
        {
        add("Pula",
            "Pool",
            "プール");
        add("Materiały",
            "Materials",
            "素材");
        add("Powiązania",
            "Links",
            "関連");
        add("Kalkulator",
            "Calculator",
            "計算機");
        add("Symulator",
            "Simulator",
            "シミュレーター");
        add("Kontrola",
            "Check",
            "チェック");
        add("Statua Nagród – Studio",
            "Reward Statue – Studio",
            "報酬の像 – スタジオ");
        add("Statua Nagród",
            "Reward Statue",
            "報酬の像");
        add("Statua, którą edytujesz.",
            "The statue you are editing.",
            "編集する像です。");
        add("Pora roku, dla której patrzysz na pulę.",
            "The season whose pool you are viewing.",
            "プールを確認する季節です。");
        add("{0} poz.",
            "{0} lvl",
            "{0} Lv.");
        add("Podgląd poziomu „{0}” (zwiększona szansa wybranych nagród) w Kalkulatorze i Symulatorze. Nie zmienia danych ani zapisu gry.",
            "Preview of the “{0}” level (higher chance for chosen rewards) in the Calculator and Simulator. It changes no data and no game save.",
            "「{0}」レベル（選んだ報酬の確率アップ）を計算機とシミュレーターでプレビューします。データやゲームのセーブは変更しません。");
        add("Ilość ×",
            "Quantity ×",
            "数量 ×");
        add("Podgląd mnożnika ilości nagród (np. 10 = ×10) w Kalkulatorze i Symulatorze.",
            "Preview of the reward quantity multiplier (e.g. 10 = ×10) in the Calculator and Simulator.",
            "報酬の数量倍率（例: 10 = ×10）を計算機とシミュレーターでプレビューします。");
        add("Pokaż w Project",
            "Show in Project",
            "Projectで表示");
        add("Zaznacza statuę w oknie Project.",
            "Selects the statue in the Project window.",
            "像をProjectウィンドウで選択します。");
        add("Stare okno",
            "Old window",
            "旧ウィンドウ");
        add("Otwiera dotychczasowe okno (IMGUI), np. gdyby czegoś brakowało w nowym.",
            "Opens the previous (IMGUI) window, e.g. if something is missing in the new one.",
            "従来のウィンドウ（IMGUI）を開きます。新しい方に足りない機能がある場合に使います。");
        add("Szuka po nazwie, ID i rzadkości. Polskie znaki nie są wymagane (lusk = Łuska).",
            "Searches by name, ID and rarity. Polish letters are not required (lusk = Łuska).",
            "名前・ID・レアリティで検索します。ポーランド語の特殊文字は不要です（lusk = Łuska）。");
        add("brak ID",
            "no ID",
            "IDなし");
        add("Pula podstawowa",
            "Base pool",
            "基本プール");
        add("używa podstawowej",
            "uses the base pool",
            "基本プールを使用");
        add("Pora",
            "Season",
            "季節");
        add("Najpierw utwórz statuę (Tools → Statua Nagród → Utwórz przykładowe dane).",
            "Create a statue first (Tools → Statua Nagród → Utwórz przykładowe dane).",
            "まず像を作成してください（Tools → Statua Nagród → Utwórz przykładowe dane）。");
        add("Kalkulator odpowiada na pytanie „ile prób, żeby trafić nagrodę?”. Liczy dokładnie, nie losuje, więc wynik nie zależy od szczęścia. Uwzględnia gwarancję, czyli licznik nietrafień.",
            "The Calculator answers “how many pulls to hit a reward?”. It calculates exactly, with no randomness, so the result does not depend on luck. It accounts for the guarantee (the miss counter).",
            "計算機は「報酬を当てるのに何回引けばよいか」に答えます。乱数は使わず正確に計算するので、結果は運に左右されません。天井（ハズレのカウンター）も考慮します。");
        add("Napraw błędy puli (zakładka „Pula”), a kalkulator zacznie liczyć.",
            "Fix the pool errors (“Pool” tab) and the calculator will start working.",
            "プールのエラーを修正すると（「プール」タブ）、計算機が動き始めます。");
        add("Co chcesz trafić?",
            "What do you want to hit?",
            "何を当てたいですか？");
        add("Nagroda docelowa",
            "Target reward",
            "目標の報酬");
        add("Licznik gwarancji (nietrafione próby z rzędu)",
            "Guarantee counter (misses in a row)",
            "天井カウンター（連続ハズレ回数）");
        add("Ile prób z rzędu gracz już zrobił bez rzadkiej nagrody. 0 oznacza świeży start.",
            "How many pulls in a row the player has already done without a rare reward. 0 means a fresh start.",
            "プレイヤーがレア報酬なしで連続して引いた回数です。0は最初からの状態です。");
        add("Mam żetonów (opcjonalnie)",
            "Tokens owned (optional)",
            "所持トークン（任意）");
        add("Wpisz, ile żetonów ma gracz. Kalkulator powie, jaka jest szansa na cel z taką ilością.",
            "Enter how many tokens the player has. The calculator will tell you the chance of hitting the target with that many.",
            "プレイヤーの所持トークン数を入力すると、その数で目標を当てる確率を計算します。");
        add("Dowolna {0} lub lepsza",
            "Any {0} or better",
            "{0}以上の任意の報酬");
        add("W tej puli nie ma żadnej nagrody tej rzadkości, więc nie ma czego trafić.",
            "There is no reward of this rarity in this pool, so there is nothing to hit.",
            "このプールにこのレアリティの報酬はないため、当てられるものがありません。");
        add("Tego celu nie da się trafić: jego waga wynosi 0 (a gwarancja go nie obejmuje). Zwiększ wagę wpisu w zakładce „Pula”.",
            "This target cannot be hit: its weight is 0 (and the guarantee does not include it). Increase the entry's weight in the “Pool” tab.",
            "この目標は当てられません。重みが0です（天井にも含まれません）。「プール」タブでエントリの重みを上げてください。");
        add("Miękka gwarancja jest włączona: od {0} nietrafień z rzędu szansa na rzadką nagrodę rośnie o {1} na próbę. Kalkulator to uwzględnia, a „Szansa w jednej próbie” dotyczy próby bez podbicia.",
            "Soft guarantee is on: from {0} misses in a row, the chance of a rare reward grows by {1} per pull. The Calculator takes this into account, while “Chance in one pull” refers to a pull without the boost.",
            "ソフト天井が有効です。連続{0}回ハズレから、レア報酬の確率が1回ごとに{1}ずつ上がります。計算機はこれを反映しますが、「1回での確率」は上昇なしの1回を指します。");
        add("pkt proc.",
            "pp",
            "ポイント");
        add("Wynik",
            "Result",
            "結果");
        add("Szansa w jednej próbie",
            "Chance in one pull",
            "1回での確率");
        add("Zwykła próba, gdy gwarancja jeszcze nie działa.",
            "A normal pull, when the guarantee is not active yet.",
            "天井がまだ働いていない通常の1回です。");
        add("Szansa w próbie gwarantowanej",
            "Chance in a guaranteed pull",
            "天井時の1回での確率");
        add("Próba, w której gwarancja już działa i losuje tylko wśród uprawnionych nagród.",
            "The pull where the guarantee already applies and draws only among eligible rewards.",
            "天井がすでに働き、対象の報酬の中からだけ抽選する1回です。");
        add("Średnio prób do trafienia",
            "Average pulls to hit",
            "当選までの平均回数");
        add("Średnia liczba prób do pierwszego trafienia celu. Połowa graczy trafi wcześniej, połowa później.",
            "Average number of pulls to the first hit of the target. Half of the players hit earlier, half later.",
            "目標を最初に当てるまでの平均回数です。半数のプレイヤーはそれより早く、半数は遅く当てます。");
        add("Średnio żetonów",
            "Average tokens",
            "平均トークン数");
        add("Średnia liczba prób razy koszt jednej próby ({0} żetonów).",
            "Average number of pulls times the cost of one pull ({0} tokens).",
            "平均回数 × 1回のコスト（{0}トークン）です。");
        add("Szansa jest tak mała, że kalkulator przerwał liczenie i resztę oszacował. Wynik jest przybliżony.",
            "The chance is so small that the calculator stopped counting and estimated the rest. The result is approximate.",
            "確率が非常に小さいため、計算機は計算を打ち切って残りを推定しました。結果は概算です。");
        add("Ile prób, żeby mieć pewność?",
            "How many pulls to be sure?",
            "確実に当てるには何回？");
        add("Pewność trafienia",
            "Certainty of a hit",
            "当選の確実さ");
        add("Prób",
            "Pulls",
            "回数");
        add("Żetonów",
            "Tokens",
            "トークン");
        add("Przykład: przy 90 % pewności dziewięciu na dziesięciu graczy trafi cel w tylu próbach lub szybciej.",
            "Example: at 90 % certainty, nine out of ten players hit the target in this many pulls or fewer.",
            "例: 確実さ90 %なら、10人中9人がこの回数以内に目標を当てます。");
        add("Próba tej statuy nic nie kosztuje, więc liczba żetonów nie ma znaczenia.",
            "A pull of this statue costs nothing, so the number of tokens does not matter.",
            "この像の1回は無料のため、トークン数は関係ありません。");
        add("Z {0} żetonami gracz nie zrobi ani jednej próby (jedna kosztuje {1}).",
            "With {0} tokens the player cannot make a single pull (one costs {1}).",
            "トークン{0}個では1回も引けません（1回につき{1}）。");
        add("Z {0} żetonami gracz zrobi {1} prób (koszt jednej: {2}). Szansa, że trafi cel przynajmniej raz: {3}.",
            "With {0} tokens the player makes {1} pulls (one costs {2}). Chance to hit the target at least once: {3}.",
            "トークン{0}個で{1}回引けます（1回のコスト: {2}）。目標を少なくとも1回当てる確率: {3}。");
        add("Szansa narastająca: trafienie przynajmniej raz",
            "Cumulative chance: at least one hit",
            "累積確率: 少なくとも1回当選");
        add("0 prób",
            "0 pulls",
            "0回");
        add("{0} prób",
            "{0} pulls",
            "{0}回");
        add("Żółta linia: 50 % pewności. Zielona linia: 90 % pewności.",
            "Yellow line: 50 % certainty. Green line: 90 % certainty.",
            "黄色の線: 確実さ50 %。緑の線: 確実さ90 %。");
        add("Kiedy wypada pierwsze trafienie?",
            "When does the first hit come?",
            "最初の当選はいつ？");
        add("{0} na {1} prób",
            "{0} per {1} pulls",
            "{1}回あたり{0}");
        add("{0} na próbę",
            "{0} per pull",
            "1回あたり{0}");
        add("1. próba",
            "Pull 1",
            "1回目");
        add("{0}. próba",
            "Pull {0}",
            "{0}回目");
        add("Wysokość słupka to szansa, że pierwsze trafienie wypadnie właśnie w tym przedziale prób. Przy gwarancji rozkład ma wyraźny koniec, bo po progu trafienie rzadkiej nagrody jest pewne.",
            "The bar height is the chance that the first hit falls in this range of pulls. With a guarantee the distribution has a clear end, because after the threshold a rare reward is certain.",
            "棒の高さは、最初の当選がこの範囲の回数に入る確率です。天井がある場合は、しきい値を超えるとレア報酬が確定するため、分布にはっきりした終端があります。");
        add("Sprawdź cały projekt",
            "Check the whole project",
            "プロジェクト全体をチェック");
        add("Nie znaleziono żadnych problemów w statuach, pulach, nagrodach i materiałach.",
            "No problems found in statues, pools, rewards and materials.",
            "像・プール・報酬・素材に問題は見つかりませんでした。");
        add("Błędy",
            "Errors",
            "エラー");
        add("Ostrzeżenia",
            "Warnings",
            "警告");
        add("(wybierz nagrodę)",
            "(choose a reward)",
            "（報酬を選択）");
        add("Nie znaleziono listy dropów.",
            "Drop list not found.",
            "ドロップのリストが見つかりません。");
        add("Brak dropów. Dodaj pierwszy przyciskiem poniżej.",
            "No drops. Add the first one with the button below.",
            "ドロップがありません。下のボタンで最初の1つを追加してください。");
        add("Dodaj drop",
            "Add drop",
            "ドロップを追加");
        add("Nowa nagroda",
            "New reward",
            "新しい報酬");
        add("Tworzy nową nagrodę (plik w Project) z unikalnym ID i od razu dodaje ją jako drop.",
            "Creates a new reward (a file in Project) with a unique ID and adds it right away as a drop.",
            "一意のIDを持つ新しい報酬（Project内のファイル）を作成し、すぐにドロップとして追加します。");
        add("Ile sztuk nagrody wypada z tego dropu (min. 1).",
            "How many pieces of the reward this drop gives (min. 1).",
            "このドロップで報酬が何個出るか（最小1）。");
        add("Siła dropu 0-100. Suwaki są niezależne: ruch jednego nie zmienia pozostałych.",
            "Drop strength 0-100. Sliders are independent: moving one does not change the others.",
            "ドロップの強さ 0〜100。スライダーは独立しており、1つを動かしても他は変わりません。");
        add(": siła tego dropu ÷ suma sił wszystkich dropów (brak = suma sił 0).",
            ": this drop's strength ÷ sum of all drops' strengths (none = strength sum 0).",
            ": このドロップの強さ ÷ 全ドロップの強さの合計（なし = 強さの合計が0）。");
        add("Szczegóły",
            "Details",
            "詳細");
        add("Dane nagrody: ID, nazwa, ikona, rzadkość.",
            "Reward data: ID, name, icon, rarity.",
            "報酬のデータ: ID、名前、アイコン、レアリティ。");
        add("Usuń drop (Ctrl+Z go przywróci).",
            "Remove drop (Ctrl+Z restores it).",
            "ドロップを削除（Ctrl+Zで元に戻せます）。");
        add("Wybierz nagrodę z listy w wierszu (albo kliknij „Nowa nagroda”). Dopóki drop nie ma nagrody, losowanie z tego materiału jest zablokowane.",
            "Choose a reward from the list in the row (or click “New reward”). Until a drop has a reward, drawing from this material is blocked.",
            "行のリストから報酬を選んでください（または「新しい報酬」をクリック）。ドロップに報酬がない間は、この素材からの抽選はできません。");
        add("Kiedy ten drop wchodzi do puli",
            "When this drop enters the pool",
            "このドロップがプールに入る条件");
        add("Tylko w mieszance",
            "Only in a mix",
            "混合のときのみ");
        add("Tylko razem z",
            "Only together with",
            "次の素材と一緒のときのみ");
        add("brak",
            "none",
            "なし");
        add("W projekcie nie ma jeszcze żadnych nagród (Create → Statua Nagród → Nagroda).",
            "There are no rewards in the project yet (Create → Statua Nagród → Nagroda).",
            "プロジェクトに報酬がまだありません（Create → Statua Nagród → Nagroda）。");
        add("Mapa pokazuje, gdzie w projekcie występuje każda nagroda: w której puli (i w jakiej porze), w drobach z których materiałów i w ręcznych kombinacjach. Wybierz nagrodę z listy po lewej.",
            "The map shows where in the project each reward appears: in which pool (and in which season), in the drops of which materials and in manual combinations. Choose a reward from the list on the left.",
            "マップは、各報酬がプロジェクトのどこに出てくるかを示します。どのプール（どの季節）か、どの素材のドロップか、手動の組み合わせか。左のリストから報酬を選んでください。");
        add("Nagrody",
            "Rewards",
            "報酬");
        add("Brak problemów w powiązaniach: każda nagroda i materiał jest gdzieś użyty.",
            "No problems in links: every reward and material is used somewhere.",
            "関連に問題はありません。すべての報酬と素材がどこかで使われています。");
        add("Do sprawdzenia ({0})",
            "To check ({0})",
            "要確認（{0}）");
        add("Pokaż",
            "Show",
            "表示");
        add("Zaznacza ten element w oknie Project.",
            "Selects this item in the Project window.",
            "この項目をProjectウィンドウで選択します。");
        add("Ta nagroda nie występuje nigdzie.",
            "This reward appears nowhere.",
            "この報酬はどこにも出てきません。");
        add("W tylu miejscach występuje ta nagroda.",
            "This many places contain this reward.",
            "この報酬が使われている箇所の数です。");
        add("Nic nie pasuje do wyszukiwania.",
            "Nothing matches the search.",
            "検索に一致するものがありません。");
        add("Występuje w:",
            "Appears in:",
            "使用箇所:");
        add("Wybierz nagrodę z listy po lewej.",
            "Choose a reward from the list on the left.",
            "左のリストから報酬を選んでください。");
        add("„{0}” występuje w:",
            "“{0}” appears in:",
            "「{0}」の使用箇所:");
        add("Pokaż nagrodę w Project",
            "Show reward in Project",
            "報酬をProjectで表示");
        add("Ta nagroda nie występuje w żadnej puli, drobach materiału ani ręcznej kombinacji. Gracz jej nie dostanie.",
            "This reward does not appear in any pool, material drops or manual combination. The player will not get it.",
            "この報酬はどのプール・素材のドロップ・手動の組み合わせにもありません。プレイヤーは入手できません。");
        add("Materiał",
            "Material",
            "素材");
        add("Kombinacja",
            "Combination",
            "組み合わせ");
        add("Potwory → materiały",
            "Monsters → materials",
            "モンスター → 素材");
        add("(materiały bez potwora)",
            "(materials without a monster)",
            "（モンスターのいない素材）");
        add("{0} nagród w drobach",
            "{0} rewards in drops",
            "ドロップ内の報酬 {0} 個");
        add("Wybierz statuę w nagłówku okna, żeby ustawić jej materiały.",
            "Choose a statue in the window header to set its materials.",
            "ウィンドウ上部で像を選ぶと、素材を設定できます。");
        add("Materiały tej statuy: {0}",
            "Materials of this statue: {0}",
            "この像の素材: {0}");
        add("Przyjmuj wszystkie materiały z projektu (automatycznie)",
            "Accept all materials from the project (automatically)",
            "プロジェクトのすべての素材を受け入れる（自動）");
        add("Statua sama przyjmuje każdy materiał z projektu: nowy materiał pojawia się na liście bez dodawania. Wyłącz, żeby wybierać materiały ręcznie.",
            "The statue accepts every material from the project by itself: a new material appears on the list without adding it. Turn off to choose materials manually.",
            "像はプロジェクト内のすべての素材を自動で受け入れます。新しい素材は追加しなくてもリストに現れます。手動で選ぶ場合はオフにしてください。");
        add("W projekcie nie ma jeszcze materiałów z ID. Utwórz je przyciskiem „Nowy materiał” wyżej, a statua przyjmie je sama.",
            "There are no materials with an ID in the project yet. Create them with the “New material” button above and the statue will accept them by itself.",
            "IDのある素材がプロジェクトにまだありません。上の「新しい素材」ボタンで作成すると、像が自動で受け入れます。");
        add("Ta statua nie przyjmuje materiałów, więc okno gracza nie pokaże przycisku „Materiały”. Dodaj materiał poniżej.",
            "This statue accepts no materials, so the player window will not show the “Materiały” button. Add a material below.",
            "この像は素材を受け付けないため、プレイヤーウィンドウに「Materiały」ボタンは表示されません。下で素材を追加してください。");
        add("(pusty slot)",
            "(empty slot)",
            "（空きスロット）");
        add("Usuń",
            "Remove",
            "削除");
        add("Usuwa materiał z tej statuy.",
            "Removes the material from this statue.",
            "この像から素材を削除します。");
        add("Wszystkie materiały z projektu są już na liście.",
            "All materials from the project are already on the list.",
            "プロジェクトのすべての素材がすでにリストにあります。");
        add("(wybierz materiał)",
            "(choose a material)",
            "（素材を選択）");
        add("Dodaj do statuy",
            "Add to statue",
            "像に追加");
        add("Dodaj wszystkie materiały z projektu",
            "Add all materials from the project",
            "プロジェクトのすべての素材を追加");
        add("Dodaje do statuy każdy materiał z projektu, którego jeszcze nie ma na liście.",
            "Adds to the statue every material from the project that is not on the list yet.",
            "リストにまだないプロジェクトの素材をすべて像に追加します。");
        add("Maks. rodzajów materiałów naraz",
            "Max. kinds of materials at once",
            "同時に入れられる素材の最大種類数");
        add("Ile różnych materiałów gracz może włożyć do statuy jednocześnie (1-5).",
            "How many different materials the player can put into the statue at the same time (1-5).",
            "プレイヤーが同時に像へ入れられる異なる素材の数（1〜5）。");
        add("Maks. sztuk naraz",
            "Max. pieces at once",
            "同時に入れられる最大個数");
        add("Ile sztuk wszystkich materiałów razem gracz może włożyć naraz, np. 10 = 10 sztuk jednego albo po 5 z dwóch.",
            "How many pieces of all materials together the player can put in at once, e.g. 10 = 10 pieces of one or 5 each of two.",
            "プレイヤーが同時に入れられる全素材の合計個数です。例: 10 = 1種類を10個、または2種類を5個ずつ。");
        add("Losowań na sztukę",
            "Draws per piece",
            "1個あたりの抽選回数");
        add("Ile losowań statua wykona za każdą włożoną sztukę materiału. Losowanie z materiałów jest darmowe.",
            "How many draws the statue makes for every piece of material put in. Drawing from materials is free.",
            "入れた素材1個につき像が行う抽選回数です。素材からの抽選は無料です。");
        add("Podgląd kombinacji",
            "Combination preview",
            "組み合わせのプレビュー");
        add("Dodaj do statuy co najmniej jeden materiał, żeby zobaczyć pulę kombinacji.",
            "Add at least one material to the statue to see the combination pool.",
            "組み合わせのプールを見るには、像に素材を1つ以上追加してください。");
        add("Wybierz materiały, a zobaczysz pulę, którą policzy statua (te same obliczenia co w grze).",
            "Choose materials and you will see the pool the statue will calculate (the same calculations as in the game).",
            "素材を選ぶと、像が計算するプール（ゲームと同じ計算）が表示されます。");
        add("Materiał {0}",
            "Material {0}",
            "素材 {0}");
        add("Wybierz materiały w polach powyżej, a zobaczysz pulę kombinacji.",
            "Choose materials in the fields above and you will see the combination pool.",
            "上のフィールドで素材を選ぶと、組み合わせのプールが表示されます。");
        add("Pula ustawiona ręcznie dla tej kombinacji (sekcja „Kombinacje ręczne” niżej).",
            "A pool set manually for this combination (section “Manual combinations” below).",
            "この組み合わせ用に手動で設定したプールです（下の「手動の組み合わせ」セクション）。");
        add("Losowań przy jednej sztuce każdego wybranego materiału: {0}",
            "Draws with one piece of each chosen material: {0}",
            "選んだ各素材を1個ずつ入れたときの抽選回数: {0}");
        add("Ustaw ręcznie dla tej kombinacji",
            "Set manually for this combination",
            "この組み合わせを手動で設定");
        add("Zamienia tę pulę na ręczną kombinację, którą potem możesz dowolnie poprawiać.",
            "Replaces this pool with a manual combination that you can then edit freely.",
            "このプールを手動の組み合わせに置き換えます。その後は自由に編集できます。");
        add("Kombinacje ręczne",
            "Manual combinations",
            "手動の組み合わせ");
        add("Brak kombinacji ręcznych: każda kombinacja liczy się automatycznie z tabel materiałów (według liczby sztuk). Użyj „Ustaw ręcznie dla tej kombinacji” w podglądzie, żeby nadpisać pulę dla jednego zestawu.",
            "No manual combinations: every combination is calculated automatically from the materials' tables (by number of pieces). Use “Set manually for this combination” in the preview to override the pool for one set.",
            "手動の組み合わせはありません。すべての組み合わせは素材の表から（個数に応じて）自動で計算されます。1セットだけプールを上書きするには、プレビューの「この組み合わせを手動で設定」を使います。");
        add("(pusty)",
            "(empty)",
            "（空）");
        add("(kombinacja bez materiałów)",
            "(combination without materials)",
            "（素材のない組み合わせ）");
        add("Szansa w tej kombinacji",
            "Chance in this combination",
            "この組み合わせでの確率");
        add("Usuń kombinację",
            "Remove combination",
            "組み合わせを削除");
        add("Usuwa tę kombinację (Ctrl+Z ją przywróci).",
            "Removes this combination (Ctrl+Z restores it).",
            "この組み合わせを削除します（Ctrl+Zで元に戻せます）。");
        add("Materiały w projekcie",
            "Materials in the project",
            "プロジェクト内の素材");
        add("Materiał to przedmiot wypadający z potwora. Każdy ma własną tabelę dropów. Listę zawężasz polem szukania u góry okna (nazwa materiału, potwora albo ID).",
            "A material is an item dropped by a monster. Each has its own drop table. Narrow the list with the search field at the top of the window (material name, monster or ID).",
            "素材はモンスターが落とすアイテムです。それぞれに専用のドロップ表があります。リストは、ウィンドウ上部の検索欄（素材名・モンスター・ID）で絞り込めます。");
        add("Nowy materiał",
            "New material",
            "新しい素材");
        add("Tworzy plik materiału obok istniejących, z unikalnym tymczasowym ID.",
            "Creates a material file next to the existing ones, with a unique temporary ID.",
            "既存のものの隣に、一意の仮IDを持つ素材ファイルを作成します。");
        add("W projekcie nie ma jeszcze żadnego materiału. Kliknij „Nowy materiał” albo utwórz go w Project: prawy klik → Create → Statua Nagród → Materiał.",
            "There are no materials in the project yet. Click “New material” or create one in Project: right click → Create → Statua Nagród → Materiał.",
            "プロジェクトに素材がまだありません。「新しい素材」をクリックするか、Projectで右クリック → Create → Statua Nagród → Materiał で作成してください。");
        add("Potwór: {0}",
            "Monster: {0}",
            "モンスター: {0}");
        add("Ten materiał nie ma dropów.",
            "This material has no drops.",
            "この素材にはドロップがありません。");
        add("Liczba dropów tego materiału.",
            "Number of drops of this material.",
            "この素材のドロップ数です。");
        add("Żaden materiał nie pasuje do wyszukiwania.",
            "No material matches the search.",
            "検索に一致する素材がありません。");
        add("Wybrany materiał",
            "Selected material",
            "選択中の素材");
        add("Kliknij materiał na liście albo utwórz nowy.",
            "Click a material in the list or create a new one.",
            "リストの素材をクリックするか、新しく作成してください。");
        add("ID",
            "ID",
            "ID");
        add("Stałe ID zapisu gry, np. material_luska_smoka. Po starcie gry go nie zmieniaj.",
            "Permanent ID for the game save, e.g. material_luska_smoka. Do not change it after the game starts.",
            "ゲームのセーブ用の固定IDです（例: material_luska_smoka）。ゲーム開始後は変更しないでください。");
        add("Nazwa",
            "Name",
            "名前");
        add("Nazwa pokazywana graczowi.",
            "Name shown to the player.",
            "プレイヤーに表示される名前です。");
        add("Potwór",
            "Monster",
            "モンスター");
        add("Z którego potwora wypada materiał (służy do wyszukiwania).",
            "Which monster drops this material (used for searching).",
            "どのモンスターがこの素材を落とすか（検索に使われます）。");
        add("Ikona",
            "Icon",
            "アイコン");
        add("Okno gracza jeszcze jej nie rysuje.",
            "The player window does not draw it yet.",
            "プレイヤーウィンドウはまだ描画しません。");
        add("Dropy tego materiału",
            "Drops of this material",
            "この素材のドロップ");
        add("Każdy drop ma własny suwak 0–100. Suwaki są niezależne: ruch jednego nie zmienia pozostałych. Szansa w materiale to siła dropu podzielona przez sumę sił wszystkich dropów.",
            "Each drop has its own 0–100 slider. Sliders are independent: moving one does not change the others. The chance in the material is the drop's strength divided by the sum of all drops' strengths.",
            "各ドロップには0〜100の専用スライダーがあります。スライダーは独立しており、1つを動かしても他は変わりません。素材内での確率は、ドロップの強さを全ドロップの強さの合計で割った値です。");
        add("Szansa w tym materiale",
            "Chance in this material",
            "この素材での確率");
        add("W projekcie nie ma jeszcze żadnej statuy. Utwórz ją (prawy klik w oknie Project → Create → Statua Nagród → Statua) albo wybierz Tools → Statua Nagród → Utwórz przykładowe dane.",
            "There is no statue in the project yet. Create one (right click in the Project window → Create → Statua Nagród → Statua) or choose Tools → Statua Nagród → Utwórz przykładowe dane.",
            "プロジェクトに像がまだありません。作成してください（Projectウィンドウで右クリック → Create → Statua Nagród → Statua）。または Tools → Statua Nagród → Utwórz przykładowe dane を選びます。");
        add("Ta statua nie ma przypisanej puli. Przypisz ją w polu Base Pool (sekcja „Ustawienia statuy” poniżej).",
            "This statue has no pool assigned. Assign it in the Base Pool field (section “Statue settings” below).",
            "この像にはプールが割り当てられていません。Base Poolフィールド（下の「像の設定」セクション）で割り当ててください。");
        add("Zapisz zmiany na dysk (jak Ctrl+S)",
            "Save changes to disk (like Ctrl+S)",
            "変更をディスクに保存（Ctrl+Sと同じ）");
        add("Pokaż pulę w Project",
            "Show pool in Project",
            "プールをProjectで表示");
        add("Koszt: {0} za próbę. Przycisk ×{1} kosztuje {2}. Edytowana pula: {3}.",
            "Cost: {0} per pull. The ×{1} button costs {2}. Pool being edited: {3}.",
            "コスト: 1回あたり{0}。×{1}ボタンは{2}。編集中のプール: {3}。");
        add("Pora {0} nie ma własnej puli, więc gra używa puli podstawowej. Zmiany poniżej dotyczą puli podstawowej. Własną pulę pory przypiszesz w „Ustawienia statuy” (Season Pools).",
            "Season {0} has no pool of its own, so the game uses the base pool. The changes below apply to the base pool. You can assign a season's own pool in “Statue settings” (Season Pools).",
            "季節{0}には専用のプールがないため、ゲームは基本プールを使います。以下の変更は基本プールに対するものです。季節専用のプールは「像の設定」（Season Pools）で割り当てられます。");
        add("Nagrody w puli",
            "Rewards in the pool",
            "プール内の報酬");
        add("Nagroda",
            "Reward",
            "報酬");
        add("Rzadkość",
            "Rarity",
            "レアリティ");
        add("Ilość",
            "Amount",
            "数量");
        add("Waga",
            "Weight",
            "重み");
        add("Szansa",
            "Chance",
            "確率");
        add("Z gwarancją",
            "With guarantee",
            "天井時");
        add("Żaden wpis nie pasuje do wyszukiwania.",
            "No entry matches the search.",
            "検索に一致するエントリがありません。");
        add("Dodaj wpis",
            "Add entry",
            "エントリを追加");
        add("Tworzy nową nagrodę (plik w Project) z unikalnym ID i od razu dodaje ją do tej puli.",
            "Creates a new reward (a file in Project) with a unique ID and adds it right away to this pool.",
            "一意のIDを持つ新しい報酬（Project内のファイル）を作成し、すぐにこのプールへ追加します。");
        add("Szansa = waga ÷ suma wag. Wagi 7, 2 i 1 dają te same szanse co 70, 20 i 10. Okno, symulator i gra liczą szanse tą samą regułą.",
            "Chance = weight ÷ sum of weights. Weights 7, 2 and 1 give the same chances as 70, 20 and 10. The window, the simulator and the game calculate chances by the same rule.",
            "確率 = 重み ÷ 重みの合計。重み7・2・1は、70・20・10と同じ確率になります。ウィンドウ、シミュレーター、ゲームは同じルールで確率を計算します。");
        add("Dane nagrody i własna siła w gwarancji.",
            "Reward data and its own strength in the guarantee.",
            "報酬のデータと、天井での固有の強さ。");
        add("Usuń wpis z puli (Ctrl+Z go przywróci).",
            "Remove entry from the pool (Ctrl+Z restores it).",
            "エントリをプールから削除（Ctrl+Zで元に戻せます）。");
        add("Wybierz nagrodę z listy, żeby edytować jej dane.",
            "Choose a reward from the list to edit its data.",
            "報酬のデータを編集するには、リストから報酬を選んでください。");
        add("Gwarancja",
            "Guarantee",
            "天井");
        add("Własna siła tej nagrody w próbie gwarantowanej",
            "This reward's own strength in a guaranteed pull",
            "天井時の1回でのこの報酬固有の強さ");
        add("Odznaczone: siła liczona ze zwykłej wagi. Szansa w gwarancji = siła ÷ suma sił uprawnionych nagród (podgląd w kolumnie „Z gwarancją”).",
            "Unchecked: strength is taken from the normal weight. Chance in the guarantee = strength ÷ sum of strengths of eligible rewards (preview in the “With guarantee” column).",
            "チェックなし: 強さは通常の重みから計算します。天井での確率 = 強さ ÷ 対象報酬の強さの合計（「天井時」列でプレビュー）。");
        add("Zwiększona szansa (poziom: {0})",
            "Increased chance (level: {0})",
            "確率アップ（レベル: {0}）");
        add("Wybrane nagrody dostają więcej wagi z każdym poziomem. Poziom ustawia gra (PlayerStateHolder.SetOgnikLevel). Tabela powyżej pokazuje czystą pulę; efekt zobaczysz w Kalkulatorze i Symulatorze po wpisaniu poziomu w nagłówku okna.",
            "Chosen rewards get more weight with each level. The level is set by the game (PlayerStateHolder.SetOgnikLevel). The table above shows the pure pool; you will see the effect in the Calculator and Simulator after entering the level in the window header.",
            "選んだ報酬は、レベルが上がるごとに重みが増えます。レベルはゲームが設定します（PlayerStateHolder.SetOgnikLevel）。上の表は元のプールを示しています。効果は、ウィンドウ上部でレベルを入力すると計算機とシミュレーターで確認できます。");
        add("Ustawienia statuy (ID, nazwa, koszt, pule, pory, materiały)",
            "Statue settings (ID, name, cost, pools, seasons, materials)",
            "像の設定（ID・名前・コスト・プール・季節・素材）");
        add("Szansa tej nagrody w próbie gwarantowanej.",
            "This reward's chance in a guaranteed pull.",
            "天井時の1回でのこの報酬の確率です。");
        add("Ta nagroda nie wypada z gwarancji: rzadkość niższa niż minimalna albo brak nagrody.",
            "This reward does not drop from the guarantee: its rarity is lower than the minimum, or there is no reward.",
            "この報酬は天井では出ません。レアリティが最低ラインより低いか、報酬がありません。");
        add("Suma wag: {0}",
            "Sum of weights: {0}",
            "重みの合計: {0}");
        add("Włączona: próba nr {0} po {1} nietrafieniach z rzędu przyznaje nagrodę {2} lub lepszą. Licznik jest osobny dla każdej statuy i przechodzi między porami.",
            "On: pull no. {0} after {1} misses in a row grants a reward of {2} or better. The counter is separate for each statue and carries across seasons.",
            "有効: 連続{1}回ハズレの後の{0}回目で、{2}以上の報酬が確定します。カウンターは像ごとに別で、季節をまたいで引き継がれます。");
        add("Wyłączona. Włączysz ją polem Enabled.",
            "Off. Turn it on with the Enabled field.",
            "無効です。Enabledフィールドで有効にできます。");
        add("Pula jest poprawna: losowanie i symulacja ruszą bez błędów.",
            "The pool is valid: drawing and simulation will run without errors.",
            "プールは正常です。抽選とシミュレーションはエラーなく動作します。");
        add("Symulator losuje na osobnym, tymczasowym stanie: nie zużywa Twoich żetonów i niczego nie zapisuje. Używa tego samego kodu losowania co gra. To samo ziarno daje zawsze ten sam raport.",
            "The Simulator draws on a separate, temporary state: it does not use your tokens and saves nothing. It uses the same drawing code as the game. The same seed always gives the same report.",
            "シミュレーターは別の一時的な状態で抽選します。あなたのトークンは消費せず、何も保存しません。ゲームと同じ抽選コードを使い、同じシードなら必ず同じレポートになります。");
        add("Ustawienia symulacji",
            "Simulation settings",
            "シミュレーション設定");
        add("Liczba prób",
            "Number of pulls",
            "試行回数");
        add("Ziarno (seed)",
            "Seed",
            "シード");
        add("Szybki wybór prób:",
            "Quick choice of pulls:",
            "試行回数のクイック選択:");
        add("Losowe ziarno",
            "Random seed",
            "ランダムなシード");
        add("Uruchom symulację",
            "Run simulation",
            "シミュレーションを実行");
        add("Symulator Statuy Nagród",
            "Reward Statue Simulator",
            "報酬の像 シミュレーター");
        add("Próba {0} z {1}",
            "Pull {0} of {1}",
            "{0} / {1} 回目");
        add("Symulacja się nie uruchomiła:",
            "The simulation did not start:",
            "シミュレーションを開始できませんでした:");
        add("pula podstawowa",
            "base pool",
            "基本プール");
        add("pora {0}",
            "season {0}",
            "季節 {0}");
        add("Raport: statua „{0}”, pula „{1}”, {2}",
            "Report: statue “{0}”, pool “{1}”, {2}",
            "レポート: 像「{0}」、プール「{1}」、{2}");
        add("Próby: {0} z {1} (przerwano), ziarno: {2}",
            "Pulls: {0} of {1} (canceled), seed: {2}",
            "試行: {1}回中{0}回（中断）、シード: {2}");
        add("Próby: {0}, ziarno: {1}",
            "Pulls: {0}, seed: {1}",
            "試行: {0}回、シード: {1}");
        add("Symulacja została przerwana, więc raport obejmuje tylko wykonane próby.",
            "The simulation was canceled, so the report covers only the pulls that were done.",
            "シミュレーションは中断されたため、レポートは実行済みの試行のみを対象としています。");
        add("Rzadkie lub lepsze ({0}+)",
            "Rare or better ({0}+)",
            "レア以上（{0}以上）");
        add("Odsetek prób, w których wypadła nagroda rzadka lub lepsza (po gwarancji).",
            "Share of pulls that gave a rare or better reward (after the guarantee).",
            "レア以上の報酬が出た試行の割合です（天井適用後）。");
        add("Szansa samej puli",
            "Chance of the pool alone",
            "プール単体の確率");
        add("To samo, ale bez gwarancji: wynik czystej puli.",
            "The same, but without the guarantee: the result of the pure pool.",
            "同じですが天井なしの値、つまり元のプールだけの結果です。");
        add("Gwarancja zadziałała",
            "Guarantee triggered",
            "天井が発動");
        add("Próby z podbitą szansą",
            "Pulls with boosted chance",
            "確率アップした試行");
        add("Miękka gwarancja: ile prób miało zwiększoną szansę na rzadką nagrodę (od {0} nietrafień z rzędu). Przez nią wynik „Rzadkie lub lepsze” jest wyższy niż „Szansa samej puli”.",
            "Soft guarantee: how many pulls had an increased chance of a rare reward (from {0} misses in a row). Because of it, the “Rare or better” result is higher than the “Chance of the pool alone”.",
            "ソフト天井: レア報酬の確率が上がっていた試行の数です（連続{0}回ハズレから）。これにより「レア以上」の結果は「プール単体の確率」より高くなります。");
        add("Kopiuj raport do schowka",
            "Copy report to clipboard",
            "レポートをクリップボードにコピー");
        add("Podział na rzadkości",
            "Breakdown by rarity",
            "レアリティ別の内訳");
        add("Wynik symulacji",
            "Simulation result",
            "シミュレーション結果");
        add("Wykres rozkładu: wynik kontra szansa puli (biała kreska)",
            "Distribution chart: result vs. pool chance (white line)",
            "分布グラフ: 結果とプールの確率（白い線）");
        add("{0} (pula {1})",
            "{0} (pool {1})",
            "{0}（プール {1}）");
        add("Tabela szczegółowa",
            "Detailed table",
            "詳細表");
        add("Szansa w puli",
            "Chance in pool",
            "プールでの確率");
        add("Trafienia",
            "Hits",
            "当選数");
        add("Z gwarancji",
            "From guarantee",
            "天井から");
        add("Podgląd z nagłówka okna:",
            "Preview from the window header:",
            "ウィンドウ上部のプレビュー:");
        add("{0} poz. {1} (zwiększona szansa nagród z sekcji „Zwiększona szansa”)",
            "{0} lvl {1} (higher chance of rewards from the “Increased chance” section)",
            "{0} Lv.{1}（「確率アップ」セクションの報酬の確率が上昇）");
        add("ilość nagród ×{0}",
            "reward quantity ×{0}",
            "報酬の数量 ×{0}");
        add(". Ustaw 0 i 1, żeby zobaczyć czystą pulę.",
            ". Set 0 and 1 to see the pure pool.",
            "。0と1に設定すると元のプールが表示されます。");
        }
    }
}
