using System;
using System.Text;
using UnityEngine;

namespace StatuaNagrod
{
    // Koperta zapisu widoczna w pliku: numer wersji formatu, suma kontrolna i stan gracza jako tekst JSON.
    // Suma kontrolna jest liczona z dokładnie tego tekstu, więc dodanie nowego pola do PlayerState
    // nie unieważnia starych zapisów (brakujące pola dostają wartości domyślne).
    [Serializable]
    public class SaveEnvelope
    {
        public int version;
        public string checksum;
        public string stateJson;
    }

    // Zamienia stan gracza na tekst JSON i z powrotem. Nie dotyka dysku (to robi FileStateSaver),
    // więc da się go testować bez plików.
    //
    // Format ma numer wersji. Nowe pole w PlayerState NIE wymaga podnoszenia wersji. Podnieś CurrentVersion
    // i dopisz w Migrate przejście dopiero wtedy, gdy zmieniasz znaczenie istniejącego pola. Zapis z NOWSZEJ wersji
    // niż ta, którą zna kod, jest odrzucany, żeby starsza gra nie nadpisała danych, których nie rozumie.
    public static class SaveCodec
    {
        public const int CurrentVersion = 1;

        public static string Serialize(PlayerState state)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));

            string stateJson = JsonUtility.ToJson(state);
            var envelope = new SaveEnvelope
            {
                version = CurrentVersion,
                checksum = Checksum(stateJson),
                stateJson = stateJson
            };
            return JsonUtility.ToJson(envelope, true);
        }

        // Zwraca true i naprawiony stan albo false i opis po polsku (nic nie rzuca).
        public static bool TryDeserialize(string json, out PlayerState state, out string error)
        {
            state = null;
            error = null;

            if (string.IsNullOrWhiteSpace(json))
            {
                error = "plik zapisu jest pusty";
                return false;
            }

            SaveEnvelope envelope;
            try
            {
                envelope = JsonUtility.FromJson<SaveEnvelope>(json);
            }
            catch (Exception ex)
            {
                error = "plik zapisu nie jest poprawnym JSON-em (" + ex.Message + ")";
                return false;
            }

            if (envelope == null || string.IsNullOrEmpty(envelope.stateJson))
            {
                error = "w pliku zapisu brakuje stanu gracza";
                return false;
            }
            if (envelope.version < 1)
            {
                error = "w pliku zapisu brakuje numeru wersji";
                return false;
            }
            if (envelope.version > CurrentVersion)
            {
                error = "zapis pochodzi z nowszej wersji gry (" + envelope.version + ", ta gra zna " + CurrentVersion + ")";
                return false;
            }
            if (envelope.checksum != Checksum(envelope.stateJson))
            {
                error = "suma kontrolna się nie zgadza (plik uszkodzony albo zmieniony ręcznie)";
                return false;
            }

            PlayerState parsed;
            try
            {
                parsed = JsonUtility.FromJson<PlayerState>(envelope.stateJson);
            }
            catch (Exception ex)
            {
                error = "stan gracza w pliku zapisu jest nieczytelny (" + ex.Message + ")";
                return false;
            }
            if (parsed == null)
            {
                error = "stan gracza w pliku zapisu jest pusty";
                return false;
            }

            PlayerState loaded = Migrate(parsed, envelope.version);
            loaded.Sanitize();
            state = loaded;
            return true;
        }

        // Przejścia między wersjami formatu. Na razie istnieje tylko wersja 1, więc nic nie trzeba zmieniać.
        private static PlayerState Migrate(PlayerState state, int fromVersion)
        {
            return state;
        }

        // FNV-1a 64 bity po bajtach UTF-8. To wykrywa uszkodzenie lub ręczną zmianę pliku, ale nie jest zabezpieczeniem przed oszustwem.
        public static string Checksum(string text)
        {
            unchecked
            {
                ulong hash = 14695981039346656037UL;
                foreach (byte b in Encoding.UTF8.GetBytes(text ?? string.Empty))
                {
                    hash ^= b;
                    hash *= 1099511628211UL;
                }
                return hash.ToString("x16");
            }
        }
    }
}
