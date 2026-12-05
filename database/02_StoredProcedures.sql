/* =====================================================================
   Campus Portal — ADO.NET edition
   Script 02: stored procedures.

   The Data Access Layer (src/CampusPortal.Api/DataAccess) calls these with
   SqlCommand (CommandType.StoredProcedure) and SqlParameter objects, so every
   value is sent as a parameter and never concatenated into SQL text.
   ===================================================================== */
USE CampusPortalAdoNetDb;
GO

/* ------------------------------ Courses ------------------------------ */

-- Read all courses (optionally filtered). Used with SqlDataReader.
CREATE OR ALTER PROCEDURE dbo.usp_Course_GetAll
    @Search       NVARCHAR(100) = NULL,
    @DepartmentId INT           = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  CourseId, CourseCode, Title, Description, Credits, Capacity, InstructorName,
            StartDate, DepartmentId, CreatedByUserId, CreatedAt, UpdatedAt,
            DepartmentCode, DepartmentName, CreatedBy
    FROM    dbo.vw_CourseDetails
    WHERE   (@DepartmentId IS NULL OR DepartmentId = @DepartmentId)
      AND   (@Search IS NULL OR @Search = N''
             OR Title          LIKE N'%' + @Search + N'%'
             OR CourseCode     LIKE N'%' + @Search + N'%'
             OR InstructorName LIKE N'%' + @Search + N'%')
    ORDER BY CourseCode;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Course_GetById
    @CourseId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  CourseId, CourseCode, Title, Description, Credits, Capacity, InstructorName,
            StartDate, DepartmentId, CreatedByUserId, CreatedAt, UpdatedAt,
            DepartmentCode, DepartmentName, CreatedBy
    FROM    dbo.vw_CourseDetails
    WHERE   CourseId = @CourseId;
END
GO

-- Insert and return the new identity through an OUTPUT parameter.
CREATE OR ALTER PROCEDURE dbo.usp_Course_Insert
    @CourseCode      NVARCHAR(20),
    @Title           NVARCHAR(150),
    @Description     NVARCHAR(1000) = NULL,
    @Credits         INT,
    @Capacity        INT,
    @InstructorName  NVARCHAR(100),
    @StartDate       DATE,
    @DepartmentId    INT,
    @CreatedByUserId INT = NULL,
    @NewCourseId     INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.Courses (CourseCode, Title, Description, Credits, Capacity, InstructorName,
                             StartDate, DepartmentId, CreatedByUserId)
    VALUES (@CourseCode, @Title, @Description, @Credits, @Capacity, @InstructorName,
            @StartDate, @DepartmentId, @CreatedByUserId);

    SET @NewCourseId = CAST(SCOPE_IDENTITY() AS INT);
END
GO

-- Returns the number of rows changed (0 = course not found).
CREATE OR ALTER PROCEDURE dbo.usp_Course_Update
    @CourseId        INT,
    @CourseCode      NVARCHAR(20),
    @Title           NVARCHAR(150),
    @Description     NVARCHAR(1000) = NULL,
    @Credits         INT,
    @Capacity        INT,
    @InstructorName  NVARCHAR(100),
    @StartDate       DATE,
    @DepartmentId    INT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Courses
    SET    CourseCode     = @CourseCode,
           Title          = @Title,
           Description    = @Description,
           Credits        = @Credits,
           Capacity       = @Capacity,
           InstructorName = @InstructorName,
           StartDate      = @StartDate,
           DepartmentId   = @DepartmentId,
           UpdatedAt      = SYSUTCDATETIME()
    WHERE  CourseId = @CourseId;

    SELECT @@ROWCOUNT AS RowsAffected;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Course_Delete
    @CourseId INT
AS
BEGIN
    SET NOCOUNT ON;

    DELETE FROM dbo.Courses WHERE CourseId = @CourseId;

    SELECT @@ROWCOUNT AS RowsAffected;
END
GO

/* ---------------------------- Departments ---------------------------- */

-- Departments with course statistics (LEFT JOIN + GROUP BY).
-- Read with SqlDataAdapter into a DataSet (disconnected access).
CREATE OR ALTER PROCEDURE dbo.usp_Department_GetAllWithStats
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  d.DepartmentId, d.Code, d.Name, d.Description,
            COUNT(c.CourseId)            AS CourseCount,
            ISNULL(SUM(c.Credits), 0)    AS TotalCredits,
            ISNULL(SUM(c.Capacity), 0)   AS TotalCapacity
    FROM    dbo.Departments AS d
    LEFT JOIN dbo.Courses   AS c ON c.DepartmentId = d.DepartmentId
    GROUP BY d.DepartmentId, d.Code, d.Name, d.Description
    ORDER BY d.Name;
END
GO

/* ------------------------------- Users ------------------------------- */

CREATE OR ALTER PROCEDURE dbo.usp_User_Register
    @FullName     NVARCHAR(100),
    @DateOfBirth  DATE,
    @Designation  NVARCHAR(20),
    @Email        NVARCHAR(150),
    @PasswordHash NVARCHAR(255),
    @NewUserId    INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.Users (FullName, DateOfBirth, Designation, Email, PasswordHash)
    VALUES (@FullName, @DateOfBirth, @Designation, @Email, @PasswordHash);

    SET @NewUserId = CAST(SCOPE_IDENTITY() AS INT);
END
GO

PRINT 'Stored procedures created.';
GO
