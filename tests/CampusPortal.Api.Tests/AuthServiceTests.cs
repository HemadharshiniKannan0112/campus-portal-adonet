using CampusPortal.Api.DataAccess;
using CampusPortal.Api.DTOs;
using CampusPortal.Api.Exceptions;
using CampusPortal.Api.Models;
using CampusPortal.Api.Repositories;
using CampusPortal.Api.Services;
using Moq;

namespace CampusPortal.Api.Tests;

public class AuthServiceTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly Mock<ITokenService> _tokens = new();
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        _tokens.Setup(t => t.CreateToken(It.IsAny<User>())).Returns(("jwt-token", DateTime.UtcNow.AddHours(2)));
        _hasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hashed");
        _sut = new AuthService(_users.Object, _hasher.Object, _tokens.Object);
    }

    private static RegisterRequest NewRegistration(string designation = "Teacher") => new()
    {
        FullName = "Anita Desai",
        DateOfBirth = new DateOnly(1990, 5, 20),
        Designation = designation,
        Email = "Anita@Campus.edu",
        Password = "Secret123"
    };

    [Theory]
    [InlineData("Teacher", "Teacher")]
    [InlineData("student", "Student")]
    public async Task RegisterAsync_ValidRequest_StoresHashedPasswordAndReturnsToken(string input, string expected)
    {
        User? stored = null;
        _users.Setup(u => u.EmailExistsAsync("anita@campus.edu")).ReturnsAsync(false);
        _users.Setup(u => u.AddAsync(It.IsAny<User>())).Callback<User>(u => stored = u)
              .ReturnsAsync(3);   // new identity value returned by usp_User_Register

        var result = await _sut.RegisterAsync(NewRegistration(input));

        Assert.Equal("jwt-token", result.Token);
        Assert.Equal(expected, result.User.Designation);
        Assert.Equal(expected, stored!.Designation);
        Assert.Equal("anita@campus.edu", stored!.Email);
        Assert.Equal("hashed", stored.PasswordHash);         // never the plain-text password
        Assert.NotEqual("Secret123", stored.PasswordHash);
    }

    [Fact]
    public async Task RegisterAsync_DuplicateEmail_ThrowsConflict()
    {
        _users.Setup(u => u.EmailExistsAsync(It.IsAny<string>())).ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(() => _sut.RegisterAsync(NewRegistration()));
    }

    [Fact]
    public async Task RegisterAsync_UniqueEmailViolationFromSqlServer_ThrowsConflict()
    {
        // SqlException scenario: the email check passed, but another request inserted the same email first,
        // so UQ_Users_Email fails (SQL error 2627). The DAL wraps it in DataAccessException.
        _users.Setup(u => u.EmailExistsAsync(It.IsAny<string>())).ReturnsAsync(false);
        _users.Setup(u => u.AddAsync(It.IsAny<User>()))
              .ThrowsAsync(new DataAccessException("duplicate", DataAccessException.UniqueConstraintViolation));

        await Assert.ThrowsAsync<ConflictException>(() => _sut.RegisterAsync(NewRegistration()));
    }

    [Theory]
    [InlineData("Admin")]
    [InlineData("")]
    public async Task RegisterAsync_InvalidDesignation_ThrowsBadRequest(string designation)
    {
        await Assert.ThrowsAsync<BadRequestException>(() => _sut.RegisterAsync(NewRegistration(designation)));
    }

    [Fact]
    public async Task RegisterAsync_FutureDateOfBirth_ThrowsBadRequest()
    {
        var request = NewRegistration();
        request.DateOfBirth = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10));

        await Assert.ThrowsAsync<BadRequestException>(() => _sut.RegisterAsync(request));
    }

    [Fact]
    public async Task RegisterAsync_WeakPassword_ThrowsBadRequest()
    {
        var request = NewRegistration();
        request.Password = "onlyletters";

        await Assert.ThrowsAsync<BadRequestException>(() => _sut.RegisterAsync(request));
    }

    [Fact]
    public async Task LoginAsync_CorrectCredentials_ReturnsToken()
    {
        var user = new User { UserId = 1, Email = "teacher@campus.edu", PasswordHash = "hash", Designation = Roles.Teacher, FullName = "T" };
        _users.Setup(u => u.GetByEmailAsync("teacher@campus.edu")).ReturnsAsync(user);
        _hasher.Setup(h => h.Verify("Teacher@123", "hash")).Returns(true);

        var result = await _sut.LoginAsync(new LoginRequest { Email = " Teacher@Campus.edu ", Password = "Teacher@123" });

        Assert.Equal("jwt-token", result.Token);
        Assert.Equal("Teacher", result.User.Designation);
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_ThrowsUnauthorized()
    {
        var user = new User { Email = "teacher@campus.edu", PasswordHash = "hash" };
        _users.Setup(u => u.GetByEmailAsync(It.IsAny<string>())).ReturnsAsync(user);
        _hasher.Setup(h => h.Verify(It.IsAny<string>(), It.IsAny<string>())).Returns(false);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            _sut.LoginAsync(new LoginRequest { Email = "teacher@campus.edu", Password = "wrong" }));
    }

    [Fact]
    public async Task LoginAsync_UnknownEmail_ThrowsUnauthorized()
    {
        _users.Setup(u => u.GetByEmailAsync(It.IsAny<string>())).ReturnsAsync((User?)null);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            _sut.LoginAsync(new LoginRequest { Email = "nobody@campus.edu", Password = "x" }));
    }

    [Fact]
    public async Task LoginAsync_NullRequest_ThrowsArgumentNullException()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => _sut.LoginAsync(null!));
    }
}
