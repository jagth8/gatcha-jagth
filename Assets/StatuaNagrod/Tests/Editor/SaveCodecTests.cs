using System;
using NUnit.Framework;
using UnityEngine;

namespace StatuaNagrod.Tests
{
    // Zamiana stanu gracza na tekst JSON i z powrotem (bez plików) oraz naprawa wczytanego stanu.
    public class SaveCodecTests
    {
        private static PlayerState Sample()
        {
            var state = new PlayerState { tokens = 123, totalPulls = 7 };
            state.AddReward("miecz", 2);
            state.AddReward("tarcza", 1);
            state.AddMaterial("kosc", 4);
            state.SetMisses("statua_ognik", 9);
            state.AddHistory(new PullRecord
            {
                number = 1, statueId = "statua_ognik", seasonId = "B", rewardId = "miecz",
                amount = 2, rarity = Rarity.Rare, guaranteed = true
            });
            state.AddHistory(new PullRecord
            {
                number = 2, statueId = "statua_ognik", seasonId = "B", rewardId = "tarcza",
                amount = 1, rarity = Rarity.Common, guaranteed = false
            });
            return state;
        }

        // Koperta z poprawną sumą kontrolną dla podanego tekstu stanu.
        private static string Wrap(string stateJson, int version = SaveCodec.CurrentVersion)
        {
            return JsonUtility.ToJson(new SaveEnvelope
            {
                version = version,
                checksum = SaveCodec.Checksum(stateJson),
                stateJson = stateJson
            });
        }

        // --- Zapis i odczyt ---

        [Test]
        public void RoundTrip_KeepsEverything()
        {
            PlayerState original = Sample();

            string json = SaveCodec.Serialize(original);
            PlayerState loaded;
            string error;
            bool ok = SaveCodec.TryDeserialize(json, out loaded, out error);

            Assert.IsTrue(ok, error);
            Assert.IsNull(error);
            Assert.AreNotSame(original, loaded);
            Assert.AreEqual(123, loaded.tokens);
            Assert.AreEqual(7L, loaded.totalPulls);
            Assert.AreEqual(2, loaded.GetAmount("miecz"));
            Assert.AreEqual(1, loaded.GetAmount("tarcza"));
            Assert.AreEqual(4, loaded.GetMaterialAmount("kosc"));
            Assert.AreEqual(9, loaded.GetMisses("statua_ognik"));
            Assert.AreEqual(2, loaded.history.Count);
            Assert.AreEqual(Rarity.Rare, loaded.history[0].rarity);
            Assert.IsTrue(loaded.history[0].guaranteed);
            Assert.AreEqual("B", loaded.history[0].seasonId);
            Assert.AreEqual("tarcza", loaded.history[1].rewardId);
            Assert.AreEqual(JsonUtility.ToJson(original), JsonUtility.ToJson(loaded));
        }

        [Test]
        public void RoundTrip_EmptyState_Works()
        {
            string json = SaveCodec.Serialize(new PlayerState());

            PlayerState loaded;
            string error;
            bool ok = SaveCodec.TryDeserialize(json, out loaded, out error);

            Assert.IsTrue(ok, error);
            Assert.AreEqual(0, loaded.tokens);
            Assert.AreEqual(0, loaded.inventory.Count);
        }

        [Test]
        public void Serialize_WritesCurrentVersion()
        {
            string json = SaveCodec.Serialize(Sample());

            SaveEnvelope envelope = JsonUtility.FromJson<SaveEnvelope>(json);

            Assert.AreEqual(SaveCodec.CurrentVersion, envelope.version);
            Assert.IsFalse(string.IsNullOrEmpty(envelope.checksum));
            Assert.IsFalse(string.IsNullOrEmpty(envelope.stateJson));
            Assert.AreEqual(SaveCodec.Checksum(envelope.stateJson), envelope.checksum);
        }

