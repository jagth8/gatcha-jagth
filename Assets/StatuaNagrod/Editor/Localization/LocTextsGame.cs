using System;

namespace StatuaNagrod.EditorTools
{
    // Tłumaczenia: statuy dodawane do gry (kreator „Nowa statua”, sekcje „Dodaj do gry” i „Waluty”, wstawianie do sceny,
    // prefaby, wymiana modelu, skrypt połączenia z ekwipunkiem). Klucz = polski tekst.
    internal static class LocTextsGame
    {
        internal static void Fill(Action<string, string, string> add)
        {
            add("Plik już istnieje: {0}",
                "The file already exists: {0}",
                "ファイルは既に存在します: {0}");
            add("Zapisano skrypt: {0}",
                "Script saved: {0}",
                "スクリプトを保存しました: {0}");
            add("Dodaj go jako komponent do dowolnego obiektu w scenie i wpisz swój ekwipunek w metodzie OnRewardGranted.",
                "Add it as a component to any object in the scene and put your inventory code in the OnRewardGranted method.",
                "シーン内の任意のオブジェクトにコンポーネントとして追加し、OnRewardGranted メソッドに自分のインベントリのコードを書いてください。");
            add("Zaznacz statuę w scenie albo prefab statuy w oknie Project.",
                "Select a statue in the scene or a statue prefab in the Project window.",
                "シーン内の像、またはProjectウィンドウの像のプレハブを選択してください。");
            add("Wskaż własny model albo prefab.",
                "Pick your own model or prefab.",
                "自分のモデルまたはプレハブを指定してください。");
            add("Ten prefab nie jest statuą (brak StatueInteractable).",
                "This prefab is not a statue (no StatueInteractable).",
                "このプレハブは像ではありません（StatueInteractable がありません）。");
            add("Zaznacz statuę w scenie.",
                "Select a statue in the scene.",
                "シーン内の像を選択してください。");
            add("Model nie może być tym samym obiektem co statua.",
                "The model cannot be the same object as the statue.",
                "モデルを像と同じオブジェクトにすることはできません。");
            add("Zamieniono model „{0}” na „{1}”.",
                "Replaced the model “{0}” with “{1}”.",
                "モデル「{0}」を「{1}」に置き換えました。");
            add("Statua miała już własny model. Dodano „{0}” jako nowe dziecko „Model”.",
                "The statue already had its own model. Added “{0}” as a new “Model” child.",
                "この像には既に独自のモデルがありました。「{0}」を新しい子オブジェクト「Model」として追加しました。");
            add("Najpierw wybierz statuę.",
                "Pick a statue first.",
                "まず像を選択してください。");
            add("Bez zmian: prefab już istnieje ({0}).",
                "No changes: the prefab already exists ({0}).",
                "変更なし: プレハブは既に存在します（{0}）。");
            add("Nie udało się zapisać prefabu: {0}",
                "Could not save the prefab: {0}",
                "プレハブを保存できませんでした: {0}");
            add("Zapisano prefab statuy: {0}",
                "Statue prefab saved: {0}",
                "像のプレハブを保存しました: {0}");
            add("W scenie musi być prefab Systemy_Statuy.",
                "The scene needs the Systemy_Statuy prefab.",
                "シーンには Systemy_Statuy プレハブが必要です。");
            add("Zapisano prefab systemów: {0}",
                "Systems prefab saved: {0}",
                "システムのプレハブを保存しました: {0}");
            add("Prefab już istnieje:\n{0}\n\nNadpisać go? Ręczne zmiany w tym prefabie zostaną utracone.",
                "The prefab already exists:\n{0}\n\nOverwrite it? Changes made to this prefab by hand will be lost.",
                "プレハブは既に存在します:\n{0}\n\n上書きしますか？このプレハブに手動で加えた変更は失われます。");
            add("Dodano obiekt „Systemy statuy”.",
                "Added the “Systemy statuy” object.",
                "オブジェクト「Systemy statuy」を追加しました。");
            add("Systemy statuy już są w scenie, użyto istniejących.",
                "The statue systems are already in the scene, so the existing ones were used.",
                "像のシステムは既にシーンにあるため、既存のものを使用しました。");
            add("Statua działa na zaznaczonym obiekcie „{0}”.",
                "The statue now works on the selected object “{0}”.",
                "像は選択したオブジェクト「{0}」で動作します。");
            add("Dodano statuę „{0}” z domyślnym modelem.",
                "Added the statue “{0}” with the default model.",
                "像「{0}」を標準モデルで追加しました。");
            add("Uwaga: w scenie nie ma obiektu z tagiem Player. Oznacz gracza tagiem Player albo wpisz go w polu Player na statuie.",
                "Note: there is no object tagged Player in the scene. Tag your player Player, or set it in the Player field on the statue.",
                "注意: シーンに Player タグのオブジェクトがありません。プレイヤーに Player タグを付けるか、像の Player フィールドに設定してください。");
            add("W scenie jest obiekt z PlayerStateHolder (Systemy statuy).",
                "The scene has an object with PlayerStateHolder (statue systems).",
                "シーンに PlayerStateHolder を持つオブジェクト（像のシステム）があります。");
            add("W scenie jest obiekt z tagiem Player (albo pole Player na statuie).",
                "The scene has an object tagged Player (or the Player field on the statue).",
                "シーンに Player タグのオブジェクト（または像の Player フィールド）があります。");
            add("W scenie stoi statua „{0}”.",
                "The statue “{0}” is in the scene.",
                "シーンに像「{0}」があります。");
            add("W scenie stoi jakaś statua.",
                "A statue is in the scene.",
                "シーンに像があります。");
            add("Statua ma niepustą pulę nagród.",
                "The statue has a non-empty reward pool.",
                "像の報酬プールが空ではありません。");
            add("Nowa statua",
                "New statue",
                "新しい像");
            add("Otwiera formularz nowej statuy z własnymi dropami, bannerami i ceną.",
                "Opens the form for a new statue with its own drops, banners and price.",
                "独自のドロップ、バナー、価格を持つ新しい像のフォームを開きます。");
            add("Otwiera formularz nowej statuy z własną pulą dropów, bannerami i ceną.",
                "Opens the form for a new statue with its own drop pool, banners and price.",
                "独自のドロッププール、バナー、価格を持つ新しい像のフォームを開きます。");
            add("Dodaj do gry",
                "Add to game",
                "ゲームに追加");
            add("Wstaw wybraną statuę do swojej gry: do otwartej sceny, jako prefab albo na własnym modelu. Dodatek nie zmienia skryptów gry.",
                "Put the selected statue into your game: into the open scene, as a prefab, or on your own model. The add-on never changes your game scripts.",
                "選択した像をゲームに入れます。開いているシーンへ、プレハブとして、または自分のモデルで。アドオンがゲームのスクリプトを変更することはありません。");
            add("Domyślny model",
                "Default model",
                "標準モデル");
            add("Kapsuła 3D",
                "3D capsule",
                "3Dカプセル");
            add("Kwadrat 2D (sprite)",
                "2D square (sprite)",
                "2D四角形（スプライト）");
            add("Domyślny model statuy w scenie i w prefabie. Możesz go potem zastąpić własnym modelem.",
                "The default statue model in the scene and in the prefab. You can replace it with your own model later.",
                "シーンとプレハブでの像の標準モデルです。後で自分のモデルに置き換えられます。");
            add("Wstaw do sceny",
                "Place in scene",
                "シーンに配置");
            add("Dodaje do otwartej sceny statuę (na zaznaczonym obiekcie albo z domyślnym modelem) i Systemy statuy, jeśli ich brakuje.",
                "Adds the statue to the open scene (on the selected object or with the default model), plus the statue systems if they are missing.",
                "開いているシーンに像（選択したオブジェクト上、または標準モデルで）を追加し、足りなければ像のシステムも追加します。");
            add("Utwórz prefab statuy",
                "Create statue prefab",
                "像のプレハブを作成");
            add("Zapisuje statuę jako prefab w Assets/_Game/Prefabs/StatuaNagrod.",
                "Saves the statue as a prefab in Assets/_Game/Prefabs/StatuaNagrod.",
                "像を Assets/_Game/Prefabs/StatuaNagrod にプレハブとして保存します。");
            add("Utwórz prefab systemów",
                "Create systems prefab",
                "システムのプレハブを作成");
            add("Zapisuje prefab Systemy_Statuy (PlayerStateHolder i RewardLookup). Potrzebny raz na scenę.",
                "Saves the Systemy_Statuy prefab (PlayerStateHolder and RewardLookup). Needed once per scene.",
                "Systemy_Statuy プレハブ（PlayerStateHolder と RewardLookup）を保存します。シーンごとに1つ必要です。");
            add("Własny model",
                "Your own model",
                "自分のモデル");
            add("Zaznacz statuę w scenie (albo prefab statuy w oknie Project), wskaż własny model lub prefab i kliknij „Zamień model”. Domyślna kapsuła albo kwadrat zostaną zastąpione.",
                "Select a statue in the scene (or a statue prefab in the Project window), pick your own model or prefab and click “Replace model”. The default capsule or square is replaced.",
                "シーン内の像（またはProjectウィンドウの像のプレハブ）を選択し、自分のモデルまたはプレハブを指定して「モデルを置き換え」を押してください。標準のカプセルや四角形が置き換えられます。");
            add("Zamień model",
                "Replace model",
                "モデルを置き換え");
            add("Zastępuje domyślny model zaznaczonej statuy wskazanym modelem. Ctrl+Z cofa zmianę w scenie.",
                "Replaces the default model of the selected statue with the model you picked. Ctrl+Z undoes the change in the scene.",
                "選択した像の標準モデルを、指定したモデルに置き換えます。Ctrl+Zでシーン上の変更を元に戻せます。");
            add("Połączenie z ekwipunkiem",
                "Inventory connection",
                "インベントリ連携");
            add("Tworzy gotowy skrypt, który przepisuje wylosowane nagrody do Twojego ekwipunku oraz pozwala grze dawać i odbierać walutę. Plik trafia do Assets/_Game/Scripts/StatuaNagrod i nigdy nie jest nadpisywany.",
                "Creates a ready script that copies drawn rewards into your inventory and lets your game give and take currency. The file goes to Assets/_Game/Scripts/StatuaNagrod and is never overwritten.",
                "引いた報酬を自分のインベントリへ渡し、ゲームが通貨を付与・消費できるようにする完成済みスクリプトを作成します。ファイルは Assets/_Game/Scripts/StatuaNagrod に保存され、上書きされることはありません。");
            add("Nazwa klasy",
                "Class name",
                "クラス名");
            add("Nazwa skryptu. Polskie znaki i spacje zostaną zamienione na poprawną nazwę klasy.",
                "The script name. Polish letters and spaces are turned into a valid class name.",
                "スクリプト名です。ポーランド語の文字やスペースは有効なクラス名に変換されます。");
            add("Utwórz połączenie z ekwipunkiem",
                "Create inventory connection",
                "インベントリ連携を作成");
            add("Zapisuje skrypt połączenia i zaznacza go w oknie Project.",
                "Saves the connection script and selects it in the Project window.",
                "連携スクリプトを保存し、Projectウィンドウで選択します。");
            add("Gotowość gry",
                "Game readiness",
                "ゲームの準備状況");
            add("Sprawdza otwartą scenę. Lista odświeża się po każdej akcji powyżej.",
                "Checks the open scene. The list refreshes after every action above.",
                "開いているシーンを確認します。上の操作のたびに一覧が更新されます。");
            add("Waluty",
                "Currencies",
                "通貨");
            add("Każda waluta ma osobne saldo gracza, np. kryształy i monety. Statua płaci wybraną walutą (pole Waluta w zakładce Statua), a puste pole to żetony. Walutę dopisujesz graczowi w grze przez AddCurrency.",
                "Every currency has its own player balance, e.g. crystals and coins. A statue charges the currency chosen in the Currency field on the Statue tab; an empty field means tokens. In your game you give the player currency with AddCurrency.",
                "通貨ごとにプレイヤーの残高は別々です（例: クリスタルとコイン）。像は「像」タブの通貨フィールドで選んだ通貨を消費し、空欄ならトークンです。ゲーム内では AddCurrency でプレイヤーに通貨を付与します。");
            add("W projekcie nie ma jeszcze własnych walut. Statuy płacą żetonami.",
                "The project has no custom currencies yet. Statues charge tokens.",
                "プロジェクトにはまだ独自の通貨がありません。像はトークンを消費します。");
            add("{0} (ID: {1}), saldo początkowe: {2}",
                "{0} (ID: {1}), starting balance: {2}",
                "{0}（ID: {1}）、初期残高: {2}");
            add("Waluta „{0}” nie ma ID, więc jej saldo jest liczone razem z żetonami. Wpisz ID w jej assecie.",
                "The currency “{0}” has no ID, so its balance is counted together with tokens. Enter an ID in its asset.",
                "通貨「{0}」にはIDがないため、残高はトークンと一緒に数えられます。アセットにIDを入力してください。");
            add("ID „{0}” ma więcej niż jedna waluta, więc ich salda się zleją. Zmień ID w jednym z assetów.",
                "More than one currency has the ID “{0}”, so their balances would merge. Change the ID in one of the assets.",
                "ID「{0}」を持つ通貨が複数あるため、残高が混ざってしまいます。いずれかのアセットのIDを変更してください。");
            add("1 sztuka (np. moneta)",
                "1 piece (e.g. coin)",
                "1個（例: コイン）");
            add("2–4 sztuki (np. monety)",
                "2–4 pieces (e.g. coins)",
                "2〜4個（例: コイン）");
            add("5 i więcej (np. monet)",
                "5 or more (e.g. coins)",
                "5個以上（例: コイン）");
            add("Saldo początkowe nowej gry",
                "Starting balance of a new game",
                "新規ゲームの初期残高");
            add("Ile tej waluty gracz ma na starcie nowej gry (0 = nic). Wczytany zapis ma pierwszeństwo.",
                "How much of this currency the player has at the start of a new game (0 = none). A loaded save takes priority.",
                "新規ゲーム開始時にプレイヤーが持つこの通貨の量です（0 = なし）。読み込んだセーブが優先されます。");
            add("Utwórz walutę",
                "Create currency",
                "通貨を作成");
            add("Utworzono walutę „{0}” (ID: {1}). Wybierz ją w polu Waluta w zakładce Statua.",
                "Created the currency “{0}” (ID: {1}). Pick it in the Currency field on the Statue tab.",
                "通貨「{0}」（ID: {1}）を作成しました。「像」タブの通貨フィールドで選択してください。");
            add("Tworzy asset waluty. Nie przypisuje jej żadnej statui.",
                "Creates a currency asset. It is not assigned to any statue.",
                "通貨アセットを作成します。どの像にも割り当てません。");
            add("W projekcie nie ma jeszcze żadnej statuy. Utwórz własną (przycisk „Nowa statua”) albo przykładowe dane, a potem dodawaj własne bannery, dropy i grafiki.",
                "The project has no statue yet. Create your own (the “New statue” button) or the sample data, then add your own banners, drops and artwork.",
                "プロジェクトにはまだ像がありません。独自の像（「新しい像」ボタン）またはサンプルデータを作成してから、バナー、ドロップ、画像を追加してください。");
            add("Kolejna statua z własną pulą dropów, bannerami, ceną i walutą.",
                "Another statue with its own drop pool, banners, price and currency.",
                "独自のドロッププール、バナー、価格、通貨を持つ、もう1つの像です。");
            add("Każda statua ma własną pulę dropów, własne bannery, własną cenę i walutę. Wpisz nazwę, resztę ustawiono z góry rozsądnie, a po utworzeniu zmienisz wszystko w zakładce Statua.",
                "Every statue has its own drop pool, banners, price and currency. Enter a name; the rest is preset sensibly and you can change everything on the Statue tab afterwards.",
                "像ごとに独自のドロッププール、バナー、価格、通貨があります。名前を入力してください。残りは適切に設定済みで、作成後に「像」タブですべて変更できます。");
            add("Nazwa statuy",
                "Statue name",
                "像の名前");
            add("Nazwa pokazywana graczowi, np. Posąg Ognia.",
                "The name shown to the player, e.g. Fire Statue.",
                "プレイヤーに表示される名前です（例: 炎の像）。");
            add("ID statuy",
                "Statue ID",
                "像のID");
            add("Własny obrazek statuy w oknie losowania. Można go dodać też później. Puste = sam tekst.",
                "Your own statue image in the draw window. You can add it later too. Empty = text only.",
                "抽選ウィンドウに表示される像の画像です。後から追加することもできます。空欄ならテキストのみです。");
            add("Waluta, którą gracz płaci za losowanie w tej statui. Puste = żetony. Nową walutę utworzysz w sekcji „Waluty” na stronie Start.",
                "The currency the player pays with for draws at this statue. Empty = tokens. Create a new currency in the “Currencies” section on the Start page.",
                "この像の抽選でプレイヤーが支払う通貨です。空欄ならトークンです。新しい通貨はスタートページの「通貨」セクションで作成できます。");
            add("Koszt jednej próby",
                "Cost of one pull",
                "1回の抽選コスト");
            add("Ile waluty kosztuje jedno losowanie w tej statui (minimum 1).",
                "How much currency one draw at this statue costs (minimum 1).",
                "この像で1回抽選するのに必要な通貨の量です（最小1）。");
            add("Ile prób w serii",
                "Pulls in a multi-pull",
                "まとめ引きの回数");
            add("Ile losowań naraz daje przycisk serii (minimum 2). Cena serii to koszt próby razy ta liczba.",
                "How many draws the multi-pull button makes at once (minimum 2). The multi-pull price is the pull cost times this number.",
                "まとめ引きボタンで一度に行う抽選の回数です（最小2）。まとめ引きの価格は1回のコストにこの数を掛けたものです。");
            add("Utwórz statuę",
                "Create statue",
                "像を作成");
            add("Tworzy statuę i jej pulę, a potem ją wybiera w oknie.",
                "Creates the statue and its pool, then selects it in the window.",
                "像とそのプールを作成し、ウィンドウで選択します。");
            add("Pusta pula (dropy dodasz potem)",
                "Empty pool (add drops later)",
                "空のプール（ドロップは後で追加）");
            add("Kopia puli: {0}",
                "Copy of the pool: {0}",
                "プールのコピー: {0}");
            add("Start z",
                "Start from",
                "開始内容");
            add("Pusta pula albo kopia puli innej statuy (nagrody, ilości i wagi; bez bannerów i pul pór). Kopia jest niezależna od oryginału.",
                "An empty pool or a copy of another statue’s pool (rewards, amounts and weights; no banners or season pools). The copy is independent of the original.",
                "空のプール、または別の像のプールのコピー（報酬、数量、重み。バナーや季節のプールは含みません）です。コピーは元のプールとは独立しています。");
            add("Wpisz nazwę statuy.",
                "Enter a statue name.",
                "像の名前を入力してください。");
            add("Pula: {0}",
                "Pool: {0}",
                "プール: {0}");
            add("Pula jest kopią puli wybranej statuy.",
                "The pool is a copy of the chosen statue’s pool.",
                "プールは選択した像のプールのコピーです。");
            add("Pula jest pusta: dodaj dropy w zakładce Statua.",
                "The pool is empty: add drops on the Statue tab.",
                "プールは空です。「像」タブでドロップを追加してください。");
            add("Utworzono statuę „{0}” (ID: {1}). {2}",
                "Created the statue “{0}” (ID: {1}). {2}",
                "像「{0}」（ID: {1}）を作成しました。{2}");
            add("Zamiast żetonów gracz może płacić czymkolwiek innym, np. kryształami. Każda waluta ma własne saldo, a statua płaci wybraną. Puste pole to żetony, więc stare zapisy nadal działają.",
                "Instead of tokens the player can pay with anything else, e.g. crystals. Every currency has its own balance and the statue charges the chosen one. An empty field means tokens, so old saves keep working.",
                "トークンの代わりに、クリスタルなど好きなものでプレイヤーが支払えます。通貨ごとに残高は別で、像は選んだ通貨を消費します。空欄ならトークンなので、古いセーブも引き続き使えます。");
        }
    }
}
