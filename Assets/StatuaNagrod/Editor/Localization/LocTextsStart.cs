using System;

namespace StatuaNagrod.EditorTools
{
    // Tłumaczenia: zakładka „Start”, kreator banerów, karta „Wygląd i waluta statuy” oraz scena podglądu statuy. Klucz = polski tekst.
    internal static class LocTextsStart
    {
        internal static void Fill(Action<string, string, string> add)
        {
            add("Scena podglądu już istnieje:\n{0}\n\nNadpisać ją nową? Zmiany wprowadzone ręcznie w tej scenie zostaną utracone.",
                "The preview scene already exists:\n{0}\n\nOverwrite it with a new one? Changes made to this scene by hand will be lost.",
                "プレビューシーンは既に存在します:\n{0}\n\n新しいシーンで上書きしますか？このシーンに手動で加えた変更は失われます。");
            add("Statua Nagród: scena podglądu gotowa: {0}\nStatuy w podglądzie: {1}.",
                "Reward Statue: preview scene ready: {0}\nStatues in the preview: {1}.",
                "報酬の像: プレビューシーンの準備ができました: {0}\nプレビュー内の像: {1}。");
            add("\nNaciśnij Play: okno statuy otwiera się samo, a panel po lewej dodaje żetony, materiały i przedmioty.",
                "\nPress Play: the statue window opens by itself, and the panel on the left adds tokens, materials and items.",
                "\nPlayを押すと像のウィンドウが自動で開き、左のパネルからトークン、素材、アイテムを追加できます。");
            add("Start",
                "Start",
                "スタート");
            add("Statua",
                "Statue",
                "像");
            add("Ikona waluty obok salda w oknie statuy. Puste = sam tekst.",
                "Currency icon next to the balance in the statue window. Empty = text only.",
                "像のウィンドウで残高の横に表示される通貨アイコンです。空欄ならテキストのみです。");
            add("Ikona waluty",
                "Currency icon",
                "通貨アイコン");
            add("Nowy baner",
                "New banner",
                "新しいバナー");
            add("Wpisz nazwę, wybierz obrazek i zaznacz wyróżnione dropy. Resztę ustawiono z góry rozsądnie, a po utworzeniu zmienisz wszystko w ustawieniach banera poniżej.",
                "Enter a name, pick an image and tick the featured drops. Everything else is preset sensibly, and after creating the banner you can change it all in the banner settings below.",
                "名前を入力し、画像を選び、ピックアップするドロップにチェックを入れてください。それ以外は適切な初期値が設定されており、作成後は下のバナー設定ですべて変更できます。");
            add("Nazwa banera",
                "Banner name",
                "バナー名");
            add("Nazwa pokazywana graczowi, np. Wiosenny pickup.",
                "Name shown to the player, e.g. Spring pickup.",
                "プレイヤーに表示される名前です。例: 春のピックアップ。");
            add("Stałe ID zapisywane w grze. Powstaje z nazwy (małe litery bez polskich znaków). Jeśli takie ID już istnieje, kreator dopisze numer.",
                "Permanent ID stored in the game. It is made from the name (lowercase, no Polish characters). If that ID already exists, the creator appends a number.",
                "ゲームに保存される固定IDです。名前から作られます（小文字、ポーランド語の文字なし）。同じIDが既にある場合は番号が追加されます。");
            add("Własny obrazek banera w pasku banera i w panelu wymiany. Można go dodać też później. Puste = sam tekst.",
                "Your own banner image, shown in the banner strip and in the exchange panel. You can also add it later. Empty = text only.",
                "バナーバーと交換パネルに表示される独自のバナー画像です。後から追加することもできます。空欄ならテキストのみです。");
            add("Wyróżnione dropy",
                "Featured drops",
                "ピックアップのドロップ");
            add("Zaznacz nagrody, które ten baner wyróżnia. Brakującej nagrody nie ma na liście? Utwórz ją w formularzu „Nowa nagroda” poniżej.",
                "Tick the rewards this banner features. Is a reward missing from the list? Create it in the “New reward” form below.",
                "このバナーでピックアップする報酬にチェックを入れてください。リストにない報酬は、下の「新しい報酬」フォームで作成できます。");
            add("Nowa nagroda (z własną ikoną)",
                "New reward (with your own icon)",
                "新しい報酬（独自アイコン付き）");
            add("Utwórz baner",
                "Create banner",
                "バナーを作成");
            add("Tworzy baner i jego pulę (jeśli trzeba), dopisuje baner do statuy i go wybiera.",
                "Creates the banner and its pool (if needed), adds the banner to the statue and selects it.",
                "バナーと（必要なら）そのプールを作成し、像に追加して選択します。");
            add("W projekcie nie ma jeszcze żadnych nagród. Utwórz pierwszą w formularzu „Nowa nagroda” poniżej.",
                "The project has no rewards yet. Create the first one in the “New reward” form below.",
                "プロジェクトにはまだ報酬がありません。下の「新しい報酬」フォームで最初の報酬を作成してください。");
            add("poza pulą statuy",
                "not in statue pool",
                "像のプール外");
            add("Wyróżnione: {0}",
                "Featured: {0}",
                "ピックアップ: {0}");
            add("Wszystkie wyróżnione są już w puli statuy, więc baner użyje jej bez zmian.",
                "All featured rewards are already in the statue pool, so the banner will use it unchanged.",
                "ピックアップ報酬はすべて像のプールに含まれているため、バナーはそのプールをそのまま使います。");
            add("{0} wyróżnionych nie ma w puli statuy. Kreator utworzy osobną pulę banera: kopię puli statuy plus te nagrody (ilość 1, waga 1).",
                "{0} featured rewards are not in the statue pool. The creator will make a separate banner pool: a copy of the statue pool plus those rewards (amount 1, weight 1).",
                "ピックアップ報酬のうち{0}個が像のプールにありません。作成ツールは専用のバナープール（像のプールのコピーにそれらの報酬を追加。数量1、重み1）を作成します。");
            add("Tworzy nowy plik nagrody (z ID z nazwy) i od razu ją zaznacza jako wyróżnioną. Do puli banera trafi automatycznie.",
                "Creates a new reward file (with an ID made from the name) and immediately ticks it as featured. It goes into the banner pool automatically.",
                "新しい報酬ファイル（IDは名前から作成）を作成し、すぐにピックアップとしてチェックします。バナープールには自動的に追加されます。");
            add("Nazwa nagrody",
                "Reward name",
                "報酬名");
            add("Ikona nagrody",
                "Reward icon",
                "報酬アイコン");
            add("Własny obrazek nagrody. Puste = nagroda bez ikony (można ją dodać później w zakładce Grafiki).",
                "Your own reward image. Empty = reward without an icon (you can add one later in the Graphics tab).",
                "報酬の独自画像です。空欄ならアイコンなしです（後で「グラフィック」タブで追加できます）。");
            add("Dodaj nagrodę",
                "Add reward",
                "報酬を追加");
            add("Wpisz nazwę nagrody.",
                "Enter a reward name.",
                "報酬名を入力してください。");
            add("Utworzono nagrodę „{0}” (ID: {1}) i zaznaczono ją jako wyróżnioną. Plik: {2}",
                "Created reward “{0}” (ID: {1}) and ticked it as featured. File: {2}",
                "報酬「{0}」（ID: {1}）を作成し、ピックアップにチェックしました。ファイル: {2}");
            add("Ile punktów banera gracz dostaje za każdą próbę losowania. 0 = baner bez punktów i bez wymiany.",
                "How many banner points the player gets for each pull. 0 = banner without points and without exchange.",
                "1回のガチャごとにプレイヤーが得るバナーポイント数です。0 = ポイントも交換もないバナー。");
            add("Wpisz nazwę banera.",
                "Enter a banner name.",
                "バナー名を入力してください。");
            add("Zaznacz co najmniej jedną wyróżnioną nagrodę albo utwórz nową w formularzu „Nowa nagroda”.",
                "Tick at least one featured reward or create a new one in the “New reward” form.",
                "ピックアップ報酬を1つ以上チェックするか、「新しい報酬」フォームで新しく作成してください。");
            add("Pula banera: {0}",
                "Banner pool: {0}",
                "バナープール: {0}");
            add("Powstała osobna pula banera ({0} dodanych nagród).",
                "A separate banner pool was created ({0} added rewards).",
                "専用のバナープールを作成しました（追加された報酬: {0}個）。");
            add("Baner używa puli statuy.",
                "The banner uses the statue pool.",
                "バナーは像のプールを使います。");
            add("Utworzono baner „{0}” (ID: {1}). {2}",
                "Created banner “{0}” (ID: {1}). {2}",
                "バナー「{0}」（ID: {1}）を作成しました。{2}");
            add("Dodaj nowy baner",
                "Add new banner",
                "新しいバナーを追加");
            add("Otwiera formularz: nazwa, obrazek, wyróżnione dropy, punkty i gwarancja 50/50.",
                "Opens the form: name, image, featured drops, points and 50/50 guarantee.",
                "フォームを開きます: 名前、画像、ピックアップドロップ、ポイント、50/50保証。");
            add("Wygląd i waluta statuy",
                "Statue look and currency",
                "像の見た目と通貨");
            add("Własny portret i tło okna tej statuy oraz waluta, za którą gracz losuje. Wszystko jest opcjonalne: puste zostawia dotychczasowy wygląd i zwykłe żetony.",
                "The portrait and window background of this statue, and the currency the player pulls with. Everything is optional: empty keeps the current look and ordinary tokens.",
                "この像の肖像とウィンドウ背景、およびプレイヤーが引くのに使う通貨です。すべて任意で、空欄なら現在の見た目と通常のトークンのままです。");
            add("Waluta",
                "Currency",
                "通貨");
            add("Waluta statuy",
                "Statue currency",
                "像の通貨");
            add("Puste = zwykłe żetony.",
                "Empty = ordinary tokens.",
                "空欄 = 通常のトークン。");
            add("Teraz: {0}. Wybierz walutę z listy albo utwórz nową poniżej.",
                "Now: {0}. Pick a currency from the list or create a new one below.",
                "現在: {0}。リストから通貨を選ぶか、下で新しく作成してください。");
            add("1 sztuka (np. kryształ)",
                "1 piece (e.g. crystal)",
                "1個（例: kryształ）");
            add("Forma przy liczbie 1, np. 1 kryształ.",
                "Form used for the number 1, e.g. 1 crystal.",
                "数が1のときの形です（例: 1 kryształ）。");
            add("2–4 sztuki (np. kryształy)",
                "2–4 pieces (e.g. crystals)",
                "2〜4個（例: kryształy）");
            add("Forma przy 2–4 sztukach, np. 2 kryształy. Ta forma jest też nazwą w etykietach (Kryształy: 5).",
                "Form used for 2–4 pieces, e.g. 2 crystals. This form is also the name in labels (Crystals: 5).",
                "2〜4個のときに使われる形です（例: 2 kryształy）。この形はラベル上の名前（Kryształy: 5）にも使われます。");
            add("5 i więcej (np. kryształów)",
                "5 and more (e.g. crystals)",
                "5個以上（例: kryształów）");
            add("Forma przy 5 i więcej sztukach oraz po słowach „Za mało”.",
                "Form used for 5 and more pieces and after the words “Not enough”.",
                "5個以上のとき、および「Za mało」（不足）の後に使われる形です。");
            add("Podgląd: {0}",
                "Preview: {0}",
                "プレビュー: {0}");
            add("Pokaż walutę w Project",
                "Show currency in Project",
                "通貨をProjectで表示");
            add("Nowa waluta",
                "New currency",
                "新しい通貨");
            add("Wpisz nazwę w trzech formach. Puste „2–4” i „5 i więcej” uzupełnią się formą „1 sztuka”.",
                "Enter the name in three forms. Empty “2–4” and “5 and more” are filled in from the “1 piece” form.",
                "名前を3つの形で入力してください。空欄の「2〜4」と「5個以上」は「1個」の形で補われます。");
            add("Utwórz i przypisz",
                "Create and assign",
                "作成して割り当て");
            add("Wpisz nazwę waluty w formie „1 sztuka”.",
                "Enter the currency name in the “1 piece” form.",
                "通貨名を「1個」の形で入力してください。");
            add("Tworzy asset waluty i wpisuje go w pole Currency tej statuy.",
                "Creates a currency asset and puts it in this statue's Currency field.",
                "この像のCurrencyフィールドに設定する通貨アセットを作成します。");
            add("W projekcie nie ma jeszcze żadnej statuy. Utwórz przykładowe dane (przycisk poniżej), a potem dodawaj własne bannery, dropy i grafiki.",
                "The project has no statue yet. Create sample data (button below), then add your own banners, drops and graphics.",
                "プロジェクトにはまだ像がありません。サンプルデータを作成し（下のボタン）、その後で独自のバナー、ドロップ、グラフィックを追加してください。");
            add("Utwórz przykładowe dane",
                "Create sample data",
                "サンプルデータを作成");
            add("Tworzy przykładową statuę, pule i nagrody, od których możesz zacząć.",
                "Creates a sample statue, pools and rewards to start from.",
                "出発点となるサンプルの像、プール、報酬を作成します。");
            add("Co chcesz zrobić?",
                "What do you want to do?",
                "何をしますか？");
            add("Nazwa, obrazek, wyróżnione dropy, punkty i gwarancja 50/50 w jednym formularzu.",
                "Name, image, featured drops, points and 50/50 guarantee in one form.",
                "名前、画像、ピックアップのドロップ、ポイント、50/50保証を1つのフォームで。");
            add("Dropy w puli i ich szanse, grafika statuy oraz własna waluta zamiast żetonów.",
                "Drops in the pool and their chances, statue graphics and your own currency instead of tokens.",
                "プール内のドロップとその確率、像のグラフィック、トークンの代わりの独自通貨。");
            add("Własne obrazki banerów, nagród, pór roku, pul i materiałów oraz ramki rzadkości.",
                "Your own images for banners, rewards, seasons, pools and materials, plus rarity frames.",
                "バナー、報酬、季節、プール、素材の独自画像とレアリティ枠。");
            add("Podgląd statuy",
                "Statue preview",
                "像のプレビュー");
            add("Tworzy prostą scenę: tylko okno statuy i panel testowy do dodawania waluty, materiałów i przedmiotów.",
                "Creates a simple scene: just the statue window and a test panel for adding currency, materials and items.",
                "シンプルなシーンを作成します: 像のウィンドウと、通貨・素材・アイテムを追加するテストパネルのみ。");
            add("Pozostałe narzędzia",
                "Other tools",
                "その他のツール");
            add("Dropy w puli: {0}. Bannery: {1}. Waluta: {2}. Koszt jednej próby: {3}.",
                "Drops in the pool: {0}. Banners: {1}. Currency: {2}. Cost of one pull: {3}.",
                "プール内のドロップ: {0}。バナー: {1}。通貨: {2}。1回のコスト: {3}。");
            add("Inną statuę wybierzesz na liście u góry okna.",
                "You can pick another statue in the list at the top of the window.",
                "別の像はウィンドウ上部のリストから選べます。");
        }
    }
}
