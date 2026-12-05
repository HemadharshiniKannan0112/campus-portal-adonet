/* =====================================================================
   Campus Portal — ADO.NET edition
   Script 01: database, tables, constraints, indexes and view.

   Run order (SSMS: open each file and press F5, or use sqlcmd):
     01_CreateDatabase.sql   -> this file
     02_StoredProcedures.sql -> stored procedures called through SqlCommand
     03_SeedData.sql         -> departments, demo accounts, courses
     04_SampleQueries.sql    -> optional: joins, subqueries, aggregates

   Design (3rd normal form):
     Users (1) ──< Courses >── (1) Departments
       - a Teacher (User) creates many Courses
       - a Department offers many Courses
   ===================================================================== */

IF DB_ID(N'CampusPortalAdoNetDb') IS NULL
BEGIN
    CREATE DATABASE CampusPortalAdoNetDb;
END
GO

USE CampusPortalAdoNetDb;
GO

/* ---------- Drop existing objects (makes the script re-runnable) ---------- */
IF OBJECT_ID(N'dbo.vw_CourseDetails', N'V') IS NOT NULL DROP VIEW dbo.vw_CourseDetails;
IF OBJECT_ID(N'dbo.Courses', N'U')     IS NOT NULL DROP TABLE dbo.Courses;
IF OBJECT_ID(N'dbo.Departments', N'U') IS NOT NULL DROP TABLE dbo.Departments;
IF OBJECT_ID(N'dbo.Users', N'U')       IS NOT NULL DROP TABLE dbo.Users;
GO

/* ---------- Users: Students and Teachers ---------- */
CREATE TABLE dbo.Users
(
    UserId        INT            IDENTITY(1,1) NOT NULL,
    FullName      NVARCHAR(100)  NOT NULL,
    DateOfBirth   DATE           NOT NULL,
    Designation   NVARCHAR(20)   NOT NULL,          -- 'Student' | 'Teacher'  (= role)
    Email         NVARCHAR(150)  NOT NULL,          -- used to log in
    PasswordHash  NVARCHAR(255)  NOT NULL,          -- BCrypt hash, never plain text
    CreatedAt     DATETIME2      NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_Users PRIMARY KEY (UserId),
    CONSTRAINT UQ_Users_Email UNIQUE (Email),
    CONSTRAINT CK_Users_Designation CHECK (Designation IN (N'Student', N'Teacher'))
);
GO

/* ---------- Departments ---------- */
CREATE TABLE dbo.Departments
(
    DepartmentId  INT            IDENTITY(1,1) NOT NULL,
    Code          NVARCHAR(10)   NOT NULL,
    Name          NVARCHAR(100)  NOT NULL,
    Description   NVARCHAR(300)  NULL,
    CONSTRAINT PK_Departments PRIMARY KEY (DepartmentId),
    CONSTRAINT UQ_Departments_Code UNIQUE (Code),
    CONSTRAINT UQ_Departments_Name UNIQUE (Name)
);
GO

/* ---------- Courses (the records Teachers manage) ---------- */
CREATE TABLE dbo.Courses
(
    CourseId         INT             IDENTITY(1,1) NOT NULL,
    CourseCode       NVARCHAR(20)    NOT NULL,
    Title            NVARCHAR(150)   NOT NULL,
    Description      NVARCHAR(1000)  NULL,
    Credits          INT             NOT NULL,
    Capacity         INT             NOT NULL,
    InstructorName   NVARCHAR(100)   NOT NULL,
    StartDate        DATE            NOT NULL,
    DepartmentId     INT             NOT NULL,
    CreatedByUserId  INT             NULL,
    CreatedAt        DATETIME2       NOT NULL CONSTRAINT DF_Courses_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt        DATETIME2       NULL,
    CONSTRAINT PK_Courses PRIMARY KEY (CourseId),
    CONSTRAINT UQ_Courses_CourseCode UNIQUE (CourseCode),
    CONSTRAINT CK_Courses_Credits  CHECK (Credits  BETWEEN 1 AND 10),
    CONSTRAINT CK_Courses_Capacity CHECK (Capacity BETWEEN 1 AND 500),
    CONSTRAINT FK_Courses_Departments FOREIGN KEY (DepartmentId)
        REFERENCES dbo.Departments (DepartmentId) ON DELETE NO ACTION,
    CONSTRAINT FK_Courses_Users_CreatedBy FOREIGN KEY (CreatedByUserId)
        REFERENCES dbo.Users (UserId) ON DELETE SET NULL
);
GO

CREATE INDEX IX_Courses_DepartmentId    ON dbo.Courses (DepartmentId);
CREATE INDEX IX_Courses_CreatedByUserId ON dbo.Courses (CreatedByUserId);
GO

/* ---------- View: every course joined with its department and creator ---------- */
CREATE VIEW dbo.vw_CourseDetails
AS
SELECT  c.CourseId, c.CourseCode, c.Title, c.Description, c.Credits, c.Capacity,
        c.InstructorName, c.StartDate, c.DepartmentId, c.CreatedByUserId,
        c.CreatedAt, c.UpdatedAt,
        d.Code      AS DepartmentCode,
        d.Name      AS DepartmentName,
        u.FullName  AS CreatedBy
FROM    dbo.Courses     AS c
INNER JOIN dbo.Departments AS d ON d.DepartmentId = c.DepartmentId
LEFT  JOIN dbo.Users       AS u ON u.UserId       = c.CreatedByUserId;
GO

PRINT 'CampusPortalAdoNetDb schema created.';
GO
