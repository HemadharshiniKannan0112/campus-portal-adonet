using CampusPortal.Api.DTOs;
using CampusPortal.Api.Exceptions;
using CampusPortal.Api.Models;
using CampusPortal.Api.Repositories;

namespace CampusPortal.Api.Services;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request);
    Task<AuthResponse> LoginAsync(LoginRequest request);
    Task<UserDto> GetProfileAsync(int userId);
}

/// <summary>Registration and login. Authentication verifies identity; the designation decides the role.</summary>
public class AuthService : IAuthService
{
    private readonly IUserRepository _users;
    private readonly IPasswordHasher _hasher;
    private readonly ITokenService _tokens;

    public AuthService(IUserRepository users, IPasswordHasher hasher, ITokenService tokens)
    {
        _users = users;
        _hasher = hasher;
        _tokens = tokens;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var designation = Roles.Normalise(request.Designation);
        if (designation is null)
            throw new BadRequestException("Designation must be either 'Student' or 'Teacher'.");

        if (request.DateOfBirth is null)
            throw new BadRequestException("Date of birth is required.");
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (request.DateOfBirth.Value >= today)
            throw new BadRequestException("Date of birth must be in the past.");
        if (request.DateOfBirth.Value < today.AddYears(-100))
            throw new BadRequestException("Please enter a realistic date of birth.");

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8
            || !request.Password.Any(char.IsLetter) || !request.Password.Any(char.IsDigit))
            throw new BadRequestException("Password must be at least 8 characters and contain letters and numbers.");

        var email = request.Email.Trim().ToLowerInvariant();
        if (await _users.EmailExistsAsync(email))
            throw new ConflictException("An account with this email already exists.");

        var user = new User
        {
            FullName = request.FullName.Trim(),
            DateOfBirth = request.DateOfBirth.Value,
            Designation = designation,
            Email = email,
            PasswordHash = _hasher.Hash(request.Password),
            CreatedAt = DateTime.UtcNow
        };
        try
        {
            user.UserId = await _users.AddAsync(user);
        }
        catch (DataAccess.DataAccessException ex) when (ex.IsDuplicateKey)
        {
            // Two registrations with the same email at the same moment: UQ_Users_Email wins.
            throw new ConflictException("An account with this email already exists.");
        }
        return BuildResponse(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var email = (request.Email ?? string.Empty).Trim().ToLowerInvariant();
        var user = await _users.GetByEmailAsync(email);

        if (user is null || !_hasher.Verify(request.Password ?? string.Empty, user.PasswordHash))
            throw new UnauthorizedException("Invalid email or password.");

        return BuildResponse(user);
    }

    public async Task<UserDto> GetProfileAsync(int userId)
    {
        var user = await _users.GetByIdAsync(userId) ?? throw new NotFoundException("User not found.");
        return user.ToDto();
    }

    private AuthResponse BuildResponse(User user)
    {
        var (token, expires) = _tokens.CreateToken(user);
        return new AuthResponse { Token = token, ExpiresAt = expires, User = user.ToDto() };
    }
}
