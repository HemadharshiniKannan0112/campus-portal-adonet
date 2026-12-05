using CampusPortal.Api.DataAccess;
using CampusPortal.Api.DTOs;
using CampusPortal.Api.Exceptions;
using CampusPortal.Api.Models;
using CampusPortal.Api.Repositories;
using CampusPortal.Api.Services;
using Moq;

namespace CampusPortal.Api.Tests;

/// <summary>
/// Unit tests for CourseService (Create, Read, Update, Delete).
/// The ADO.NET Data Access Layer (ICourseRepository / IDepartmentRepository) is mocked with Moq,
/// so the tests never open a SqlConnection. Every test follows Arrange-Act-Assert.
/// </summary>
public class CourseServiceTests
{
    private readonly Mock<ICourseRepository> _courseRepo = new();
    private readonly Mock<IDepartmentRepository> _deptRepo = new();
    private readonly CourseService _sut;

    public CourseServiceTests()
    {
        _deptRepo.Setup(r => r.ExistsAsync(1)).ReturnsAsync(true);
        _sut = new CourseService(_courseRepo.Object, _deptRepo.Object);
    }

    // ---------- Read ----------

    [Fact]
    public async Task GetAllAsync_ReturnsMappedCourses_WithDepartmentName()
    {
        // Arrange
        _courseRepo.Setup(r => r.GetAllAsync(null, null))
                   .ReturnsAsync(new List<Course> { TestData.Course(1, "CSE101"), TestData.Course(2, "CSE210") });

        // Act
        var result = await _sut.GetAllAsync();

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Equal("CSE101", result[0].CourseCode);
        Assert.Equal("Computer Science & Engineering", result[0].DepartmentName);
        Assert.Equal("CSE", result[0].DepartmentCode);
    }

    [Fact]
    public async Task GetAllAsync_PassesSearchAndDepartmentFilterToRepository()
    {
        _courseRepo.Setup(r => r.GetAllAsync("data", 1)).ReturnsAsync(new List<Course> { TestData.Course(2, "CSE210") });

        var result = await _sut.GetAllAsync("data", 1);

        Assert.Single(result);
        _courseRepo.Verify(r => r.GetAllAsync("data", 1), Times.Once);
    }