        [Test]
        public void Serialize_NullState_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => SaveCodec.Serialize(null));
        }

        [Test]
        public void Serialize_DoesNotChangeTheState()
        {
            PlayerState state = Sample();
            string before = JsonUtility.ToJson(state);

            SaveCodec.Serialize(state);

            Assert.AreEqual(before, JsonUtility.ToJson(state));
        }

        // --- Uszkodzone i podrobione pliki ---

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   \n ")]
        public void TryDeserialize_EmptyText_Fails(string text)
        {
            PlayerState state;
            string error;

            bool ok = SaveCodec.TryDeserialize(text, out state, out error);

            Assert.IsFalse(ok);
            Assert.IsNull(state);
            Assert.IsFalse(string.IsNullOrEmpty(error));
        }

        [Test]
        public void TryDeserialize_Garbage_FailsWithoutThrowing()
        {
            PlayerState state;
            string error;

            bool ok = SaveCodec.TryDeserialize("to nie jest json {{{", out state, out error);

            Assert.IsFalse(ok);
            Assert.IsNull(state);
            Assert.IsFalse(string.IsNullOrEmpty(error));
        }

        [Test]
        public void TryDeserialize_TruncatedFile_Fails()
        {
            string json = SaveCodec.Serialize(Sample());
            string half = json.Substring(0, json.Length / 2);

            PlayerState state;
            string error;
            bool ok = SaveCodec.TryDeserialize(half, out state, out error);

            Assert.IsFalse(ok);
            Assert.IsNull(state);
        }

        [Test]
        public void TryDeserialize_ChangedTokens_FailsChecksum()
        {
            SaveEnvelope envelope = JsonUtility.FromJson<SaveEnvelope>(SaveCodec.Serialize(Sample()));
            PlayerState inner = JsonUtility.FromJson<PlayerState>(envelope.stateJson);
            inner.tokens = 999999;
            envelope.stateJson = JsonUtility.ToJson(inner);   // suma kontrolna zostaje ze starego stanu
            string tampered = JsonUtility.ToJson(envelope);

            PlayerState state;
            string error;
            bool ok = SaveCodec.TryDeserialize(tampered, out state, out error);

            Assert.IsFalse(ok);
            Assert.IsNull(state);
            StringAssert.Contains("suma kontrolna", error);
        }

        [Test]
        public void TryDeserialize_NewerVersion_IsRejected()
        {
            string json = Wrap(JsonUtility.ToJson(Sample()), SaveCodec.CurrentVersion + 1);

            PlayerState state;
            string error;
            bool ok = SaveCodec.TryDeserialize(json, out state, out error);

            Assert.IsFalse(ok);
            Assert.IsNull(state);
            StringAssert.Contains("nowszej", error);
        }

        [Test]
        public void TryDeserialize_MissingVersion_IsRejected()
        {
            string json = Wrap(JsonUtility.ToJson(Sample()), 0);

            PlayerState state;
            string error;
            bool ok = SaveCodec.TryDeserialize(json, out state, out error);

            Assert.IsFalse(ok);
            StringAssert.Contains("wersji", error);
        }

        [Test]
        public void TryDeserialize_EmptyObject_Fails()
        {
            PlayerState state;
            string error;

            bool ok = SaveCodec.TryDeserialize("{}", out state, out error);

            Assert.IsFalse(ok);
            Assert.IsNull(state);
        }

        [Test]
        public void TryDeserialize_ValidChecksumButBadData_LoadsSanitized()
        {
            var bad = new PlayerState { tokens = -5, totalPulls = -1 };
            bad.inventory.Add(new InventoryEntry { rewardId = "c", amount = 2 });
            bad.inventory.Add(new InventoryEntry { rewardId = "c", amount = 3 });
            bad.inventory.Add(new InventoryEntry { rewardId = "", amount = 9 });
            string json = Wrap(JsonUtility.ToJson(bad));

            PlayerState state;
            string error;
            bool ok = SaveCodec.TryDeserialize(json, out state, out error);

            Assert.IsTrue(ok, error);
            Assert.AreEqual(0, state.tokens);
            Assert.AreEqual(0L, state.totalPulls);
            Assert.AreEqual(1, state.inventory.Count);
            Assert.AreEqual(5, state.GetAmount("c"));
        }

        [Test]
        public void TryDeserialize_OlderStateWithoutNewerFields_StillLoads()
        {
            // Zapis zrobiony przed dodaniem do PlayerState nowych pól: ma ich brakować, a suma kontrolna dalej się zgadza.
            string json = Wrap("{\"tokens\":5}");

            PlayerState state;
            string error;
            bool ok = SaveCodec.TryDeserialize(json, out state, out error);

            Assert.IsTrue(ok, error);
            Assert.AreEqual(5, state.tokens);
            Assert.IsNotNull(state.inventory);
            Assert.AreEqual(0, state.inventory.Count);
            Assert.IsNotNull(state.history);
        }

        // --- Suma kontrolna ---

        [Test]
        public void Checksum_SameTextSameValue_DifferentTextDifferentValue()
        {
            Assert.AreEqual(SaveCodec.Checksum("abc"), SaveCodec.Checksum("abc"));
            Assert.AreNotEqual(SaveCodec.Checksum("abc"), SaveCodec.Checksum("abd"));
            Assert.AreEqual(16, SaveCodec.Checksum("abc").Length);
        }

        [Test]
        public void Checksum_NullAndEmpty_AreTheSame()
        {
            Assert.AreEqual(SaveCodec.Checksum(string.Empty), SaveCodec.Checksum(null));
        }

        [Test]
        public void Checksum_KnownValue_MatchesFnv1a()
        {
            // FNV-1a 64 pustego tekstu to stała początkowa 14695981039346656037 = cbf29ce484222325.
            Assert.AreEqual("cbf29ce484222325", SaveCodec.Checksum(string.Empty));
        }
    }
}
