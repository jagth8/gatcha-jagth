using System;

namespace StatuaNagrod.EditorTools
{
    // Tłumaczenia zakładki „Bannery” i dopisku w Symulatorze. Klucz = polski tekst.
    internal static class LocTextsStudioBanners
    {
        internal static void Fill(Action<string, string, string> add)
        {
            add("Bannery",
                "Banners",
                "バナー");
            add("Baner",
                "Banner",
                "バナー");
            add("Baner to oferta statuy z wyróżnionymi nagrodami (jak „pickup” w grach gacha). Gra wybiera aktywny baner przez SetActiveBanner(id). Tu go ustawiasz i sprawdzasz, ile losowań potrzeba do wyróżnionej nagrody. Kalkulator nie uwzględnia banerów, więc do banerów używaj tej zakładki i Symulatora.",
                "A banner is a statue offer with featured rewards (like a “pickup” in gacha games). The game picks the active banner with SetActiveBanner(id). Here you set it up and check how many pulls the featured reward takes. The Calculator ignores banners, so use this tab and the Simulator for banners.",
                "バナーは、ピックアップ報酬を持つ像のオファーです（ガチャゲームの「ピックアップ」のようなもの）。ゲームは SetActiveBanner(id) で有効なバナーを選びます。ここで設定し、ピックアップ報酬まで何回かかるかを確認できます。計算機はバナーに対応していないため、バナーにはこのタブとシミュレーターを使ってください。");
            add("Ta statua nie ma jeszcze banerów. Kliknij „Dodaj nowy baner”, żeby utworzyć pierwszy.",
                "This statue has no banners yet. Click “Add new banner” to create the first one.",
                "この像にはまだバナーがありません。「新しいバナーを追加」をクリックして最初のバナーを作成してください。");
            add("Ustawienia banera",
                "Banner settings",
                "バナー設定");
            add("ID banera",
                "Banner ID",
                "バナーID");
            add("Stałe ID banera. Trafia do zapisu gry, więc po starcie gry go nie zmieniaj.",
                "Permanent banner ID. It goes into the game save, so do not change it after the game has launched.",
                "バナーの固定ID。セーブデータに保存されるため、ゲーム公開後は変更しないでください。");
            add("Pula banera",
                "Banner pool",
                "バナーのプール");
            add("Pula tego banera. Puste = zwykła pula statuy dla aktualnej pory.",
                "This banner's pool. Empty = the statue's normal pool for the current season.",
                "このバナーのプール。空欄 = 現在の季節の像の通常プール。");
            add("Wyróżnione nagrody",
                "Featured rewards",
                "ピックアップ報酬");
            add("Muszą być w puli banera (albo w puli statuy, gdy pole puli jest puste).",
                "They must be in the banner pool (or in the statue pool when the pool field is empty).",
                "バナーのプール（プール欄が空の場合は像のプール）に含まれている必要があります。");
            add("Udział wyróżnionych (%)",
                "Featured share (%)",
                "ピックアップの割合（％）");
            add("Jaka część szansy na „rzadką lub lepszą” nagrodę przypada na wyróżnione. 0 = baner nie zmienia szans.",
                "What part of the chance of a “rare or better” reward goes to the featured ones. 0 = the banner does not change the chances.",
                "「レア以上」報酬の確率のうち、ピックアップに割り当てる割合。0 = バナーは確率を変更しません。");
            add("Najniższa rzadkość, od której nagroda liczy się do udziału wyróżnionych.",
                "The lowest rarity that counts toward the featured share.",
                "ピックアップの割合に含まれる最低レアリティ。");
            add("Gwarancja 50/50",
                "50/50 guarantee",
                "50/50保証");
            add("Jeśli ostatnia taka nagroda nie była wyróżniona, następna na pewno będzie.",
                "If the last such reward was not featured, the next one definitely will be.",
                "直前のレア以上の報酬がピックアップでなかった場合、次は必ずピックアップになります。");
            add("Punkty za próbę",
                "Points per pull",
                "1回あたりのポイント");
            add("Ile punktów banera gracz dostaje za każdą próbę losowania za żetony. 0 = baner bez punktów i bez wymiany.",
                "How many banner points the player earns for every token pull. 0 = banner without points and without exchange.",
                "トークンで引くたびにプレイヤーが得るバナーのポイント数。0 = ポイントも交換もなし。");
            add("Oferty wymiany",
                "Exchange offers",
                "交換オファー");
            add("Za co gracz może wymienić punkty (nagroda, ilość sztuk, koszt w punktach).",
                "What the player can exchange points for (reward, quantity, cost in points).",
                "ポイントで交換できるもの（報酬、個数、必要ポイント）。");
            add("Ile losowań do wyróżnionej nagrody",
                "How many pulls to the featured reward",
                "ピックアップ報酬まで何回か");
            add("Analiza losuje „aż do wyróżnionej” wiele razy tym samym kodem co gra (z gwarancją, miękką gwarancją i 50/50) i pokazuje, po ilu losowaniach dostaje ją połowa, 90 % i 99 % graczy. Nie zużywa żetonów i niczego nie zapisuje.",
                "The analysis pulls “until the featured reward” many times with the same code as the game (with guarantee, soft guarantee and 50/50) and shows after how many pulls half, 90% and 99% of players get it. It uses no tokens and saves nothing.",
                "ゲームと同じコードで「ピックアップが出るまで」を何度も引き（保証・ソフト保証・50/50を含む）、半数・90％・99％のプレイヤーが何回で入手できるかを表示します。トークンは消費せず、何も保存しません。");
            add("Limit losowań na próbę",
                "Pull limit per trial",
                "1試行あたりの上限回数");
            add("Policz",
                "Calculate",
                "計算");
            add("Analiza banera",
                "Banner analysis",
                "バナー分析");
            add("Liczę…",
                "Calculating…",
                "計算中…");
            add("Średnio losowań",
                "Average pulls",
                "平均回数");
            add("Średnia liczba losowań do wyróżnionej nagrody (tylko z prób, w których wypadła).",
                "Average number of pulls to the featured reward (only from trials where it dropped).",
                "ピックアップ報酬までの平均回数（出た試行のみ）。");
            add("W {0} z {1} prób wyróżniona nie wypadła w {2} losowaniach. Zwiększ limit losowań albo sprawdź szanse w puli.",
                "In {0} of {1} trials the featured reward did not drop within {2} pulls. Raise the pull limit or check the chances in the pool.",
                "{1}回の試行のうち{0}回で、{2}回以内にピックアップ報酬が出ませんでした。上限回数を増やすか、プールの確率を確認してください。");
            add("Jaki procent graczy ma już wyróżnioną po N losowaniach:",
                "What percent of players already have the featured reward after N pulls:",
                "N回引いた時点で、ピックアップ報酬を入手済みのプレイヤーの割合：");
            add("do {0} losowań",
                "within {0} pulls",
                "{0}回まで");
            add("losowań dla {0} %",
                "pulls for {0}%",
                "{0}％に必要な回数");
            add("Po tylu losowaniach wyróżnioną ma co najmniej {0} % graczy.",
                "After this many pulls at least {0}% of players have the featured reward.",
                "この回数を引くと、少なくとも{0}％のプレイヤーがピックアップ報酬を入手しています。");
            add("Symulator losuje z banerem „{0}” (wybranym w zakładce „Bannery”).",
                "The Simulator pulls with the banner “{0}” (chosen in the “Banners” tab).",
                "シミュレーターはバナー「{0}」（「バナー」タブで選択）で抽選します。");
        }
    }
}
