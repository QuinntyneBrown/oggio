using Oggio.Domain;
namespace Oggio.Application.Households;

public record Session(Journey State, bool Created);
