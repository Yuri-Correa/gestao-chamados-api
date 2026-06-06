using GestaoChamados.Domain.Entities;
using GestaoChamados.Domain.Enums;

namespace GestaoChamados.Infrastructure.Seed;

internal static class ClientDocumentCatalog
{
    public static readonly (ClientDocumentType Type, string Number, string Organization) Acme =
        (ClientDocumentType.Cnpj, "12.345.678/0001-90", "Acme Serviços Ltda");

    public static readonly (ClientDocumentType Type, string Number, string Organization) Beta =
        (ClientDocumentType.Cnpj, "98.765.432/0001-10", "Beta Comércio SA");

    public static readonly (ClientDocumentType Type, string Number, string Organization) Silva =
        (ClientDocumentType.Cpf, "123.456.789-00", "João Silva ME");

    public static void Apply(User user, (ClientDocumentType Type, string Number, string Organization) doc)
    {
        user.ClientDocumentType = doc.Type;
        user.ClientDocumentNumber = doc.Number;
        user.OrganizationName = doc.Organization;
    }
}
