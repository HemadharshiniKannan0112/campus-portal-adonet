/* =====================================================================
   Campus Portal — ADO.NET edition
   Script 03: seed data (departments, demo accounts, courses).

   Demo accounts (passwords are stored as BCrypt hashes):
     teacher@campus.edu / Teacher@123
     student@campus.edu / Student@123
   ===================================================================== */
USE CampusPortalAdoNetDb;
GO

SET NOCOUNT ON;

INSERT INTO dbo.Departments (Code, Name, Description) VALUES
 (N'CSE', N'Computer Science & Engineering', N'Programming, algorithms, systems and software engineering.'),
 (N'MTH', N'Mathematics',                    N'Pure and applied mathematics, statistics and modelling.'),
 (N'PHY', N'Physics',                        N'Classical, quantum and applied physics.'),
 (N'BUS', N'Business Administration',        N'Management, finance, marketing and entrepreneurship.'),
 (N'ENG', N'English & Communication',        N'Literature, technical writing and professional communication.');

INSERT INTO dbo.Users (FullName, DateOfBirth, Designation, Email, PasswordHash) VALUES
 (N'Dr. Meera Raman', '1982-04-12', N'Teacher', N'teacher@campus.edu', N'$2a$11$QFSAUNnd4CmK0OmVRjv/Ae.9xZfednwy9MSlIBJqkAPTRbapxZzxS'),
 (N'Arjun Kumar',     '2004-09-03', N'Student', N'student@campus.edu', N'$2a$11$8EJBW9WFo.7anst9dI4GPeIwg2/ivmjO1poamzU9I8Ti32w7ttJFS');

DECLARE @teacher INT = (SELECT UserId FROM dbo.Users WHERE Email = N'teacher@campus.edu');

-- Subqueries look up the department keys by code, so the script does not depend on identity values.
INSERT INTO dbo.Courses (CourseCode, Title, Description, Credits, Capacity, InstructorName, StartDate, DepartmentId, CreatedByUserId) VALUES
 (N'CSE101', N'Introduction to Programming',   N'Fundamentals of programming using C#: variables, control flow, methods and OOP basics.', 4, 120, N'Dr. Meera Raman',   '2027-01-11', (SELECT DepartmentId FROM dbo.Departments WHERE Code = N'CSE'), @teacher),
 (N'CSE210', N'Database Management Systems',   N'ER modelling, normalization, SQL joins and subqueries, transactions and indexing.',     4,  90, N'Prof. Sanjay Iyer', '2027-01-12', (SELECT DepartmentId FROM dbo.Departments WHERE Code = N'CSE'), @teacher),
 (N'CSE320', N'Web Application Development',   N'Building RESTful services with ASP.NET Core Web API and single-page apps with AngularJS.', 3,  60, N'Dr. Meera Raman',   '2027-01-14', (SELECT DepartmentId FROM dbo.Departments WHERE Code = N'CSE'), @teacher),
 (N'MTH150', N'Discrete Mathematics',          N'Logic, sets, relations, combinatorics and graph theory for computing.',                 3, 100, N'Dr. Kavya Nair',    '2027-01-13', (SELECT DepartmentId FROM dbo.Departments WHERE Code = N'MTH'), @teacher),
 (N'PHY110', N'Engineering Physics',           N'Mechanics, waves, optics and an introduction to modern physics.',                       4, 110, N'Prof. Rahul Menon', '2027-01-15', (SELECT DepartmentId FROM dbo.Departments WHERE Code = N'PHY'), @teacher),
 (N'BUS205', N'Principles of Management',      N'Planning, organising, leading and controlling in modern organisations.',                3,  80, N'Ms. Priya Shah',    '2027-01-18', (SELECT DepartmentId FROM dbo.Departments WHERE Code = N'BUS'), @teacher),
 (N'ENG120', N'Technical Communication',       N'Professional writing, presentations and documentation for engineers.',                  2,  70, N'Mr. David Joseph',  '2027-01-19', (SELECT DepartmentId FROM dbo.Departments WHERE Code = N'ENG'), @teacher);

PRINT 'Seed data inserted.';
GO
