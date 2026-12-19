namespace Nop.Web.Models.Customer;

public sealed record CatProfile(string Name, int AgeMonths, string Favorite, string Photo)
{
    public int ChapterId => AgeMonths switch
    {
        < 4 => 1,
        < 12 => 2,
        < 96 => 3,
        _ => 4
    };
}

public sealed class CatProfileForm
{
    public string Name { get; set; }
    public int? AgeMonths { get; set; }
    public string Favorite { get; set; }
    public IFormFile Photo { get; set; }
}

public sealed record CatProfilePage(CatProfile Cat, CatProfileForm Form, string Error = null);
