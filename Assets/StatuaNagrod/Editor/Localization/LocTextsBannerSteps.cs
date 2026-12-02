using System;

namespace StatuaNagrod.EditorTools
{
    // Tłumaczenia: czytelniejszy kreator banera (kroki i podsumowanie zwykłym językiem). Klucz = polski tekst.
    internal static class LocTextsBannerSteps
    {
        internal static void Fill(Action<string, string, string> add)
        {
            add("Baner to promocja statuy: kilka wybranych nagród wypada częściej. Zwykle wystarczą kroki 1 i 2, a ustawienia szans w kroku 3 są z góry rozsądne. Po utworzeniu zmienisz wszystko w ustawieniach banera.",
                "A banner is a promotion for the statue: a few chosen rewards drop more often. Steps 1 and 2 are usually enough, and the odds in step 3 are sensible by default. You can change everything in the banner settings afterwards.",
                "バナーは像のプロモーションで、選んだ数個の報酬が出やすくなります。通常はステップ1と2だけで十分で、ステップ3の確率は最初から適切に設定されています。作成後はバナー設定ですべて変更できます。");
            add("Krok 1. Nazwa i obrazek",
                "Step 1. Name and picture",
                "ステップ1．名前と画像");
            add("ID banera (zwykle zostaw bez zmian)",
                "Banner ID (usually leave as is)",
                "バナーID（通常は変更不要）");
            add("Krok 2. Które nagrody baner promuje?",
                "Step 2. Which rewards does the banner promote?",
                "ステップ2．バナーが推す報酬は？");
            add("Zaznacz nagrody, które mają wypadać częściej. Nagród spoza puli statuy nie musisz nigdzie dodawać, kreator zrobi to sam. Brakuje nagrody na liście? Utwórz ją niżej w „Nowa nagroda”.",
                "Tick the rewards that should drop more often. You do not need to add rewards missing from the statue's pool anywhere, the wizard does it for you. A reward is not on the list? Create it below in “New reward”.",
                "出やすくしたい報酬にチェックを入れてください。像のプールにない報酬はどこにも追加する必要はなく、ウィザードが自動で追加します。リストにない報酬は、下の「新しい報酬」で作成できます。");
            add("Krok 3. Jak mocno promować (można zostawić domyślnie)",
                "Step 3. How strongly to promote (can stay default)",
                "ステップ3．プロモーションの強さ（初期設定のままでOK）");
            add("Podsumowanie",
                "Summary",
                "まとめ");
            add("(jeszcze nic nie zaznaczono)",
                "(nothing selected yet)",
                "（まだ何も選択されていません）");
            add("Wyróżnione nagrody: {0}.",
                "Featured rewards: {0}.",
                "ピックアップ報酬：{0}。");
            add("Udział 0%: baner nie zmienia szans.",
                "Share 0%: the banner does not change the odds.",
                "割合0％：バナーは確率を変えません。");
            add("Gdy wypada nagroda co najmniej „{0}”, w {1}% przypadków będzie to jedna z wyróżnionych.",
                "When a reward of at least “{0}” drops, in {1}% of cases it will be one of the featured ones.",
                "「{0}」以上の報酬が出たとき、{1}％の確率でピックアップ報酬のいずれかになります。");
            add("Gwarancja 50/50: jeśli poprzednia taka nagroda nie była wyróżniona, następna będzie.",
                "50/50 guarantee: if the previous such reward was not featured, the next one will be.",
                "50/50保証：前回のその報酬がピックアップでなかった場合、次は必ずピックアップになります。");
            add("Za każde losowanie gracz dostaje {0} pkt banera, które wymieni na nagrodę.",
                "For each pull the player gets {0} banner points to exchange for a reward.",
                "1回引くごとに、報酬と交換できるバナーポイントを{0}点獲得します。");
            add("Baner nie daje punktów.",
                "The banner gives no points.",
                "このバナーではポイントは獲得できません。");
            add("Szansa na wyróżnioną (%)",
                "Chance of a featured reward (%)",
                "ピックアップの確率（％）");
            add("Gdy wypada nagroda rzadka lub lepsza (wg pola poniżej), tyle procent z nich ma być wyróżnionymi. 0 = baner nie zmienia szans.",
                "When a rare-or-better reward drops (per the field below), this percentage of them will be featured. 0 = the banner does not change the odds.",
                "レア以上の報酬（下の項目に従う）が出たとき、このパーセントがピックアップ報酬になります。0＝バナーは確率を変えません。");
            add("Punkty banera za losowanie",
                "Banner points per pull",
                "1回あたりのバナーポイント");
            add("Promuj od rzadkości",
                "Promote from rarity",
                "推すレアリティの下限");
            add("Od tej rzadkości wzwyż nagroda liczy się do szansy na wyróżnioną.",
                "From this rarity upward a reward counts toward the featured chance.",
                "このレアリティ以上の報酬が、ピックアップ確率の対象になります。");
            add("Jeśli ostatnia nagroda tej rzadkości nie była wyróżniona, następna na pewno będzie.",
                "If the last reward of this rarity was not featured, the next one definitely will be.",
                "前回のこのレアリティの報酬がピックアップでなかった場合、次は必ずピックアップになります。");
        }
    }
}
