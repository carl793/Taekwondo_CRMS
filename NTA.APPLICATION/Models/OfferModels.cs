using NTA.APPLICATION.Common;

namespace NTA.APPLICATION.Models;

/// <summary>A promo a person may use; <paramref name="MembershipOnly"/> hides it for other charges.</summary>
public sealed record OfferChoice(Guid PromoId, string Label, bool MembershipOnly)
{
    public static List<ListOption> For(IEnumerable<OfferChoice> choices, bool membershipCharge) =>
        ListOption.WithAll(choices.Where(c => membershipCharge || !c.MembershipOnly).Select(c => new ListOption(c.PromoId, c.Label)).ToList(), "No discount");
}
