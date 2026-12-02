using System;

namespace StatuaNagrod.EditorTools
{
    // Tłumaczenia: kieszenie ekwipunku, przedmioty specjalne (skrzynki z procentami) i klucze eventowe z serwera. Klucz = polski tekst.
    internal static class LocTextsPockets
    {
        internal static void Fill(Action<string, string, string> add)
        {
            add("Przedmiot specjalny „{0}” nie ma ID. Wpisz ID w jego assecie.",
                "Special item “{0}” has no ID. Enter an ID in its asset.",
                "特別アイテム「{0}」にIDがありません。アセットにIDを入力してください。");
            add("Przedmiot specjalny „{0}” ma to samo ID („{1}”) co „{2}”. Ich ilości zleją się w zapisie gry.",
                "Special item “{0}” has the same ID (“{1}”) as “{2}”. Their amounts will merge in the save file.",
                "特別アイテム「{0}」は「{2}」と同じID（「{1}」）です。セーブデータ内で数量が統合されてしまいます。");
            add("Przedmiot specjalny „{0}” nie ma puli skrzynki, więc nic nie otwiera.",
                "Special item “{0}” has no chest pool, so it opens nothing.",
                "特別アイテム「{0}」には宝箱のプールがないため、何も開きません。");
            add("Skrzynka przedmiotu „{0}” nie ma żadnej nagrody z wagą większą od 0.",
                "The chest of item “{0}” has no reward with a weight above 0.",
                "アイテム「{0}」の宝箱に、重みが0より大きい報酬がありません。");
            add("Odpowiedź serwera jest za duża (limit 64 KB).",
                "The server response is too large (64 KB limit).",
                "サーバーの応答が大きすぎます（上限64 KB）。");
            add("Nie udało się połączyć z serwerem: {0}",
                "Could not connect to the server: {0}",
                "サーバーに接続できませんでした: {0}");
            add("Serwer odpowiada, ale plik jest niepoprawny: {0}",
                "The server responds, but the file is invalid: {0}",
                "サーバーは応答しますが、ファイルが不正です: {0}");
            add("Serwer odpowiada poprawnie. Aktywnych kluczy: {0}.",
                "The server responds correctly. Active keys: {0}.",
                "サーバーは正常に応答しています。有効なキー: {0}。");
            add("Ostrzeżenia: {0}.",
                "Warnings: {0}.",
                "警告: {0}。");
            add("Wymaga klucza eventowego (ID)",
                "Requires event key (ID)",
                "イベントキーが必要（ID）");
            add("ID klucza z serwera, który odblokowuje ten baner. Puste = baner jest zawsze dostępny.",
                "ID of the server key that unlocks this banner. Empty = the banner is always available.",
                "このバナーを解放するサーバーキーのIDです。空欄 = バナーは常に利用可能です。");
            add("Przedmioty specjalne",
                "Special items",
                "特別アイテム");
            add("Przedmiot specjalny (np. złoty klucz) ma dowolną nazwę i obrazek. Gracz trzyma go w ekwipunku w kieszeni „Przedmioty kluczowe”, a użyty przy statui otwiera skrzynkę: jedno losowanie z jej puli, bez kosztu, gwarancji i banera. Przedmiot dodajesz graczowi w grze przez AddSpecialItem.",
                "A special item (e.g. a golden key) can have any name and picture. The player keeps it in the “Key items” pocket of the inventory, and using it at a statue opens a chest: one draw from its pool, with no cost, pity or banner. You give the item to the player in your game with AddSpecialItem.",
                "特別アイテム（例: 金の鍵）には好きな名前と画像を付けられます。プレイヤーはインベントリの「キーアイテム」ポケットに持ち、像の前で使うと宝箱が開きます。そのプールから1回抽選され、コスト・天井・バナーは関係ありません。ゲーム内では AddSpecialItem でプレイヤーに渡します。");
            add("W projekcie nie ma jeszcze przedmiotów specjalnych.",
                "There are no special items in the project yet.",
                "プロジェクトにはまだ特別アイテムがありません。");
            add("brak puli",
                "no pool",
                "プールなし");
            add("{0} (ID: {1}), skrzynka: {2}",
                "{0} (ID: {1}), chest: {2}",
                "{0}（ID: {1}）、宝箱: {2}");
            add("Nowy przedmiot specjalny",
                "New special item",
                "新しい特別アイテム");
            add("Nazwa (np. Złoty klucz)",
                "Name (e.g. Golden key)",
                "名前（例: 金の鍵）");
            add("Opis",
                "Description",
                "説明");
            add("Obrazek przedmiotu",
                "Item picture",
                "アイテム画像");
            add("Obrazek przedmiotu w ekwipunku. Puste = sam tekst.",
                "The item picture in the inventory. Empty = text only.",
                "インベントリに表示されるアイテム画像です。空欄 = テキストのみ。");
            add("Sztuk na jedno użycie",
                "Pieces per use",
                "1回の使用で消費する数");
            add("Działa tylko przy wybranej statui",
                "Works only at the selected statue",
                "選択した像でのみ有効");
            add("Odznaczone = przedmiot działa przy każdej statui.",
                "Unchecked = the item works at every statue.",
                "チェックなし = すべての像で使えます。");
            add("Skrzynka z procentami",
                "Chest with percentages",
                "確率付きの宝箱");
            add("Zaznacz nagrody w skrzynce i wpisz, ile procent ma wypaść z każdej rzadkości (razem 100). Dodatek sam przeliczy to na wagi. Albo wskaż gotową pulę, wtedy zaznaczone nagrody i procenty są pomijane.",
                "Tick the rewards in the chest and enter what percentage should come from each rarity (100 in total). The add-on converts it to weights itself. Or pick a ready-made pool, then the ticked rewards and percentages are ignored.",
                "宝箱に入れる報酬にチェックを入れ、各レア度から出る割合（合計100）を入力してください。重みへの変換はアドオンが行います。作成済みのプールを指定した場合、チェックした報酬と割合は無視されます。");
            add("Gotowa pula (opcjonalnie)",
                "Ready-made pool (optional)",
                "既存のプール（任意）");
            add("{0} (%)",
                "{0} (%)",
                "{0} (%)");
            add("W projekcie nie ma jeszcze nagród.",
                "There are no rewards in the project yet.",
                "プロジェクトにはまだ報酬がありません。");
            add("{0} ({1})",
                "{0} ({1})",
                "{0}（{1}）");
            add("Utwórz przedmiot",
                "Create item",
                "アイテムを作成");
            add("Wpisz nazwę przedmiotu.",
                "Enter the item name.",
                "アイテム名を入力してください。");
            add("Skrzynka: {0}",
                "Chest: {0}",
                "宝箱: {0}");
            add("Utworzono przedmiot „{0}” (ID: {1}). Dodaj go do listy przedmiotów w PlayerStateHolder i dawaj graczowi przez AddSpecialItem.",
                "Created item “{0}” (ID: {1}). Add it to the item list in PlayerStateHolder and give it to the player with AddSpecialItem.",
                "アイテム「{0}」（ID: {1}）を作成しました。PlayerStateHolder のアイテム一覧に追加し、AddSpecialItem でプレイヤーに渡してください。");
            add("Tworzy asset przedmiotu i (gdy nie wskazano gotowej puli) pulę skrzynki.",
                "Creates the item asset and (if no ready-made pool is given) the chest pool.",
                "アイテムのアセットと、（既存のプールを指定しない場合は）宝箱のプールを作成します。");
            add("Suma procentów: {0} (ma być 100). Zaznaczone nagrody: {1}.",
                "Sum of percentages: {0} (must be 100). Ticked rewards: {1}.",
                "割合の合計: {0}（100にしてください）。チェックした報酬: {1}。");
            add("Ustawiono {0}% dla rzadkości „{1}”, ale nie zaznaczono żadnej nagrody tej rzadkości.",
                "{0}% is set for the “{1}” rarity, but no reward of that rarity is ticked.",
                "レア度「{1}」に{0}%が設定されていますが、そのレア度の報酬がチェックされていません。");
            add("Klucze eventowe",
                "Event keys",
                "イベントキー");
            add("Klucze eventowe gra pobiera z Twojego serwera: prosty plik JSON pod adresem https. Klucz odblokowuje baner, który ma jego ID w polu „Wymaga klucza eventowego” (zakładka Banery), i działa do daty wygaśnięcia. Klucze nie są zużywane. Gracz niczego nie wysyła na serwer.",
                "The game downloads event keys from your server: a simple JSON file at an https address. A key unlocks the banner that has its ID in the “Requires event key” field (Banners tab) and works until its expiry date. Keys are not consumed. The player sends nothing to the server.",
                "ゲームはあなたのサーバーからイベントキーを取得します。https アドレスにある単純な JSON ファイルです。キーは、バナーの「イベントキーが必要」欄（バナータブ）に同じIDを持つバナーを解放し、有効期限まで使えます。キーは消費されません。プレイヤーがサーバーに送信するものはありません。");
            add("W otwartej scenie nie ma Systemów statuy (PlayerStateHolder). Dodaj je w sekcji „Dodaj do gry”, a potem wpisz tu adres.",
                "The open scene has no Statue systems (PlayerStateHolder). Add them in the “Add to game” section, then enter the address here.",
                "開いているシーンに像のシステム（PlayerStateHolder）がありません。「ゲームに追加」セクションで追加してから、ここにアドレスを入力してください。");
            add("Adres pliku z kluczami",
                "Key file address",
                "キーファイルのアドレス");
            add("Adres https do pliku JSON z kluczami. Puste = gra nie łączy się z siecią.",
                "The https address of the JSON file with keys. Empty = the game does not use the network.",
                "キーを含む JSON ファイルの https アドレスです。空欄 = ゲームはネットワークに接続しません。");
            add("Sprawdź adres",
                "Check address",
                "アドレスを確認");
            add("Sprawdzam adres…",
                "Checking the address…",
                "アドレスを確認しています…");
            add("Wysyła jedno żądanie GET pod ten adres i sprawdza, czy plik ma poprawny format.",
                "Sends one GET request to this address and checks that the file has a valid format.",
                "このアドレスにGETリクエストを1回送り、ファイルの形式が正しいか確認します。");
            add("Przykład pliku na serwerze",
                "Example file on the server",
                "サーバー上のファイルの例");
            add("Skopiuj przykład",
                "Copy example",
                "例をコピー");
            add("Skopiowano przykładowy plik JSON do schowka.",
                "The example JSON file was copied to the clipboard.",
                "サンプルの JSON ファイルをクリップボードにコピーしました。");
            add("Pospolita",
                "Common",
                "コモン");
            add("Niepospolita",
                "Uncommon",
                "アンコモン");
            add("Rzadka",
                "Rare",
                "レア");
            add("Legendarna",
                "Legendary",
                "レジェンダリー");
            add("Adres serwera jest pusty.",
                "The server address is empty.",
                "サーバーのアドレスが空です。");
            add("To nie jest poprawny adres internetowy.",
                "This is not a valid web address.",
                "有効なWebアドレスではありません。");
            add("Adres musi zaczynać się od https:// (http działa tylko dla localhost i 127.0.0.1).",
                "The address must start with https:// (http works only for localhost and 127.0.0.1).",
                "アドレスは https:// で始める必要があります（http は localhost と 127.0.0.1 のみ）。");
            add("Procenty muszą się sumować do 100.",
                "Percentages must add up to 100.",
                "割合の合計は100にしてください。");
            add("Ustawiono procent dla rzadkości, w której skrzynka nie ma żadnej nagrody.",
                "A percentage is set for a rarity in which the chest has no reward.",
                "宝箱に報酬がないレア度に割合が設定されています。");
            add("Procent musi być liczbą od 0 do 100.",
                "A percentage must be a number from 0 to 100.",
                "割合は0から100の数値にしてください。");
            add("Podaj procenty i liczby nagród dla czterech rzadkości.",
                "Provide percentages and reward counts for the four rarities.",
                "4つのレア度の割合と報酬数を指定してください。");
            add("Za dużo nagród, żeby dokładnie odwzorować te procenty. Zmniejsz liczbę nagród albo zaokrągl procenty.",
                "Too many rewards to represent these percentages exactly. Reduce the number of rewards or round the percentages.",
                "報酬が多すぎて、この割合を正確に表せません。報酬の数を減らすか、割合を丸めてください。");
            add("Przedmioty",
                "Items",
                "アイテム");
            add("Jest w scenie",
                "In the scene",
                "シーンに追加済み");
            add("Dodaj do sceny",
                "Add to scene",
                "シーンに追加");
            add("Dodano przedmiot „{0}” do listy przedmiotów w scenie.",
                "Item “{0}” was added to the scene's item list.",
                "アイテム「{0}」をシーンのアイテム一覧に追加しました。");
            add("Wpisuje przedmiot na listę przedmiotów w PlayerStateHolder, żeby gra go znała.",
                "Adds the item to the PlayerStateHolder item list so the game knows it.",
                "ゲームが認識できるよう、PlayerStateHolderのアイテム一覧にアイテムを追加します。");
            add("Utworzono przedmiot „{0}” (ID: {1}) i dodano go do listy przedmiotów w scenie. Daj go graczowi przez AddSpecialItem(\"{1}\", 1). W ekwipunku w grze znajdziesz go w kieszeni „Przedmioty kluczowe”.",
                "Created item “{0}” (ID: {1}) and added it to the scene's item list. Give it to the player with AddSpecialItem(\"{1}\", 1). In the game inventory it appears in the “Key items” pocket.",
                "アイテム「{0}」（ID: {1}）を作成し、シーンのアイテム一覧に追加しました。AddSpecialItem(\"{1}\", 1) でプレイヤーに渡します。ゲーム内のインベントリでは「キーアイテム」ポケットに表示されます。");
            add("Utworzono przedmiot „{0}” (ID: {1}). W otwartej scenie nie ma Systemów statuy, więc po ich wstawieniu użyj przycisku „Dodaj do sceny” przy przedmiocie.",
                "Created item “{0}” (ID: {1}). The open scene has no statue systems, so after adding them use the “Add to scene” button next to the item.",
                "アイテム「{0}」（ID: {1}）を作成しました。開いているシーンに彫像システムがないため、追加後にアイテム横の「シーンに追加」ボタンを使ってください。");
            add("Złoty klucz i inne przedmioty, które otwierają skrzynkę z własną pulą i procentami rzadkości. Tu je tworzysz i znajdziesz.",
                "A golden key and other items that open a chest with its own pool and rarity percentages. Create and find them here.",
                "専用のプールとレア度の割合を持つ宝箱を開く、金の鍵などのアイテム。ここで作成・確認できます。");
            add("Jak to działa: 1. Utwórz przedmiot poniżej. 2. Dodatek sam wpisze go na listę w scenie. 3. W grze dajesz go graczowi przez AddSpecialItem(ID, ilość). 4. Gracz używa go w oknie statuy: Ekwipunek, kieszeń „Przedmioty kluczowe”, przycisk „Użyj”.",
                "How it works: 1. Create an item below. 2. The add-on puts it on the scene's list. 3. In the game you give it to the player with AddSpecialItem(ID, amount). 4. The player uses it in the statue window: Inventory, “Key items” pocket, “Use” button.",
                "仕組み：1. 下でアイテムを作成します。2. アドオンがシーンの一覧に自動で追加します。3. ゲームでは AddSpecialItem(ID, 数量) でプレイヤーに渡します。4. プレイヤーは彫像ウィンドウの「インベントリ」→「キーアイテム」ポケット→「使う」で使用します。");
            add("Nie udało się zbudować tej zakładki: {0}. Szczegóły są w Console.",
                "Could not build this tab: {0}. See the Console for details.",
                "このタブを構築できませんでした：{0}。詳細はConsoleを確認してください。");
            add("Zaznacz nagrody w skrzynce i wpisz, ile procent ma wypaść z każdej rzadkości (razem 100). Dodatek sam utworzy pulę skrzynki i przeliczy procenty na wagi, nic nie kodujesz.",
                "Tick the rewards in the chest and enter what percentage should drop from each rarity (100 in total). The add-on creates the chest pool and converts the percentages to weights for you, no coding needed.",
                "宝箱の報酬にチェックを入れ、各レア度から出る割合（合計100）を入力してください。アドオンが宝箱のプールを作成し、割合を重みに変換します。コーディングは不要です。");
            add("Ile nagród z jednej skrzynki",
                "Rewards per chest",
                "宝箱1つあたりの報酬数");
            add("Tyle razy losujemy z puli skrzynki po jednym użyciu przedmiotu (1-100).",
                "How many times we draw from the chest pool per use of the item (1-100).",
                "アイテムを1回使うたびに、宝箱のプールから抽選する回数（1〜100）。");
            add("Dodaj wszystkie przedmioty do wszystkich scen",
                "Add all items to all scenes",
                "すべてのアイテムをすべてのシーンに追加");
            add("Dodaj przedmioty do scen",
                "Add items to scenes",
                "アイテムをシーンに追加");
            add("Dodatek otworzy po kolei każdą scenę z Systemami statuy, dopisze do niej wszystkie przedmioty specjalne i zapisze scenę. Kontynuować?",
                "The add-on will open each scene with statue systems in turn, add all special items to it and save the scene. Continue?",
                "アドオンは彫像システムのある各シーンを順に開き、すべての特別アイテムを追加してシーンを保存します。続行しますか？");
            add("Tak","Yes","はい");
            add("Dodano przedmioty do Systemów statuy w scenach: {0}.",
                "Items were added to the statue systems in scenes: {0}.",
                "彫像システムにアイテムを追加したシーン数：{0}。");
            add("Dzięki temu przycisk „+1 przedmiot (test)” i ekwipunek działają też w scenie demo.",
                "This makes the “+1 item (test)” button and the inventory work in the demo scene too.",
                "これにより、「+1アイテム（テスト）」ボタンとインベントリがデモシーンでも動作します。");
            add("Edytuj: {0}","Edit: {0}","編集：{0}");
        }
    }
}
