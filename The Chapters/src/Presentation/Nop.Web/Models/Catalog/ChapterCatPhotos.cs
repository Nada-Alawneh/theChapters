namespace Nop.Web.Models.Catalog;

public sealed record ChapterCatPhoto(string Id, string Caption, string ArabicCaption, int Width = 1448, int Height = 1086)
{
    public string AssetPath => $"~/Themes/TheChapters/Content/images/cats/{Id}.jpg";
    public string GetCaption(bool arabic) => arabic ? ArabicCaption : Caption;
}

public static class ChapterCatPhotos
{
    public static ChapterCatPhoto Hero { get; } = new("chapters-hero", "Silver Persian Chinchilla resting on a sage cushion", "قطّة شانسيلا فضّية على وسادة خضراء", 1536, 1024);

    private static readonly IReadOnlyDictionary<int, ChapterCatPhoto> Photos = new Dictionary<int, ChapterCatPhoto>
    {
        [1] = new("chapter-new-beginning", "Scottish Fold · 10 weeks", "سكوتش فولد · ١٠ أسابيع"),
        [2] = new("chapter-growing-up", "Golden British Shorthair · 6 months", "بريتش شورت هير ذهبية · ٦ أشهر"),
        [3] = new("chapter-cozy-days-qatayef", "Qatayef 🤍", "قطايف 🤍"),
        [4] = new("chapter-forever-story", "Blue-point Ragdoll · 10 years", "راغدول · ١٠ سنين")
    };

    public static ChapterCatPhoto ForChapter(int categoryId) => Photos.GetValueOrDefault(categoryId);
}
