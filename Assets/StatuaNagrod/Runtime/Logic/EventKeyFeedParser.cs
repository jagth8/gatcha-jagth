using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace StatuaNagrod
{
    public sealed class EventKeyFeedResult
    {
        public EventKeyFeedResult(bool ok, string message, IReadOnlyList<EventKeyEntry> keys, IReadOnlyList<string> warnings)
        {
            Ok = ok;
            Message = message ?? string.Empty;
            Keys = keys ?? new EventKeyEntry[0];
            Warnings = warnings ?? new string[0];
        }

        public bool Ok { get; }
        public string Message { get; }
        public IReadOnlyList<EventKeyEntry> Keys { get; }
        public IReadOnlyList<string> Warnings { get; }

        // Okna czasowe pór i banerów z serwera (puste, gdy plik ich nie zawiera).
        public IReadOnlyList<WindowOverrideEntry> SeasonWindows { get; internal set; } = new WindowOverrideEntry[0];
        public IReadOnlyList<WindowOverrideEntry> BannerWindows { get; internal set; } = new WindowOverrideEntry[0];
    }

    // Czyta plik JSON z serwera twórcy (format v1):
    // {"version":1,"serverTimeUtc":"2026-12-02T10:00:00Z","keys":[{"id":"...","name":"...","bannerId":"...","expiresUtc":"..."}]}
    // Zły wpis jest pomijany z ostrzeżeniem, zły plik daje Ok = false i nic nie zmienia w stanie gracza.
    public static class EventKeyFeedParser
    {
        public const int MaxBytes = 64 * 1024;
        public const int MaxKeys = 200;
        public const int SupportedVersion = 1;

        [Serializable]
        private class FeedWindow
        {
            public string id;
            public string startUtc;
            public string endUtc;
        }

        [Serializable]
        private class FeedKey
        {
            public string id;
            public string name;
            public string bannerId;
            public string expiresUtc;
        }

        [Serializable]
        private class Feed
        {
            public int version;
            public string serverTimeUtc;
            public FeedKey[] keys;
            public FeedWindow[] seasons;
            public FeedWindow[] banners;
        }

        // localNowUtcTicks: zegar urządzenia. Gdy serwer podaje swój czas, daty wygaśnięcia przeliczamy
        // na zegar urządzenia, więc przesunięty zegar telefonu nie wydłuża ani nie skraca kluczy.
        public static EventKeyFeedResult Parse(string json, long localNowUtcTicks)
        {
            var warnings = new List<string>();
            if (string.IsNullOrWhiteSpace(json))
                return Fail(Texts.T("Serwer zwrócił pustą odpowiedź."), warnings);

            if (System.Text.Encoding.UTF8.GetByteCount(json) > MaxBytes)
                return Fail(Texts.T("Odpowiedź serwera jest za duża (limit 64 KB)."), warnings);

            Feed feed;
            try
            {
                feed = JsonUtility.FromJson<Feed>(json);
            }
            catch (Exception)
            {
                return Fail(Texts.T("Odpowiedź serwera nie jest poprawnym JSON-em."), warnings);
            }

            if (feed == null)
                return Fail(Texts.T("Odpowiedź serwera nie jest poprawnym JSON-em."), warnings);

            if (feed.version != SupportedVersion)
                return Fail(Texts.F("Nieobsługiwana wersja formatu: {0} (oczekiwano {1}).", feed.version, SupportedVersion), warnings);

            long offset = 0;
            if (!string.IsNullOrEmpty(feed.serverTimeUtc))
            {
                long serverNow;
                if (TryParseUtc(feed.serverTimeUtc, out serverNow))
                    offset = serverNow - localNowUtcTicks;
                else
                    warnings.Add("Nie udało się odczytać serverTimeUtc, używam zegara urządzenia.");
            }

            long effectiveNow = localNowUtcTicks + offset;
            var keys = new List<EventKeyEntry>();
            if (feed.keys != null)
            {
                int limit = Math.Min(feed.keys.Length, MaxKeys);
                if (feed.keys.Length > MaxKeys)
                    warnings.Add("Za dużo kluczy w odpowiedzi: wczytano pierwsze " + MaxKeys + ".");

                for (int i = 0; i < limit; i++)
                {
                    FeedKey key = feed.keys[i];
                    if (key == null || string.IsNullOrWhiteSpace(key.id))
                    {
                        warnings.Add("Klucz nr " + (i + 1) + " nie ma id: pominięto.");
                        continue;
                    }

                    long expires;
                    if (!TryParseUtc(key.expiresUtc, out expires))
                    {
                        warnings.Add("Klucz " + key.id + ": nieczytelna data wygaśnięcia, pominięto.");
                        continue;
                    }

                    if (expires <= effectiveNow)
                    {
                        warnings.Add("Klucz " + key.id + " już wygasł: pominięto.");
                        continue;
                    }

                    keys.Add(new EventKeyEntry
                    {
                        keyId = key.id.Trim(),
                        displayName = key.name ?? string.Empty,
                        bannerId = key.bannerId ?? string.Empty,
                        expiresUtcTicks = expires - offset
                    });
                }
            }

            var result = new EventKeyFeedResult(true, string.Empty, keys, warnings);
            result.SeasonWindows = ParseWindows(feed.seasons, "Pora", offset, warnings);
            result.BannerWindows = ParseWindows(feed.banners, "Baner", offset, warnings);
            return result;
        }

        // Okna z serwera: zły wpis (brak id, zła data, koniec przed początkiem) jest pomijany z ostrzeżeniem.
        // Daty przesuwamy o różnicę zegarów (tak jak daty kluczy), a limit wpisów to MaxKeys.
        private static List<WindowOverrideEntry> ParseWindows(FeedWindow[] source, string label, long offset, List<string> warnings)
        {
            var result = new List<WindowOverrideEntry>();
            if (source == null)
                return result;

            int limit = Math.Min(source.Length, MaxKeys);
            if (source.Length > MaxKeys)
                warnings.Add(label + ": za dużo okien w odpowiedzi, wczytano pierwsze " + MaxKeys + ".");

            for (int i = 0; i < limit; i++)
            {
                FeedWindow window = source[i];
                if (window == null || string.IsNullOrWhiteSpace(window.id))
                {
                    warnings.Add(label + ": okno nr " + (i + 1) + " nie ma id, pominięto.");
                    continue;
                }

                bool invalid;
                DateWindow parsed = DateWindow.Parse(window.startUtc, window.endUtc, out invalid);
                if (invalid)
                {
                    warnings.Add(label + " " + window.id + ": zła data okna (format rrrr-MM-ddTHH:mm:ssZ, koniec nie przed początkiem), pominięto.");
                    continue;
                }

                result.Add(new WindowOverrideEntry
                {
                    id = window.id.Trim(),
                    startUtc = parsed.HasStart ? DateWindow.ToText(parsed.StartTicks - offset) : string.Empty,
                    endUtc = parsed.HasEnd ? DateWindow.ToText(parsed.EndTicks - offset) : string.Empty
                });
            }
            return result;
        }

        private static EventKeyFeedResult Fail(string message, List<string> warnings)
        {
            return new EventKeyFeedResult(false, message, null, warnings);
        }

        private static bool TryParseUtc(string text, out long ticks)
        {
            ticks = 0;
            if (string.IsNullOrWhiteSpace(text))
                return false;

            DateTime parsed;
            if (!DateTime.TryParse(text, CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out parsed))
                return false;

            ticks = parsed.Ticks;
            return true;
        }
    }
}
