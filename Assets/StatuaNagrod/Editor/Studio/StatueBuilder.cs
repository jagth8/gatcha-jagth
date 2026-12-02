using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace StatuaNagrod.EditorTools
{
    // Ustawienia nowej statuy zbierane w kreatorze „Nowa statua”.
    public sealed class StatueSettings
    {
        public string Id = string.Empty;
        public string DisplayName = string.Empty;
        public Sprite Portrait;
        public CurrencyDefinition Currency;
        public int CostPerPull = 1;
        public int MultiPullCount = 10;

        // Pula, z której kopiujemy wpisy na start. Null = pusta pula (dropy dodajesz potem w zakładce Statua).
        public RewardPool SourcePool;
    }

    // Czysta logika kreatora statui (bez okien), dzięki czemu da się ją testować: identyfikatory oraz wypełnianie
    // assetów statuy i jej puli przez SerializedObject. Nazwy i ID tworzy BannerBuilder (Slug, UniqueId).
    public static class StatueBuilder
    {
        public const string DefaultStatueId = "statua";
        public const string DefaultCurrencyId = "waluta";

        // Pierwszy wolny identyfikator statuy: „id”, potem „id_2”, „id_3”… Wielkość liter nie ma znaczenia. Puste = „statua”.
        public static string UniqueId(string baseId, IEnumerable<string> existing)
        {
            string start = string.IsNullOrWhiteSpace(baseId) ? DefaultStatueId : baseId.Trim();
            return BannerBuilder.UniqueId(start, existing);
        }

        // To samo dla waluty. Puste = „waluta”. Identyfikator waluty trafia do zapisu, więc nie może się powtarzać.
        public static string UniqueCurrencyId(string baseId, IEnumerable<string> existing)
        {
            string start = string.IsNullOrWhiteSpace(baseId) ? DefaultCurrencyId : baseId.Trim();
            return BannerBuilder.UniqueId(start, existing);
        }

        // Pula nowej statuy: pusta albo kopia wpisów źródła (ilość, waga i własna siła w gwarancji). Kopia nie bierze
        // bannerów ani pul pór. Drugie wywołanie zastępuje wpisy, a nie dopisuje.
        public static void FillStatuePool(RewardPool target, string displayName, RewardPool source)
        {
            BannerBuilder.FillBannerPool(target, displayName, source, null);
        }

        public static void FillStatue(StatueDefinition statue, StatueSettings settings, RewardPool pool)
        {
            var so = new SerializedObject(statue);
            so.FindProperty("id").stringValue = settings.Id ?? string.Empty;
            so.FindProperty("displayName").stringValue = settings.DisplayName ?? string.Empty;
            so.FindProperty("portrait").objectReferenceValue = settings.Portrait;
            so.FindProperty("currency").objectReferenceValue = settings.Currency;
            so.FindProperty("tokenCostPerPull").intValue = Mathf.Max(1, settings.CostPerPull);
            so.FindProperty("multiPullCount").intValue = Mathf.Max(2, settings.MultiPullCount);
            so.FindProperty("basePool").objectReferenceValue = pool;
            so.ApplyModifiedPropertiesWithoutUndo();
            so.Dispose();
        }
    }
}
