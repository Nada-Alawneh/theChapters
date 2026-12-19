namespace Nop.Web.Models.Customer;

public sealed record AdoptableCat(string Id, string Name, string ArabicName, string Breed, string ArabicBreed,
    int AgeMonths, string Photo, string Description, string ArabicDescription,
    string PortraitPosition = null);

public enum AdoptionStatus
{
    Pending,
    Approved,
    Rejected,
    Shipped
}

public sealed record AdoptionPledge(string CatId, string Signature, DateTimeOffset SignedAtUtc, string Version,
    AdoptionStatus Status = AdoptionStatus.Pending, DateTimeOffset? ReviewedAtUtc = null, int? ReviewedBy = null,
    string Language = null, AdoptionDelivery Delivery = null, string Oath = null, DateTimeOffset? ShippedAtUtc = null);

public sealed record AdoptionDelivery(string City, string Address, string Phone);

public sealed record AdoptionAddress(int Id, string Label);

public sealed record CustomerAdoptionRequest(AdoptableCat Cat, AdoptionPledge Pledge);

public sealed record ChapterAdoptionPage(IReadOnlyList<AdoptableCat> Cats, AdoptableCat Selected = null,
    AdoptionPledge Pledge = null, string Error = null, bool Purred = false,
    IReadOnlyList<AdoptionAddress> Addresses = null, int AddressId = 0, string Oath = null, bool Met = false);

public sealed class AdoptionPledgeForm
{
    public string CatId { get; set; }
    public int AddressId { get; set; }
    public string Oath { get; set; }
}