    [Fact]
    public async Task GetAllAsync_WhenNoCourses_ReturnsEmptyList()
    {
        _courseRepo.Setup(r => r.GetAllAsync(It.IsAny<string?>(), It.IsAny<int?>())).ReturnsAsync(new List<Course>());

        var result = await _sut.GetAllAsync("nothing-matches");

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetAllAsync_SearchLongerThan100Characters_ThrowsBadRequest()
    {
        await Assert.ThrowsAsync<BadRequestException>(() => _sut.GetAllAsync(new string('x', 101)));
        _courseRepo.Verify(r => r.GetAllAsync(It.IsAny<string?>(), It.IsAny<int?>()), Times.Never);
    }

    [Fact]
    public async Task GetByIdAsync_ExistingId_ReturnsCourse()
    {
        _courseRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(TestData.Course());

        var result = await _sut.GetByIdAsync(1);

        Assert.Equal(1, result.CourseId);
        Assert.Equal("Introduction to Programming", result.Title);
    }

    [Fact]
    public async Task GetByIdAsync_UnknownId_ThrowsNotFound()
    {
        _courseRepo.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Course?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetByIdAsync(99));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task GetByIdAsync_InvalidId_ThrowsBadRequest_AndNeverHitsRepository(int id)
    {
        await Assert.ThrowsAsync<BadRequestException>(() => _sut.GetByIdAsync(id));
        _courseRepo.Verify(r => r.GetByIdAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task GetAllAsync_SqlServerUnavailable_DataAccessExceptionPropagates()
    {
        // SqlException scenario: connection failure / timeout (-2) is not hidden by the service.
        // The middleware turns it into HTTP 503 (see ExceptionMiddlewareTests).
        _courseRepo.Setup(r => r.GetAllAsync(It.IsAny<string?>(), It.IsAny<int?>()))
                   .ThrowsAsync(new DataAccessException("Database error while trying to read courses.", DataAccessException.Timeout));

        var ex = await Assert.ThrowsAsync<DataAccessException>(() => _sut.GetAllAsync());
        Assert.Equal(DataAccessException.Timeout, ex.SqlErrorNumber);
    }

    // ---------- Create ----------

    [Fact]
    public async Task CreateAsync_ValidRequest_SavesCourseWithNormalisedCode()
    {
        // Arrange
        Course? saved = null;
        _courseRepo.Setup(r => r.CodeExistsAsync("CSE330", null)).ReturnsAsync(false);
        _courseRepo.Setup(r => r.AddAsync(It.IsAny<Course>()))
                   .Callback<Course>(c => saved = c)
                   .ReturnsAsync(10);                              // new identity from usp_Course_Insert
        _courseRepo.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(TestData.Course(10, "CSE330"));

        // Act
        var result = await _sut.CreateAsync(TestData.ValidRequest("  cse330 "), createdByUserId: 1);

        // Assert
        Assert.Equal(10, result.CourseId);
        Assert.Equal("CSE330", result.CourseCode);
        Assert.NotNull(saved);
        Assert.Equal("CSE330", saved!.CourseCode);
        Assert.Equal(1, saved.CreatedByUserId);
        _courseRepo.Verify(r => r.AddAsync(It.IsAny<Course>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_BlankDescription_IsStoredAsNull()
    {
        Course? saved = null;
        var request = TestData.ValidRequest();
        request.Description = "   ";
        _courseRepo.Setup(r => r.AddAsync(It.IsAny<Course>())).Callback<Course>(c => saved = c).ReturnsAsync(11);
        _courseRepo.Setup(r => r.GetByIdAsync(11)).ReturnsAsync(TestData.Course(11, "CSE330"));

        await _sut.CreateAsync(request, 1);

        Assert.Null(saved!.Description);
    }

    [Fact]
    public async Task CreateAsync_NullRequest_ThrowsArgumentNullException()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => _sut.CreateAsync(null!, 1));
    }

    [Fact]
    public async Task CreateAsync_DuplicateCode_ThrowsConflict()
    {
        _courseRepo.Setup(r => r.CodeExistsAsync("CSE330", null)).ReturnsAsync(true);

        var ex = await Assert.ThrowsAsync<ConflictException>(() => _sut.CreateAsync(TestData.ValidRequest(), 1));

        Assert.Contains("already exists", ex.Message);
        _courseRepo.Verify(r => r.AddAsync(It.IsAny<Course>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_UnknownDepartment_ThrowsBadRequest()
    {
        var request = TestData.ValidRequest();
        request.DepartmentId = 42;
        _deptRepo.Setup(r => r.ExistsAsync(42)).ReturnsAsync(false);

        await Assert.ThrowsAsync<BadRequestException>(() => _sut.CreateAsync(request, 1));
    }

    [Theory]
    [InlineData(0, 50)]    // credits too low
    [InlineData(11, 50)]   // credits too high
    [InlineData(3, 0)]     // capacity too low
    [InlineData(3, 501)]   // capacity too high
    public async Task CreateAsync_OutOfRangeValues_ThrowsBadRequest(int credits, int capacity)
    {
        var request = TestData.ValidRequest();
        request.Credits = credits;
        request.Capacity = capacity;

        await Assert.ThrowsAsync<BadRequestException>(() => _sut.CreateAsync(request, 1));
        _courseRepo.Verify(r => r.AddAsync(It.IsAny<Course>()), Times.Never);
    }

    [Theory]
    [InlineData("   ")]
    [InlineData("")]
    public async Task CreateAsync_BlankTitle_ThrowsBadRequest(string title)
    {
        var request = TestData.ValidRequest();
        request.Title = title;

        await Assert.ThrowsAsync<BadRequestException>(() => _sut.CreateAsync(request, 1));
    }

    [Fact]
    public async Task CreateAsync_MissingStartDate_ThrowsBadRequest()
    {
        var request = TestData.ValidRequest();
        request.StartDate = null;

        await Assert.ThrowsAsync<BadRequestException>(() => _sut.CreateAsync(request, 1));
    }

    [Fact]
    public async Task CreateAsync_UniqueConstraintViolation_ThrowsConflict()
    {
        // SqlException scenario: UQ_Courses_CourseCode fails (SQL error 2627) because another
        // teacher saved the same code between the check and the insert.
        _courseRepo.Setup(r => r.CodeExistsAsync(It.IsAny<string>(), null)).ReturnsAsync(false);
        _courseRepo.Setup(r => r.AddAsync(It.IsAny<Course>()))
                   .ThrowsAsync(new DataAccessException("duplicate key", DataAccessException.UniqueConstraintViolation));

        await Assert.ThrowsAsync<ConflictException>(() => _sut.CreateAsync(TestData.ValidRequest(), 1));
    }

    [Fact]
    public async Task CreateAsync_ForeignKeyViolation_ThrowsBadRequest()
    {
        // SqlException scenario: FK_Courses_Departments fails (SQL error 547).
        _courseRepo.Setup(r => r.AddAsync(It.IsAny<Course>()))
                   .ThrowsAsync(new DataAccessException("foreign key", DataAccessException.ForeignKeyViolation));

        await Assert.ThrowsAsync<BadRequestException>(() => _sut.CreateAsync(TestData.ValidRequest(), 1));
    }

    // ---------- Update ----------

    [Fact]
    public async Task UpdateAsync_ExistingCourse_SendsNewValuesToRepository()
    {
        Course? sent = null;
        _courseRepo.SetupSequence(r => r.GetByIdAsync(5))
                   .ReturnsAsync(TestData.Course(5, "CSE101"))           // existence check
                   .ReturnsAsync(new Course { CourseId = 5, CourseCode = "CSE330", Title = "Cloud Computing" }); // read back
        _courseRepo.Setup(r => r.CodeExistsAsync("CSE330", 5)).ReturnsAsync(false);
        _courseRepo.Setup(r => r.UpdateAsync(It.IsAny<Course>())).Callback<Course>(c => sent = c).ReturnsAsync(true);

        var result = await _sut.UpdateAsync(5, TestData.ValidRequest());

        Assert.Equal("Cloud Computing", result.Title);
        Assert.Equal(5, sent!.CourseId);
        Assert.Equal("CSE330", sent.CourseCode);
        Assert.Equal(3, sent.Credits);
    }

    [Fact]
    public async Task UpdateAsync_UnknownCourse_ThrowsNotFound()
    {
        _courseRepo.Setup(r => r.GetByIdAsync(77)).ReturnsAsync((Course?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.UpdateAsync(77, TestData.ValidRequest()));
        _courseRepo.Verify(r => r.UpdateAsync(It.IsAny<Course>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_RowDeletedMeanwhile_ThrowsNotFound()
    {
        // Edge case: the stored procedure reports 0 rows affected.
        _courseRepo.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(TestData.Course(5));
        _courseRepo.Setup(r => r.UpdateAsync(It.IsAny<Course>())).ReturnsAsync(false);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.UpdateAsync(5, TestData.ValidRequest()));
    }

    [Fact]
    public async Task UpdateAsync_CodeUsedByAnotherCourse_ThrowsConflict()
    {
        _courseRepo.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(TestData.Course(5));
        _courseRepo.Setup(r => r.CodeExistsAsync("CSE330", 5)).ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(() => _sut.UpdateAsync(5, TestData.ValidRequest()));
        _courseRepo.Verify(r => r.UpdateAsync(It.IsAny<Course>()), Times.Never);
    }

    // ---------- Delete ----------

    [Fact]
    public async Task DeleteAsync_ExistingCourse_CallsRepositoryDelete()
    {
        _courseRepo.Setup(r => r.DeleteAsync(3)).ReturnsAsync(true);

        await _sut.DeleteAsync(3);

        _courseRepo.Verify(r => r.DeleteAsync(3), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_UnknownCourse_ThrowsNotFound()
    {
        _courseRepo.Setup(r => r.DeleteAsync(It.IsAny<int>())).ReturnsAsync(false);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.DeleteAsync(123));
    }

    [Fact]
    public async Task DeleteAsync_InvalidId_ThrowsBadRequest()
    {
        await Assert.ThrowsAsync<BadRequestException>(() => _sut.DeleteAsync(0));
        _courseRepo.Verify(r => r.DeleteAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_DatabaseError_ExceptionPropagates()
    {
        _courseRepo.Setup(r => r.DeleteAsync(3))
                   .ThrowsAsync(new DataAccessException("Database error while trying to delete the course.", 1205)); // deadlock

        var ex = await Assert.ThrowsAsync<DataAccessException>(() => _sut.DeleteAsync(3));
        Assert.Equal(1205, ex.SqlErrorNumber);
    }
}
