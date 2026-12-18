using BarberBillingApi.Domain;

namespace BarberBillingApi.Security;

// Uma instância por requisição, preenchida após a validação do JWT e da conta.
public sealed class CurrentUser
{
    private User? account;
    public User Account => account ?? throw new InvalidOperationException("Usuário não autenticado.");
    internal void Set(User authenticated) => account = authenticated;
}
