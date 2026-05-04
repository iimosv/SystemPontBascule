using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using WB.Application.Interfaces;
using WB.Domain.Entities;

namespace WB.Infrastructure.Services;

// 👉 Génère les tokens JWT pour l'authentification.
//    Un JWT token contient des "claims" (affirmations) sur l'utilisateur :
//    son identifiant, son rôle, son pont bascule assigné, etc.
public class TokenService : ITokenService
{
    private readonly IConfiguration _config;

    public TokenService(IConfiguration config)
    {
        _config = config;
    }

    public string GenerateToken(AppUser user, string role)
    {
        // Récupérer la clé secrète depuis appsettings.json
        // ⚠️ Cette clé doit être longue (32+ caractères) et secrète !
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));

        // Les "claims" = informations packagées dans le token
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name,           user.UserName ?? string.Empty),
            new(ClaimTypes.Role,           role),   // 👉 Le rôle pour RBAC
            new("FullName",                user.FullName),
            new("WeighBridgeId",           user.WeighBridgeId),
        };

        // Durée de validité : 8 heures (une journée de travail)
        var expires = DateTime.UtcNow.AddHours(8);

        // Créer et signer le token
        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: expires,
            signingCredentials: new SigningCredentials(
                key, SecurityAlgorithms.HmacSha256)
        );

        // Retourner le token sous forme de chaîne encodée
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}