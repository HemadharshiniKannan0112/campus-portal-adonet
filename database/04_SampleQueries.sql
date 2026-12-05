/* =====================================================================
   Campus Portal — sample queries for SSMS practice
   (joins, subqueries, aggregates, the view)
   ===================================================================== */
USE CampusPortalAdoNetDb;
GO

-- 1. INNER JOIN: every course with its department name
SELECT c.CourseCode, c.Title, d.Name AS Department
FROM dbo.Courses c
INNER JOIN dbo.Departments d ON d.DepartmentId = c.DepartmentId
ORDER BY d.Name, c.CourseCode;

-- 2. LEFT JOIN + GROUP BY: course count per department (departments with no courses show 0)
SELECT d.Code, d.Name, COUNT(c.CourseId) AS CourseCount, ISNULL(SUM(c.Credits), 0) AS TotalCredits
FROM dbo.Departments d
LEFT JOIN dbo.Courses c ON c.DepartmentId = d.DepartmentId
GROUP BY d.Code, d.Name
ORDER BY CourseCount DESC;

-- 3. Subquery: courses with more credits than the average
SELECT CourseCode, Title, Credits
FROM dbo.Courses
WHERE Credits > (SELECT AVG(CAST(Credits AS DECIMAL(5,2))) FROM dbo.Courses);

-- 4. Correlated subquery: the largest course (by capacity) in each department
SELECT c.CourseCode, c.Title, c.Capacity, c.DepartmentId
FROM dbo.Courses c
WHERE c.Capacity = (SELECT MAX(c2.Capacity) FROM dbo.Courses c2 WHERE c2.DepartmentId = c.DepartmentId);

-- 5. EXISTS: teachers who have created at least one course
SELECT u.FullName, u.Email
FROM dbo.Users u
WHERE u.Designation = N'Teacher'
  AND EXISTS (SELECT 1 FROM dbo.Courses c WHERE c.CreatedByUserId = u.UserId);

-- 6. The view
SELECT * FROM dbo.vw_CourseDetails ORDER BY StartDate;

-- 7. Users per designation (role)
SELECT Designation, COUNT(*) AS Users FROM dbo.Users GROUP BY Designation;
