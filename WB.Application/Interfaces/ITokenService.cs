using WB.Domain.Entities;

namespace WB.Application.Interfaces;

public interface ITokenService
{
    // Génère un JWT token pour un utilisateur
    string GenerateToken(AppUser user, string role);
}