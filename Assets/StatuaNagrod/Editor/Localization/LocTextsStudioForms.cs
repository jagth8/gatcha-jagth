using System;

namespace StatuaNagrod.EditorTools
{
    // Tłumaczenia pól formularza Studio (karty Gwarancja i Zwiększona szansa). Klucz = polski tekst.
    internal static class LocTextsStudioForms
    {
        internal static void Fill(Action<string, string, string> add)
        {
            add("Poziom",
                "Level",
                "レベル");
            add("Włączona",
                "Enabled",
                "有効");
            add("Próg (N)",
                "Threshold (N)",
                "しきい値（N）");
            add("Najniższa rzadkość",
                "Lowest rarity",
                "最低レアリティ");
            add("Miękka gwarancja (działa tylko przy włączonej gwarancji)",
                "Soft guarantee (works only while the guarantee is on)",
                "ソフト天井（天井が有効のときのみ機能）");
            add("Miękka gwarancja włączona",
                "Soft guarantee on",
                "ソフト天井を有効化");
            add("Start po nietrafieniach",
                "Starts after misses",
                "開始までのハズレ回数");
            add("Krok (pkt proc.)",
                "Step (percentage points)",
                "上昇幅（ポイント）");
            add("Nazwa poziomu",
                "Level name",
                "レベル名");
            add("Maks. poziom",
                "Max level",
                "最大レベル");
            add("Reguły",
                "Rules",
                "ルール");
            add("Włącza twardą gwarancję rzadkiej nagrody.",
                "Turns on the hard guarantee of a rare reward.",
                "レア報酬の確定天井を有効にします。");
            add("N: po N-1 kolejnych nietrafieniach próba numer N przyznaje nagrodę rzadką lub lepszą.",
                "N: after N-1 misses in a row, pull number N grants a rare or better reward.",
                "N: N-1回連続でハズレた後、N回目の抽選でレア以上の報酬を確定で付与します。");
            add("Najniższa rzadkość, która liczy się jako trafienie (rzadka lub lepsza).",
                "The lowest rarity that counts as a hit (rare or better).",
                "当たりとみなされる最低レアリティ（レア以上）。");
            add("Włączone: po kilku nietrafieniach z rzędu szansa na nagrodę rzadką lub lepszą zaczyna rosnąć, jeszcze zanim zadziała twarda gwarancja.",
                "On: after a few misses in a row the chance of a rare or better reward starts to grow, before the hard guarantee kicks in.",
                "有効時：数回連続でハズレると、確定天井が働く前からレア以上の確率が上がり始めます。");
            add("Po ilu nietrafieniach z rzędu zaczyna rosnąć szansa. Musi być mniejsze niż N-1, inaczej twarda gwarancja ją wyprzedzi.",
                "How many misses in a row before the chance starts to grow. Must be lower than N-1, otherwise the hard guarantee comes first.",
                "何回連続でハズレると確率が上がり始めるか。N-1より小さくする必要があります（そうでないと確定天井が先に働きます）。");
            add("O ile punktów procentowych rośnie szansa na rzadką lub lepszą z każdym kolejnym nietrafieniem (np. 5 = o 5 punktów).",
                "How many percentage points the chance of a rare or better reward grows with each further miss (e.g. 5 = 5 points).",
                "ハズレるたびにレア以上の確率が何ポイント上がるか（例：5 = 5ポイント）。");
            add("Włącza zwiększoną szansę wybranych nagród.",
                "Turns on the increased chance of chosen rewards.",
                "選んだ報酬の確率アップを有効にします。");
            add("Poziom powyżej tej wartości nie daje już większej szansy.",
                "Levels above this value no longer raise the chance.",
                "この値を超えるレベルでは、確率はそれ以上上がりません。");
            add("Które nagrody rosną i o ile procent na poziom.",
                "Which rewards grow, and by how many percent per level.",
                "どの報酬が、1レベルごとに何％上がるか。");
            add("Twoja nazwa poziomu, np. imię towarzysza. Pokazuje się w oknie gracza i w Studio. Puste = „Poziom”.",
                "Your own name for the level, e.g. a companion's name. Shown in the player window and in Studio. Empty = “Level”.",
                "レベルの独自名（例：仲間の名前）。プレイヤーウィンドウとStudioに表示されます。空欄 =「レベル」。");
        }
    }
}
