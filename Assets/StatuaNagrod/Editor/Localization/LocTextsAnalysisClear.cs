using System;

namespace StatuaNagrod.EditorTools
{
    // Tłumaczenia: czytelniejsza analiza banera. Klucz = polski tekst.
    internal static class LocTextsAnalysisClear
    {
        internal static void Fill(Action<string, string, string> add)
        {
            add("Symulacja losuje dokładnie tak jak gra i pokazuje, ile losowań potrzeba graczowi, żeby dostać wyróżnioną nagrodę. Nie zużywa żetonów i niczego nie zapisuje. Wystarczy kliknąć „Policz”.",
                "The simulation draws exactly like the game and shows how many pulls a player needs to get a featured reward. It uses no tokens and saves nothing. Just click “Policz” (Calculate).",
                "シミュレーションはゲームとまったく同じ方法で抽選し、プレイヤーがピックアップ報酬を得るまでに必要な回数を示します。トークンは消費せず、何も保存しません。「Policz」（計算）をクリックするだけです。");
            add("Ustawienia analizy (zwykle zostaw bez zmian)",
                "Analysis settings (usually leave as is)",
                "分析設定（通常は変更不要）");
            add("Pula banera ma tylko wyróżnione nagrody, więc wyróżniona wypada już w pierwszym losowaniu. Dodaj do puli zwykłe nagrody, żeby analiza coś pokazywała.",
                "The banner pool has only featured rewards, so a featured one drops on the very first pull. Add ordinary rewards to the pool so the analysis shows something.",
                "バナーのプールにピックアップ報酬しかないため、最初の1回でピックアップ報酬が出ます。分析に意味のある結果を出すには、通常の報酬をプールに追加してください。");
            add("Połowa graczy dostanie wyróżnioną najpóźniej w {0}. losowaniu, 9 na 10 w {1}., a 99 na 100 w {2}.",
                "Half of the players will get a featured reward by pull {0} at the latest, 9 in 10 by pull {1}, and 99 in 100 by pull {2}.",
                "プレイヤーの半数は遅くとも{0}回目まで、10人中9人は{1}回目まで、100人中99人は{2}回目までにピックアップ報酬を得ます。");
            add("Ilu graczy ma już wyróżnioną po N losowaniach:",
                "How many players already have a featured reward after N pulls:",
                "N回引いた後、すでにピックアップ報酬を得ているプレイヤーの割合：");
            add("losowań wystarczy połowie graczy",
                "pulls are enough for half of the players",
                "回で半数のプレイヤーに十分");
            add("losowań wystarczy 9 na 10 graczom",
                "pulls are enough for 9 in 10 players",
                "回で10人中9人のプレイヤーに十分");
            add("losowań wystarczy 99 na 100 graczom",
                "pulls are enough for 99 in 100 players",
                "回で100人中99人のプレイヤーに十分");
        }
    }
}
