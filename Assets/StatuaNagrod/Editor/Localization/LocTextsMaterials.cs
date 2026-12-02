using System;

namespace StatuaNagrod.EditorTools
{
    // Tłumaczenia: kontrola materiałów, kontrola zgodności projektu, menu pomocnicze, scena demo i dane przykładowe. Klucz = polski tekst.
    internal static class LocTextsMaterials
    {
        internal static void Fill(Action<string, string, string> add)
        {
            add("Nie znalazłam żadnej statuy z niepustą pulą.\n\nNajpierw użyj menu Tools → Statua Nagród → Utwórz przykładowe dane.",
                "I couldn't find any statue with a non-empty pool.\n\nFirst use the menu Tools → Statua Nagród → Utwórz przykładowe dane (Create sample data).",
                "空でないプールを持つ像が見つかりませんでした。\n\nまずメニュー Tools → Statua Nagród → Utwórz przykładowe dane（サンプルデータを作成）を使ってください。");
            add("OK",
                "OK",
                "OK");
            add("Scena demo już istnieje:\n{0}\n\nNadpisać ją nową? Zmiany wprowadzone ręcznie w tej scenie zostaną utracone.",
                "The demo scene already exists:\n{0}\n\nOverwrite it with a new one? Changes made by hand in this scene will be lost.",
                "デモシーンはすでに存在します:\n{0}\n\n新しいもので上書きしますか？このシーンに手動で加えた変更は失われます。");
            add("Nadpisz",
                "Overwrite",
                "上書き");
            add("Anuluj",
                "Cancel",
                "キャンセル");
            add("Statua Nagród: scena demo gotowa: {0}\nStatua po prawej: {1}",
                "Statua Nagród: demo scene ready: {0}\nStatue on the right: {1}",
                "Statua Nagród: デモシーンが完成しました: {0}\n右の像: {1}");
            add("\nStatua po lewej: {0}",
                "\nStatue on the left: {0}",
                "\n左の像: {0}");
            add("\nStatua w głębi (przyjmuje materiały): {0}",
                "\nStatue at the back (accepts materials): {0}",
                "\n奥の像（素材を受け付けます）: {0}");
            add("\nNaciśnij Play, idź WASD do statuy i naciśnij E.",
                "\nPress Play, walk to the statue with WASD and press E.",
                "\n再生を押し、WASDで像まで歩いてEキーを押してください。");
            add("Statua Nagród: komponent {0} nie ma pola „{1}”.",
                "Statua Nagród: component {0} has no field \"{1}\".",
                "Statua Nagród: コンポーネント {0} にフィールド「{1}」がありません。");
            add("brak ID. Wpisz stałe ID w zakładce „Materiały”, np. material_luska_smoka.",
                "no ID. Enter a permanent ID in the \"Materials\" tab, e.g. material_dragon_scale.",
                "IDがありません。「素材」タブで固定IDを入力してください（例: material_dragon_scale）。");
            add("drop {0} ma pusty slot na liście „Tylko razem z”. Wybierz materiał albo usuń slot.",
                "drop {0} has an empty slot in the \"Only together with\" list. Pick a material or remove the slot.",
                "ドロップ {0} の「同時に必要」リストに空のスロットがあります。素材を選ぶか、スロットを削除してください。");
            add("drop {0} nie ma przypisanej nagrody. Wybierz nagrodę albo usuń drop.",
                "drop {0} has no reward assigned. Pick a reward or remove the drop.",
                "ドロップ {0} に報酬が割り当てられていません。報酬を選ぶか、ドロップを削除してください。");
            add("drop {0} ({1}) ma ilość {2}. Ilość musi wynosić co najmniej 1.",
                "drop {0} ({1}) has amount {2}. The amount must be at least 1.",
                "ドロップ {0}（{1}）の数量は {2} です。数量は1以上にしてください。");
            add("żaden drop nie ma siły większej od 0, więc nic nie może z niego wypaść. Dodaj drop i ustaw suwak.",
                "no drop has a weight above 0, so nothing can come out of it. Add a drop and set the slider.",
                "重みが0より大きいドロップがないため、何も出ません。ドロップを追加してスライダーを設定してください。");
            add("to samo ID ma też materiał {0}. ID materiału musi być unikalne, bo po nim zapisuje się kieszeń gracza.",
                "the same ID is also used by material {0}. A material ID must be unique, because the player pocket is saved by it.",
                "同じIDが素材 {0} にも使われています。プレイヤーのポケットはIDで保存されるため、素材IDは一意にしてください。");
            add("(bez materiałów)",
                "(no materials)",
                "（素材なし）");
            add("kombinacja musi mieć co najmniej 2 materiały (ma {0}). Dla jednego materiału wystarczy jego własna tabela.",
                "a combination needs at least 2 materials (it has {0}). A single material only needs its own table.",
                "組み合わせには素材が2つ以上必要です（現在 {0}）。素材が1つなら専用テーブルで足ります。");
            add("jeden ze slotów materiału jest pusty.",
                "one of the material slots is empty.",
                "素材スロットの1つが空です。");
            add("ten sam materiał jest wpisany dwa razy.",
                "the same material is entered twice.",
                "同じ素材が2回入力されています。");
            add("statua nie przyjmuje materiału {0}. Dodaj go do materiałów statuy albo usuń kombinację.",
                "the statue does not accept material {0}. Add it to the statue's materials or remove the combination.",
                "像は素材 {0} を受け付けません。像の素材に追加するか、組み合わせを削除してください。");
            add("suma sił dropów wynosi 0, więc ta kombinacja nic by nie wylosowała. Ustaw suwaki.",
                "the sum of drop weights is 0, so this combination would draw nothing. Set the sliders.",
                "ドロップの重みの合計が0なので、この組み合わせでは何も抽選されません。スライダーを設定してください。");
            add("statua nie przyjmuje materiału {0}",
                "the statue does not accept material {0}",
                "像は素材 {0} を受け付けません");
            add("drop wymaga {0} rodzajów naraz, a statua pozwala włożyć najwyżej {1}",
                "the drop requires {0} kinds at once, but the statue allows at most {1}",
                "ドロップは {0} 種類を同時に必要としますが、像に入れられるのは最大 {1} 種類です");
            add("statua przyjmuje tylko jeden rodzaj materiału, więc nie da się nic zmieszać",
                "the statue accepts only one kind of material, so nothing can be mixed",
                "像は素材を1種類しか受け付けないため、何も混ぜられません");
            add("drop {0} nigdy nie wypadnie na statui „{1}”: {2}.",
                "drop {0} will never drop on statue \"{1}\": {2}.",
                "ドロップ {0} は像「{1}」では出ません: {2}。");
            add("Materiał „{0}” (ID: {1}): {2}",
                "Material \"{0}\" (ID: {1}): {2}",
                "素材「{0}」（ID: {1}）: {2}");
            add("Statua „{0}”, kombinacja „{1}”: {2}",
                "Statue \"{0}\", combination \"{1}\": {2}",
                "像「{0}」、組み合わせ「{1}」: {2}");
            add("Statua Nagród: projekt ma wszystko, czego potrzeba (Input System, uGUI, ustawienie wejścia, wersja edytora).",
                "Statua Nagród: the project has everything it needs (Input System, uGUI, input setting, editor version).",
                "Statua Nagród: プロジェクトに必要なものはすべて揃っています（Input System、uGUI、入力設定、エディタのバージョン）。");
            add("Zgodność projektu",
                "Project compatibility",
                "プロジェクトの互換性");
            add("Wszystko wygląda dobrze: pakiety, ustawienie wejścia i wersja edytora są w porządku.",
                "Everything looks good: the packages, the input setting and the editor version are fine.",
                "問題ありません。パッケージ、入力設定、エディタのバージョンはすべて正常です。");
            add("BŁĄD: ",
                "ERROR: ",
                "エラー: ");
            add("Uwaga: ",
                "Warning: ",
                "注意: ");
            add("Statua Nagród: {0}",
                "Statua Nagród: {0}",
                "Statua Nagród: {0}");
            add("Zgodność projektu: {0} do poprawienia",
                "Project compatibility: {0} to fix",
                "プロジェクトの互換性: 修正が必要な項目 {0} 件");
            add("Eksport paczki",
                "Package export",
                "パッケージのエクスポート");
            add("Nie znaleziono folderu {0}.",
                "Folder {0} was not found.",
                "フォルダ {0} が見つかりません。");
            add("Co dołączyć do paczki?\n\n• Kod i narzędzia: tylko {0}.\n• Kod + dane: także {1} (Twoje nagrody, pule, statuy, materiały, pory).",
                "What should go into the package?\n\n• Code and tools: only {0}.\n• Code + data: also {1} (your rewards, pools, statues, materials, seasons).",
                "パッケージに何を含めますか？\n\n• コードとツール: {0} のみ。\n• コード + データ: {1} も含む（報酬、プール、像、素材、季節）。");
            add("Kod i narzędzia",
                "Code and tools",
                "コードとツール");
            add("Kod + dane",
                "Code + data",
                "コード + データ");
            add("Zapisz paczkę",
                "Save package",
                "パッケージを保存");
            add("Statua Nagród: eksport paczki nie powiódł się: {0}",
                "Statua Nagród: package export failed: {0}",
                "Statua Nagród: パッケージのエクスポートに失敗しました: {0}");
            add("Statua Nagród: paczka zapisana: {0}",
                "Statua Nagród: package saved: {0}",
                "Statua Nagród: パッケージを保存しました: {0}");
            add("Brakuje pakietu Input System. Dodaj go: Window → Package Manager → Unity Registry → Input System. Okno statuy i klawisz interakcji go używają.",
                "The Input System package is missing. Add it: Window → Package Manager → Unity Registry → Input System. The statue window and the interaction key use it.",
                "Input System パッケージがありません。追加してください: Window → Package Manager → Unity Registry → Input System。像のウィンドウとインタラクションキーがこれを使用します。");
            add("Brakuje pakietu Unity UI (uGUI). Dodaj go: Window → Package Manager → Unity Registry → Unity UI. Okno gracza jest zbudowane z uGUI.",
                "The Unity UI (uGUI) package is missing. Add it: Window → Package Manager → Unity Registry → Unity UI. The player window is built with uGUI.",
                "Unity UI（uGUI）パッケージがありません。追加してください: Window → Package Manager → Unity Registry → Unity UI。プレイヤー用ウィンドウは uGUI で作られています。");
            add("Active Input Handling jest ustawione na stary Input Manager, więc klawisz interakcji (E) i klikanie w oknie nie zadziałają. Zmień: Edit → Project Settings → Player → Other Settings → Active Input Handling → Input System Package (New) albo Both. Unity zrestartuje edytor.",
                "Active Input Handling is set to the old Input Manager, so the interaction key (E) and clicking in the window will not work. Change it: Edit → Project Settings → Player → Other Settings → Active Input Handling → Input System Package (New) or Both. Unity will restart the editor.",
                "Active Input Handling が旧 Input Manager に設定されているため、インタラクションキー（E）とウィンドウ内のクリックは動作しません。変更してください: Edit → Project Settings → Player → Other Settings → Active Input Handling → Input System Package (New) または Both。Unity がエディタを再起動します。");
            add("Statua Nagród była sprawdzana tylko na Unity 6 (6000.x), a ten projekt ma wersję {0}.x. W starszej wersji kod może się nie skompilować.",
                "Statua Nagród has only been tested on Unity 6 (6000.x), and this project uses version {0}.x. In an older version the code may not compile.",
                "Statua Nagród は Unity 6（6000.x）でのみ動作確認されており、このプロジェクトのバージョンは {0}.x です。古いバージョンではコードがコンパイルできない可能性があります。");
            add("Statua Nagród: losowanie nie doszło do skutku.\n{0}",
                "Statua Nagród: the pull did not succeed.\n{0}",
                "Statua Nagród: 抽選に失敗しました。\n{0}");
            add("Statua Nagród: {0} prób na statui „{1}” (pula: {2}). Koszt: {3} żetonów, zostało {4} z 100 testowych.",
                "Statua Nagród: {0} pulls on statue \"{1}\" (pool: {2}). Cost: {3} tokens, {4} of 100 test tokens left.",
                "Statua Nagród: 像「{1}」で {0} 回抽選しました（プール: {2}）。コスト: {3} トークン、テスト用100トークンのうち残り {4}。");
            add("  [GWARANCJA]",
                "  [GUARANTEE]",
                "  [天井]");
            add("Prefab efektu nagrody",
                "Reward effect prefab",
                "報酬エフェクトのプレハブ");
            add("Prefab już istnieje ({0}). Zaznaczyłem go w oknie Project. Nie nadpisuję go, żeby nie stracić Twoich zmian.",
                "The prefab already exists ({0}). I selected it in the Project window. I am not overwriting it, so you do not lose your changes.",
                "プレハブはすでに存在します（{0}）。Project ウィンドウで選択しました。変更が失われないよう、上書きはしません。");
            add("Statua Nagród: nie udało się zapisać prefabu {0}.",
                "Statua Nagród: could not save the prefab {0}.",
                "Statua Nagród: プレハブ {0} を保存できませんでした。");
            add("Statua Nagród: utworzono prefab efektu nagrody: {0}. Przypisz go w polu „Fly Effect Prefab” komponentu StatueInteractable. Sprite'y w prefabie są puste, więc w grze zobaczysz kółko w kolorze rzadkości albo ikonę nagrody. Wstaw własne sprite'y w obiektach Icon i Glow, jeśli chcesz inny wygląd.",
                "Statua Nagród: created the reward effect prefab: {0}. Assign it in the \"Fly Effect Prefab\" field of the StatueInteractable component. The sprites in the prefab are empty, so in the game you will see a circle in the rarity colour or the reward icon. Put your own sprites into the Icon and Glow objects if you want a different look.",
                "Statua Nagród: 報酬エフェクトのプレハブを作成しました: {0}。StatueInteractable コンポーネントの「Fly Effect Prefab」フィールドに割り当ててください。プレハブのスプライトは空なので、ゲームではレアリティ色の円または報酬アイコンが表示されます。見た目を変えたい場合は、Icon と Glow オブジェクトに独自のスプライトを設定してください。");
            add("Statua Nagród: przykładowe dane gotowe w {0}\n{1}",
                "Statua Nagród: sample data ready in {0}\n{1}",
                "Statua Nagród: サンプルデータが {0} に作成されました\n{1}");
            add("pominięto (już istnieje): {0}",
                "skipped (already exists): {0}",
                "スキップ（すでに存在）: {0}");
            add("utworzono: {0}",
                "created: {0}",
                "作成: {0}");
            add("Zapis gracza",
                "Player save",
                "プレイヤーのセーブ");
            add("Nie ma zapisu do skasowania:\n{0}",
                "There is no save to delete:\n{0}",
                "削除するセーブがありません:\n{0}");
            add("Usunąć zapis gracza?",
                "Delete the player save?",
                "プレイヤーのセーブを削除しますか？");
            add("Zostanie skasowany plik zapisu i jego kopia zapasowa:\n{0}\n\nTego nie da się cofnąć.",
                "The save file and its backup will be deleted:\n{0}\n\nThis cannot be undone.",
                "セーブファイルとそのバックアップが削除されます:\n{0}\n\nこの操作は元に戻せません。");
            add("Statua Nagród – Studio: nie znaleziono pliku {0}.uss, więc okno wyświetli się bez własnego stylu.",
                "Statua Nagród – Studio: file {0}.uss was not found, so the window will appear without its own style.",
                "Statua Nagród – Studio: ファイル {0}.uss が見つからないため、ウィンドウは独自スタイルなしで表示されます。");
            add("{0}   (ID: {1})",
                "{0}   (ID: {1})",
                "{0}   (ID: {1})");
            add("Statua Nagród: pominięto drop „{0}” w ręcznej kombinacji: w projekcie nie ma nagrody o ID „{1}”.",
                "Statua Nagród: skipped drop \"{0}\" in the manual combination: the project has no reward with ID \"{1}\".",
                "Statua Nagród: 手動の組み合わせのドロップ「{0}」をスキップしました。プロジェクトにID「{1}」の報酬がありません。");
            add("Statua Nagród: utworzono materiał {0} (ID: material_nowy_{1}). Zmień ID, nazwę i potwora w sekcji „Wybrany materiał”.",
                "Statua Nagród: created material {0} (ID: material_nowy_{1}). Change the ID, name and monster in the \"Selected material\" section.",
                "Statua Nagród: 素材 {0}（ID: material_nowy_{1}）を作成しました。「選択中の素材」セクションでID、名前、モンスターを変更してください。");
        }
    }
}
