using NUnit.Framework;

namespace StatuaNagrod.Tests
{
    // Kieszeń materiałów w stanie gracza: dodawanie, zabieranie i kopiowanie.
    public class PlayerStateMaterialsTests
    {
        [Test]
        public void AddMaterial_Twice_SumsAmount()
        {
            var state = new PlayerState();

            state.AddMaterial("m", 2);
            state.AddMaterial("m", 3);

            Assert.AreEqual(5, state.GetMaterialAmount("m"));
            Assert.AreEqual(1, state.materials.Count);
        }

        [Test]
        public void AddMaterial_NonPositive_Ignored()
        {
            var state = new PlayerState();

            state.AddMaterial("m", 0);
            state.AddMaterial("m", -4);

            Assert.AreEqual(0, state.materials.Count);
            Assert.AreEqual(0, state.GetMaterialAmount("m"));
        }

        [Test]
        public void AddMaterial_NearMax_CapsAtIntMax()
        {
            var state = new PlayerState();
            state.AddMaterial("m", int.MaxValue - 1);

            state.AddMaterial("m", 5);

            Assert.AreEqual(int.MaxValue, state.GetMaterialAmount("m"));
        }

        [Test]
        public void TryRemoveMaterial_NotEnough_ReturnsFalseAndKeepsAmount()
        {
            var state = new PlayerState();
            state.AddMaterial("m", 2);

            bool removed = state.TryRemoveMaterial("m", 3);

            Assert.IsFalse(removed);
            Assert.AreEqual(2, state.GetMaterialAmount("m"));
        }

        [Test]
        public void TryRemoveMaterial_ToZero_RemovesEntry()
        {
            var state = new PlayerState();
            state.AddMaterial("m", 2);

            bool removed = state.TryRemoveMaterial("m", 2);

            Assert.IsTrue(removed);
            Assert.AreEqual(0, state.materials.Count);
        }

        [Test]
        public void CopyFrom_CopiesMaterialsDeeply()
        {
            var original = new PlayerState();
            original.AddMaterial("m", 2);

            PlayerState copy = original.Clone();
            copy.AddMaterial("m", 1);

            Assert.AreEqual(2, original.GetMaterialAmount("m"));
            Assert.AreEqual(3, copy.GetMaterialAmount("m"));
        }

        [Test]
        public void AssertSameState_DetectsDifferentMaterials()
        {
            var a = new PlayerState();
            var b = new PlayerState();
            a.AddMaterial("m", 1);
            b.AddMaterial("m", 2);

            Assert.Throws<AssertionException>(() => TestData.AssertSameState(a, b));
        }
    }
}
