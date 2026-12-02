using System;

namespace StatuaNagrod.EditorTools
{
    // Tłumaczenia: zakładka „Grafiki” w Studio (własne obrazki, ramki rzadkości) i pole obrazka banera. Klucz = polski tekst.
    internal static class LocTextsArt
    {
        internal static void Fill(Action<string, string, string> add)
        {
            add("Grafiki",
                "Graphics",
                "グラフィック");
            add("Obrazek banera",
                "Banner image",
                "バナー画像");
            add("Własny obrazek banera w pasku banera i w panelu wymiany. Puste = sam tekst. Więcej grafik ustawisz w zakładce Grafiki.",
                "Your own banner image, shown in the banner strip and in the exchange panel. Empty = text only. You can set more graphics in the Graphics tab.",
                "バナーバーと交換パネルに表示される独自のバナー画像です。空欄ならテキストのみです。その他のグラフィックは「グラフィック」タブで設定できます。");
            add("Tu przypisujesz własne obrazki: portret i tło statuy, obrazki banerów oraz ikony pór roku, pul, nagród i materiałów. Przeciągnij sprite z okna Project na pole albo kliknij kółko po prawej stronie pola. Wszystkie pola są opcjonalne, puste zostawia dotychczasowy wygląd. W Inspektorze grafiki ustaw Texture Type na Sprite (2D and UI).",
                "Here you assign your own images: the statue portrait and background, banner images, and icons for seasons, pools, rewards and materials. Drag a sprite from the Project window onto a field, or click the circle on the right side of the field. All fields are optional; an empty field keeps the current look. In the image's Inspector, set Texture Type to Sprite (2D and UI).",
                "ここでは独自の画像を割り当てます。像の肖像と背景、バナー画像、季節・プール・報酬・素材のアイコンです。Projectウィンドウからスプライトをフィールドへドラッグするか、フィールド右側の丸をクリックしてください。すべてのフィールドは任意で、空欄なら従来の見た目のままです。画像のInspectorでTexture TypeをSprite (2D and UI)に設定してください。");
            add("Ta statua nie ma banerów. Dodaj baner w zakładce Bannery (przycisk „Dodaj nowy baner”), a jego obrazek ustawisz tu albo w kreatorze.",
                "This statue has no banners. Add one in the Banners tab (the “Add new banner” button); you can set its image here or in the creator.",
                "この像にはバナーがありません。バナータブの「新しいバナーを追加」ボタンで追加すると、画像はここまたは作成画面で設定できます。");
            add("W projekcie nie ma katalogu pór roku (Create → Statua Nagród → Katalog pór roku), więc nie ma czego tu ustawiać.",
                "The project has no season catalog (Create → Statua Nagród → Katalog pór roku), so there is nothing to set here.",
                "プロジェクトに季節カタログ（Create → Statua Nagród → Katalog pór roku）がないため、ここで設定するものはありません。");
            add("Grafiki statuy",
                "Statue graphics",
                "像のグラフィック");
            add("Obrazki banerów",
                "Banner images",
                "バナー画像");
            add("Ikony pór roku",
                "Season icons",
                "季節のアイコン");
            add("Ikony pul",
                "Pool icons",
                "プールのアイコン");
            add("Ikony nagród",
                "Reward icons",
                "報酬のアイコン");
            add("Ikony materiałów",
                "Material icons",
                "素材のアイコン");
            add("Ustawione: {0} z {1}",
                "Set: {0} of {1}",
                "設定済み: {0} / {1}");
            add("Ramki rzadkości",
                "Rarity frames",
                "レアリティの枠");
            add("Zestaw ramek rysuje własną ramkę wokół nagrody w efekcie losowania, osobną dla każdej rzadkości. Najlepiej użyć grafik z przezroczystym środkiem. Zestaw trzeba przypisać do okna statuy w scenie (przycisk poniżej).",
                "A frame set draws your own frame around the reward in the draw effect, a separate one for each rarity. It works best with images that have a transparent centre. The set has to be assigned to the statue window in the scene (button below).",
                "枠セットは、抽選演出で報酬の周りに独自の枠を描きます。レアリティごとに別の枠を設定できます。中央が透明な画像が最適です。セットはシーン内の像ウィンドウに割り当てる必要があります（下のボタン）。");
            add("W projekcie nie ma jeszcze zestawu ramek. Utwórz go przyciskiem poniżej.",
                "The project has no frame set yet. Create one with the button below.",
                "プロジェクトにはまだ枠セットがありません。下のボタンで作成してください。");
            add("Utwórz zestaw ramek",
                "Create frame set",
                "枠セットを作成");
            add("Tworzy nowy asset z ramkami rzadkości w wybranym miejscu projektu.",
                "Creates a new rarity frame asset at the chosen place in the project.",
                "プロジェクト内の選択した場所に、レアリティ枠の新しいアセットを作成します。");
            add("Ramka nagrody tej rzadkości. Puste = ta rzadkość zostaje z kolorowym tłem.",
                "Reward frame for this rarity. Empty = this rarity keeps the coloured background.",
                "このレアリティの報酬枠です。空欄ならこのレアリティは色付きの背景のままです。");
            add("Barw ramkę kolorem rzadkości",
                "Tint the frame with the rarity colour",
                "枠にレアリティの色を付ける");
            add("Włączone: ramka dostaje kolor rzadkości. Wyłącz, jeśli ramki mają już własne kolory.",
                "On: the frame gets the rarity colour. Turn it off if the frames already have their own colours.",
                "オン: 枠にレアリティの色が付きます。枠にすでに独自の色がある場合はオフにしてください。");
            add("Użyj w oknie statuy w scenie",
                "Use in the statue window in the scene",
                "シーンの像ウィンドウで使う");
            add("Wpisuje ten zestaw w pole Rarity Frames komponentu StatueWindow w otwartej scenie.",
                "Puts this set into the Rarity Frames field of the StatueWindow component in the open scene.",
                "このセットを、開いているシーンのStatueWindowコンポーネントのRarity Framesフィールドに設定します。");
            add("W otwartej scenie nie ma okna statuy (komponentu StatueWindow).",
                "The open scene has no statue window (StatueWindow component).",
                "開いているシーンに像ウィンドウ（StatueWindowコンポーネント）がありません。");
            add("brak zestawu",
                "no set",
                "セットなし");
            add("Zestaw ramek w oknie statuy w scenie: {0}",
                "Frame set in the statue window in the scene: {0}",
                "シーンの像ウィンドウの枠セット: {0}");
            add("W otwartej scenie nie ma okna statuy (komponentu StatueWindow). Otwórz scenę z oknem i spróbuj jeszcze raz.",
                "The open scene has no statue window (StatueWindow component). Open a scene with the window and try again.",
                "開いているシーンに像ウィンドウ（StatueWindowコンポーネント）がありません。ウィンドウのあるシーンを開いてもう一度お試しください。");
            add("Zestaw „{0}” przypisano do okien statuy w scenie: {1}. Zapisz scenę (Ctrl+S).",
                "Set \"{0}\" was assigned to the statue windows in the scene: {1}. Save the scene (Ctrl+S).",
                "セット「{0}」をシーン内の像ウィンドウ{1}個に割り当てました。シーンを保存してください（Ctrl+S）。");
            add("Nowy zestaw ramek",
                "New frame set",
                "新しい枠セット");
            add("Wybierz, gdzie zapisać zestaw ramek rzadkości.",
                "Choose where to save the rarity frame set.",
                "レアリティ枠セットの保存先を選択してください。");
            add("Portret statuy",
                "Statue portrait",
                "像の肖像");
            add("Mały portret obok tytułu okna statuy. Puste = portret z ikony puli albo brak.",
                "A small portrait next to the statue window title. Empty = the pool icon is used as the portrait, or none.",
                "像ウィンドウのタイトル横に表示される小さな肖像です。空欄ならプールのアイコンを使い、なければ表示しません。");
            add("Tło okna statuy",
                "Statue window background",
                "像ウィンドウの背景");
            add("Tło całego okna tej statuy. Puste = wspólne tło z komponentu okna (Panel Sprite).",
                "Background of this statue's whole window. Empty = the shared background from the window component (Panel Sprite).",
                "この像のウィンドウ全体の背景です。空欄ならウィンドウコンポーネントの共通背景（Panel Sprite）を使います。");
            add("Obrazek banera w pasku banera i w panelu wymiany. Puste = sam tekst.",
                "Banner image in the banner strip and in the exchange panel. Empty = text only.",
                "バナーバーと交換パネルに表示されるバナー画像です。空欄ならテキストのみです。");
            add("Ikona puli. Okno statuy użyje jej jako portretu, gdy statua nie ma własnego.",
                "Pool icon. The statue window uses it as the portrait when the statue has none of its own.",
                "プールのアイコンです。像に独自の肖像がない場合、像ウィンドウが肖像として使います。");
            add("Ikona nagrody w oknie losowania i w efekcie lotu nagrody. Puste = sam kolor rzadkości.",
                "Reward icon in the draw window and in the reward fly effect. Empty = just the rarity colour.",
                "抽選ウィンドウと報酬の飛行演出に表示される報酬アイコンです。空欄ならレアリティの色のみです。");
            add("Ikona materiału dla Twojej gry (np. ekwipunku). Okno statuy jeszcze jej nie rysuje.",
                "Material icon for your game (e.g. the inventory). The statue window does not draw it yet.",
                "ゲーム（インベントリなど）用の素材アイコンです。像ウィンドウはまだ描画しません。");
            add("Ikona pory roku obok jej nazwy w oknie statuy i w HUD. Puste = sam tekst.",
                "Season icon next to its name in the statue window and in the HUD. Empty = text only.",
                "像ウィンドウとHUDで季節名の横に表示されるアイコンです。空欄ならテキストのみです。");
        }
    }
}
