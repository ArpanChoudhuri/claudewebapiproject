using Microsoft.IdentityModel.JsonWebTokens;
using System.Security.Claims;
using System.Text;
using CareFlowAI.Api.DTOs;
using CareFlowAI.Api.Models;
using CareFlowAI.Api.Repositories;
using Microsoft.IdentityModel.Tokens;

namespace CareFlowAI.Api.Services;

public class AuthService : IAuthService
{
    private readonly UserRepository _userRepository;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AuthService> _logger;

    public AuthService(UserRepository userRepository, IConfiguration configuration, ILogger<AuthService> logger)
    {
        _userRepository = userRepository;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<bool> RegisterAsync(RegisterRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            return false;

        var existing = await _userRepository.GetByEmailAsync(request.Email.ToLowerInvariant());
        if (existing is not null)
            return false;

        var user = new AppUser
        {
            Id = Guid.NewGuid().ToString(),
            Email = request.Email.ToLowerInvariant(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            CreatedAt = DateTime.UtcNow.ToString("o")
        };

        await _userRepository.CreateAsync(user);
        _logger.LogInformation("User registered: {Email}", request.Email);
        return true;
    }

    public async Task<LoginResponse?> LoginAsync(LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            return null;

        var user = await _userRepository.GetByEmailAsync(request.Email.ToLowerInvariant());
        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            return null;

        var token = GenerateToken(user);
        _logger.LogInformation("User logged in: {Email}", request.Email);
        return new LoginResponse { Token = token };
    }

    private string GenerateToken(AppUser user)
    {
        var jwtSettings = _configuration.GetSection("Jwt");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["Key"]!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var now = DateTime.UtcNow;

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            }),
            Issuer = jwtSettings["Issuer"],
            Audience = jwtSettings["Audience"],
            NotBefore = now,
            IssuedAt = now,
            Expires = now.AddMinutes(int.Parse(jwtSettings["ExpiryMinutes"]!)),
            SigningCredentials = credentials
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}
