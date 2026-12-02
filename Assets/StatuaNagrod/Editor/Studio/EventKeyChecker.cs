using System;
using UnityEditor;
using UnityEngine.Networking;

namespace StatuaNagrod.EditorTools
{
    // Test adresu serwera kluczy z poziomu edytora: jedno żądanie GET, ten sam parser i te same limity co w grze.
    // Niczego nie zapisuje w stanie gracza ani w projekcie.
    public static class EventKeyChecker
    {
        // done dostaje gotowy komunikat dla twórcy (po polsku, już przetłumaczony).
        public static void Check(string url, Action<bool, string> done)
        {
            string error;
            if (!EventKeyUrl.IsValid(url, out error))
            {
                done(false, Loc.T(error));
                return;
            }

            UnityWebRequest request = UnityWebRequest.Get(url.Trim());
            request.timeout = 10;
            request.SetRequestHeader("Accept", "application/json");
            UnityWebRequestAsyncOperation operation = request.SendWebRequest();

            EditorApplication.CallbackFunction poll = null;
            poll = () =>
            {
                if (!operation.isDone)
                {
                    if ((long)request.downloadedBytes > EventKeyFeedParser.MaxBytes)
                    {
                        EditorApplication.update -= poll;
                        request.Abort();
                        request.Dispose();
                        done(false, Loc.T("Odpowiedź serwera jest za duża (limit 64 KB)."));
                    }
                    return;
                }

                EditorApplication.update -= poll;
                try
                {
                    if (request.result != UnityWebRequest.Result.Success)
                    {
                        done(false, Loc.F("Nie udało się połączyć z serwerem: {0}", request.error));
                        return;
                    }

                    EventKeyFeedResult feed = EventKeyFeedParser.Parse(request.downloadHandler.text, DateTime.UtcNow.Ticks);
                    if (!feed.Ok)
                    {
                        done(false, Loc.F("Serwer odpowiada, ale plik jest niepoprawny: {0}", feed.Message));
                        return;
                    }

                    string text = Loc.F("Serwer odpowiada poprawnie. Aktywnych kluczy: {0}.", feed.Keys.Count);
                    if (feed.Warnings.Count > 0)
                        text += " " + Loc.F("Ostrzeżenia: {0}.", string.Join(" ", feed.Warnings));
                    done(true, text);
                }
                finally
                {
                    request.Dispose();
                }
            };
            EditorApplication.update += poll;
        }
    }
}
