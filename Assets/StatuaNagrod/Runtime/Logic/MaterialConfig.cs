using System;
using System.Collections.Generic;

namespace StatuaNagrod
{
    // Warunek, od którego zależy, czy drop materiału wchodzi do puli (dropy „tylko w mieszance”).
    public sealed class DropRule
    {
        public static readonly DropRule None = new DropRule(false, null);

        public DropRule(bool mixOnly, IReadOnlyList<string> onlyWith)
        {
            MixOnly = mixOnly;

            var ids = new List<string>();
            if (onlyWith != null)
            {
                foreach (string id in onlyWith)
                {
                    if (!string.IsNullOrEmpty(id))
                        ids.Add(id);
                }
            }
            OnlyWith = ids;
        }

        // Drop działa tylko wtedy, gdy włożono co najmniej dwa różne rodzaje materiałów.
        public bool MixOnly { get; }

        // Drop działa tylko wtedy, gdy włożono wszystkie te materiały.
        public IReadOnlyList<string> OnlyWith { get; }

        // Czy drop ma jakikolwiek warunek (wtedy w podglądzie jest oznaczony jako „z mieszanki”).
        public bool IsConditional
        {
            get { return MixOnly || OnlyWith.Count > 0; }
        }

        // Czy drop jest wyłączony przy tym zestawie (selectedIds = ID różnych włożonych rodzajów).
        public bool IsLocked(ICollection<string> selectedIds)
        {
            if (MixOnly && selectedIds.Count < 2)
                return true;

            foreach (string id in OnlyWith)
            {
                if (!selectedIds.Contains(id))
                    return true;
            }
            return false;
        }
    }

    // Materiał z potworów w postaci liczb i tekstu, bez zależności od Unity.
    // Drops: PoolEntrySnapshot.Weight to tu „siła” dropu w setnych (10000 = suwak na 100).
    public sealed class MaterialSnapshot
    {
        // rules: opcjonalne warunki dropów (ta sama kolejność co drops). null albo krótsza lista = reszta bez warunków.
        public MaterialSnapshot(string id, string name, string monsterName, IReadOnlyList<PoolEntrySnapshot> drops,
            IReadOnlyList<DropRule> rules = null)
        {
            if (drops == null)
                throw new ArgumentNullException("drops");

            Id = id ?? string.Empty;
            Name = name ?? string.Empty;
            MonsterName = monsterName ?? string.Empty;

            var copy = new PoolEntrySnapshot[drops.Count];
            for (int i = 0; i < copy.Length; i++)
                copy[i] = drops[i];
            Drops = copy;

            var ruleCopy = new DropRule[copy.Length];
            for (int i = 0; i < ruleCopy.Length; i++)
                ruleCopy[i] = rules != null && i < rules.Count && rules[i] != null ? rules[i] : DropRule.None;
            Rules = ruleCopy;
        }

        public string Id { get; }
        public string Name { get; }
        public string MonsterName { get; }
        public IReadOnlyList<PoolEntrySnapshot> Drops { get; }

        // Warunki dropów, tyle samo elementów co Drops.
        public IReadOnlyList<DropRule> Rules { get; }
    }

    // Ręcznie ustawiona pula dla dokładnie takiego zestawu materiałów (kolejność bez znaczenia).
    public sealed class CombinationSnapshot
    {
        public CombinationSnapshot(IReadOnlyList<string> materialIds, IReadOnlyList<PoolEntrySnapshot> drops)
        {
            if (materialIds == null)
                throw new ArgumentNullException("materialIds");
            if (drops == null)
                throw new ArgumentNullException("drops");

            var ids = new string[materialIds.Count];
            for (int i = 0; i < ids.Length; i++)
                ids[i] = materialIds[i] ?? string.Empty;
            MaterialIds = ids;

            var copy = new PoolEntrySnapshot[drops.Count];
            for (int i = 0; i < copy.Length; i++)
                copy[i] = drops[i];
            Drops = copy;
        }

        public IReadOnlyList<string> MaterialIds { get; }
        public IReadOnlyList<PoolEntrySnapshot> Drops { get; }
    }

    // Migawka ustawień materiałów jednej statuy. Dzięki niej testy nie potrzebują obiektów ScriptableObject.
    public sealed class MaterialConfig
    {
        // Ile sztuk (łącznie) można włożyć naraz, gdy ustawienia tego nie określają.
        public const int DefaultMaxPieces = 10;

        public MaterialConfig(string statueId, string statueName, int maxMaterials, int drawsPerMaterial,
            IReadOnlyList<MaterialSnapshot> materials, IReadOnlyList<CombinationSnapshot> combinations,
            int maxPieces = DefaultMaxPieces)
        {
            if (materials == null)
                throw new ArgumentNullException("materials");
            if (combinations == null)
                throw new ArgumentNullException("combinations");

            StatueId = statueId ?? string.Empty;
            StatueName = statueName ?? string.Empty;
            MaxMaterials = maxMaterials < 1 ? 1 : maxMaterials;
            DrawsPerMaterial = drawsPerMaterial < 1 ? 1 : drawsPerMaterial;
            MaxPieces = maxPieces < 1 ? 1 : maxPieces;

            var materialCopy = new MaterialSnapshot[materials.Count];
            for (int i = 0; i < materialCopy.Length; i++)
                materialCopy[i] = materials[i];
            Materials = materialCopy;

            var combinationCopy = new CombinationSnapshot[combinations.Count];
            for (int i = 0; i < combinationCopy.Length; i++)
                combinationCopy[i] = combinations[i];
            Combinations = combinationCopy;
        }

        public string StatueId { get; }
        public string StatueName { get; }

        // Ile różnych materiałów można włożyć naraz.
        public int MaxMaterials { get; }

        // Ile sztuk wszystkich materiałów razem można włożyć naraz (np. 5 jednego albo po 5 z dwóch).
        public int MaxPieces { get; }

        // Ile losowań przypada na każdą włożoną sztukę materiału.
        public int DrawsPerMaterial { get; }

        public IReadOnlyList<MaterialSnapshot> Materials { get; }
        public IReadOnlyList<CombinationSnapshot> Combinations { get; }

        // Zwraca materiał o danym ID albo null, gdy statua go nie przyjmuje.
        public MaterialSnapshot Find(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;

            for (int i = 0; i < Materials.Count; i++)
            {
                if (string.Equals(Materials[i].Id, id, StringComparison.Ordinal))
                    return Materials[i];
            }
            return null;
        }
    }
}
