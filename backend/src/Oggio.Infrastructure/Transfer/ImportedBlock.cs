using Oggio.Domain;
namespace Oggio.Infrastructure.Transfer;

/// <summary>Imported listings that share one source observation. A feed row can hold several.</summary>
public sealed record ImportedBlock(string Source, DateTimeOffset CheckedAt, DateTimeOffset? GeneratedAt, Listing[] Listings);
