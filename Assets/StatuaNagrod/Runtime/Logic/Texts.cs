using System;

namespace StatuaNagrod
{
    // Teksty, które kod dodatku buduje w czasie działania (komunikaty kontroli, błędów, podsumowania).
    // Kluczem jest polski tekst dokładnie tak, jak stoi w kodzie: Texts.T("Pula"). Tekst z liczbami wpisujesz w Texts.F ze znacznikami {0}, {1}.
    // Bez tłumacza (Translator = null) wszystko zostaje po polsku. Edytor ustawia tłumacza na tabelę Loc, więc komunikaty
    // w oknach narzędzia są w wybranym języku. Własna gra może ustawić własnego tłumacza, np. przy starcie:
    //   Texts.Translator = polish => MojSlownik.Przetlumacz(polish);
    // Czysty C#, bez Unity.
    public static class Texts
    {
        // Zwraca tłumaczenie polskiego tekstu albo ten sam tekst (lub pusty wynik), gdy tłumaczenia nie ma.
        public static Func<string, string> Translator { get; set; }

        // Kolejność: tłumacz edytora (Translator), a gdy nie zna tekstu, wbudowana tabela okna gracza (RuntimeTexts)
        // dla języka wybranego w RuntimeTexts.Current. Polski zostaje bez zmian.
        public static string T(string polish)
        {
            if (string.IsNullOrEmpty(polish))
                return polish;

            string result = polish;
            Func<string, string> translator = Translator;
            if (translator != null)
            {
                try
                {
                    string translated = translator(polish);
                    if (!string.IsNullOrEmpty(translated))
                        result = translated;
                }
                catch (Exception)
                {
                    result = polish;
                }
            }

            if (result == polish)
            {
                string runtime = RuntimeTexts.Translate(polish);
                if (!string.IsNullOrEmpty(runtime))
                    result = runtime;
            }
            return result;
        }

        // Szablon z {0}, {1}… tłumaczy się jako całość, bo szyk zdania w innym języku bywa inny.
        public static string F(string polishFormat, params object[] args)
        {
            string format = T(polishFormat);
            try
            {
                return string.Format(format, args);
            }
            catch (FormatException)
            {
                return string.Format(polishFormat, args);
            }
        }
    }
}
