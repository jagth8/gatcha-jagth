namespace StatuaNagrod
{
    // Ile sztuk jednego materiału gracz wkłada do statuy (np. Łuska Smoka ×5).
    public readonly struct MaterialStack
    {
        public MaterialStack(string materialId, int count)
        {
            MaterialId = materialId ?? string.Empty;
            Count = count;
        }

        public string MaterialId { get; }
        public int Count { get; }
    }
}
