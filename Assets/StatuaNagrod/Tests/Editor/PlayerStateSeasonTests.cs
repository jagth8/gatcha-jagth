using NUnit.Framework;
using UnityEngine;

namespace StatuaNagrod.Tests
{
    // Aktualna pora roku w stanie gracza: wartość domyślna, kopiowanie, naprawa i zapis.
    public class PlayerStateSeasonTests
    {
        [Test]
        public void NewState_HasNoSeason()
        {
            Assert.AreEqual(string.Empty, new PlayerState().currentSeasonId);
        }

        [Test]
        public void Clone_CopiesTheSeason()
        {
            var state = new PlayerState { currentSeasonId = "C" };

            Assert.AreEqual("C", state.Clone().currentSeasonId);
        }

        [Test]
        public void CopyFrom_NullSeason_BecomesEmpty()
        {
            var source = new PlayerState { currentSeasonId = null };
            var target = new PlayerState { currentSeasonId = "B" };

            target.CopyFrom(source);

            Assert.AreEqual(string.Empty, target.currentSeasonId);
        }

        [Test]
        public void Sanitize_NullSeason_BecomesEmpty()
        {
            var state = new PlayerState { currentSeasonId = null };

            state.Sanitize();

            Assert.AreEqual(string.Empty, state.currentSeasonId);
        }

        [Test]
        public void SaveAndLoad_KeepsTheSeason()
        {
            var state = new PlayerState { currentSeasonId = "B" };

            PlayerState loaded;
            string error;
            bool ok = SaveCodec.TryDeserialize(SaveCodec.Serialize(state), out loaded, out error);

            Assert.IsTrue(ok, error);
            Assert.AreEqual("B", loaded.currentSeasonId);
        }

        [Test]
        public void OldSaveWithoutSeason_LoadsWithEmptySeason()
        {
            string json = JsonUtility.ToJson(new SaveEnvelope
            {
                version = SaveCodec.CurrentVersion,
                checksum = SaveCodec.Checksum("{\"tokens\":5}"),
                stateJson = "{\"tokens\":5}"
            });

            PlayerState loaded;
            string error;
            bool ok = SaveCodec.TryDeserialize(json, out loaded, out error);

            Assert.IsTrue(ok, error);
            Assert.AreEqual(5, loaded.tokens);
            Assert.AreEqual(string.Empty, loaded.currentSeasonId);
        }
    }
}
