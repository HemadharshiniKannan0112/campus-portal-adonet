# Campus Portal — **ADO.NET** Full-Stack Web App (ASP.NET Core Web API + SQL Server + AngularJS)

A Windows web application for managing academic course records.
**Teachers** create, update and delete courses; **Students** have read-only access.

| Layer | Technology |
|---|---|
| Backend | ASP.NET Core 9 Web API (controllers), **ADO.NET** (`Microsoft.Data.SqlClient`) — **no ORM** |
| Database | SQL Server / LocalDB, raw SQL + **stored procedures** |
| Frontend | **AngularJS 1.8.3** (`ngRoute`, `$http`, HTTP interceptor), served from the API's `wwwroot` |
| Security | JWT bearer tokens, role-based authorization, BCrypt password hashes |
| Tests | **xUnit + Moq** (backend), **Jasmine + Karma** (frontend, `$httpBackend`) |
| Hosting | IIS Express (local host) or Kestrel |

![Teacher dashboard](docs/screenshots/03-teacher-dashboard.png)

---

## 1. Solution layout

```
CampusPortal-AdoNet/
├── CampusPortal.AdoNet.sln
├── database/
│   ├── 01_CreateDatabase.sql      ← database, tables, keys, CHECK/UNIQUE constraints, indexes, view
│   ├── 02_StoredProcedures.sql    ← usp_Course_*, usp_Department_GetAllWithStats, usp_User_Register
│   ├── 03_SeedData.sql            ← departments, demo accounts (BCrypt hashes), courses
│   └── 04_SampleQueries.sql       ← joins, subqueries, aggregates for SSMS practice
├── src/CampusPortal.Api/
│   ├── Controllers/               ← Auth, Courses ([Authorize(Roles="Teacher")] on writes), Departments, Dashboard
│   ├── DataAccess/                ← SqlConnectionFactory, DataAccessException, SqlHelpers
│   ├── Repositories/              ← THE DATA ACCESS LAYER (ADO.NET): Course, Department, User repositories
│   ├── Services/                  ← business logic (validation, SqlException translation, JWT, BCrypt)
│   ├── Models/  DTOs/  Exceptions/  Middleware/
│   ├── wwwroot/                   ← AngularJS app (index.html, app/, css/, lib/angular*.min.js)
│   ├── appsettings.json           ← connection string + JWT settings
│   └── Properties/launchSettings.json  ← IIS Express (44387) and Kestrel (7182) profiles
├── tests/CampusPortal.Api.Tests/  ← xUnit + Moq (65 tests)
├── client-tests/                  ← Jasmine + Karma (50 specs) — package.json, karma.conf.js, specs/
└── docs/screenshots/
```

Request flow (MVC / Web API pattern):

```
AngularJS controller → service ($http) → authInterceptor (adds JWT)
        ──HTTP──► Web API Controller → Service → Repository (ADO.NET) → SqlCommand → SQL Server
```

## 2. Prerequisites (Windows)

* Visual Studio 2022 (17.12 or newer) or 2026 with **ASP.NET and web development**, or the **.NET 9 SDK** + VS Code
* SQL Server Express or **LocalDB** (`(localdb)\MSSQLLocalDB`, installed with Visual Studio), SSMS optional
* **Node.js 18+** and **Google Chrome** — only needed to run the Jasmine/Karma tests
  (the app itself needs no npm install: AngularJS is included in `wwwroot/lib`)

## 3. Run it (step by step)

### 3.1 Create the database

In **SSMS** connect to `(localdb)\MSSQLLocalDB`, then open and execute (F5) the scripts in order,
or run them from a terminal in the project folder:

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -i database\01_CreateDatabase.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -i database\02_StoredProcedures.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -i database\03_SeedData.sql
```

Each script is re-runnable. Expected messages: `schema created`, `Stored procedures created`, `Seed data inserted`.

### 3.2 Connection string

`src/CampusPortal.Api/appsettings.json`:

```json
"ConnectionStrings": {
  "CampusPortalDb": "Server=(localdb)\\MSSQLLocalDB;Database=CampusPortalAdoNetDb;Trusted_Connection=True;TrustServerCertificate=True"
}
```

For SQL Server Express use `Server=.\\SQLEXPRESS;...`. The string is read through `IConfiguration`
and injected into `SqlConnectionFactory`.

### 3.3 Start the application

The API and the AngularJS frontend run together as **one site**.

* **Visual Studio:** open `CampusPortal.AdoNet.sln`, choose the **IIS Express** profile, press **F5** →
  `https://localhost:44387`
* **Terminal:**
  ```powershell
  cd src\CampusPortal.Api
  dotnet run --launch-profile https
  ```
  then open **https://localhost:7182**

(First time only, if the browser warns about the certificate: `dotnet dev-certs https --trust`.)

### 3.4 Demo accounts

| Role | Email | Password |
|---|---|---|
| Teacher (full CRUD) | `teacher@campus.edu` | `Teacher@123` |
| Student (read only) | `student@campus.edu` | `Student@123` |

Or register a new account (Name, Date of birth, Designation, Email, Password).

## 4. Requirements ↔ implementation

| Requirement | Where |
|---|---|
| ADO.NET talks to SQL Server directly, **no ORM** | `Repositories/*.cs` use only `Microsoft.Data.SqlClient` |
| **SqlConnection** | `DataAccess/SqlConnectionFactory.cs` (new pooled connection per operation, `using` blocks) |
| **SqlCommand** + **stored procedures** | `CourseRepository` → `usp_Course_GetAll/GetById/Insert/Update/Delete`; `UserRepository` → `usp_User_Register` |
| **SqlDataReader** (forward-only) | `CourseRepository.GetAllAsync / GetByIdAsync`, `UserRepository.QuerySingleAsync` |
| **SqlDataAdapter + DataSet** (disconnected) | `DepartmentRepository.GetAllWithStatsAsync` (`adapter.Fill(dataSet, "Departments")`) |
| **Parameterized queries** (no SQL injection) | `SqlHelpers.AddParam` – every value is a typed `SqlParameter`; OUTPUT parameters return new ids |
| Connection string in **appsettings.json**, injected via configuration | `SqlConnectionFactory(IConfiguration)` registered in `Program.cs` |
| Dedicated **Data Access Layer** | `Repositories/` behind `ICourseRepository`, `IDepartmentRepository`, `IUserRepository` |
| SqlException handling | DAL wraps `SqlException` in `DataAccessException` (keeps the SQL error number). Services map 2627/2601 → **409**, 547 → **400**; middleware maps others → **503** |
| JWT authentication | `TokenService`, `AddJwtBearer` in `Program.cs`, `AuthController` |
| Student = read, Teacher = CRUD | `[Authorize(Roles = "Student,Teacher")]` on `CoursesController`, `[Authorize(Roles = "Teacher")]` on POST/PUT/DELETE |
| Hashed passwords | BCrypt (`Services/PasswordHasher.cs`), stored in `Users.PasswordHash` |
| Registration fields | `RegisterRequest` + `register.html` |
| AngularJS + **$http** | `app/services/*.service.js` |
| JWT stored and sent via **HTTP interceptor** | `app/core/session.service.js` (localStorage) + `app/core/auth.interceptor.js` (401 → back to sign in) |
| **Role-based UI** | `cp-require-role` directive: Students never see Add/Edit/Delete; `CoursesController.canManage` |
| ER design, normalization, joins, subqueries | Section 5, `vw_CourseDetails`, `usp_Department_GetAllWithStats`, `04_SampleQueries.sql` |
| IIS Express deployment | `launchSettings.json` (IIS Express profile), `web.config`, section 8 |

## 5. Database design (ER diagram)

```mermaid
erDiagram
    Users ||--o{ Courses : "FK_Courses_Users_CreatedBy (ON DELETE SET NULL)"
    Departments ||--o{ Courses : "FK_Courses_Departments (NO ACTION)"
    Users {
        int UserId PK
        nvarchar FullName
        date DateOfBirth
        nvarchar Designation "CHECK Student|Teacher"
        nvarchar Email UK
        nvarchar PasswordHash
        datetime2 CreatedAt "DEFAULT SYSUTCDATETIME()"
    }
    Departments {
        int DepartmentId PK
        nvarchar Code UK
        nvarchar Name UK
        nvarchar Description
    }
    Courses {
        int CourseId PK
        nvarchar CourseCode UK
        nvarchar Title
        nvarchar Description
        int Credits "CHECK 1-10"
        int Capacity "CHECK 1-500"
        nvarchar InstructorName
        date StartDate
        int DepartmentId FK
        int CreatedByUserId FK
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
```

Third normal form: department data is stored once and referenced by `DepartmentId`;
the course creator is referenced by `CreatedByUserId`. The view `vw_CourseDetails` joins the three
tables (INNER JOIN Departments, LEFT JOIN Users) and is what the course procedures read from.

## 6. REST API

| Method | Route | Access | ADO.NET |
|---|---|---|---|
| POST | `/api/auth/register` | anonymous | `usp_User_Register` (OUTPUT `@NewUserId`) |
| POST | `/api/auth/login` | anonymous | parameterized `SELECT` + `SqlDataReader` |
| GET | `/api/auth/me` | signed in | parameterized `SELECT` |
| GET | `/api/courses?search=&departmentId=` | Student, Teacher | `usp_Course_GetAll` + `SqlDataReader` |
| GET | `/api/courses/{id}` | Student, Teacher | `usp_Course_GetById` |
| POST | `/api/courses` | **Teacher** | `usp_Course_Insert` (OUTPUT `@NewCourseId`) |
| PUT | `/api/courses/{id}` | **Teacher** | `usp_Course_Update` (returns rows affected) |
| DELETE | `/api/courses/{id}` | **Teacher** | `usp_Course_Delete` (returns rows affected) |
| GET | `/api/departments` | signed in | `usp_Department_GetAllWithStats` + `SqlDataAdapter` / `DataSet` |
| GET | `/api/dashboard/stats` | signed in | combination of the above |

`CampusPortal.Api.http` contains ready-made requests for Visual Studio / VS Code.
Errors are JSON ProblemDetails: `400`, `401`, `403` (Student trying to write), `404`, `409` (duplicate), `503` (database unavailable).

## 7. Testing

### Backend — xUnit + Moq (65 tests)

```powershell
dotnet test
```

The ADO.NET repositories are mocked with Moq, so the tests never open a `SqlConnection`.
All tests follow **Arrange-Act-Assert**.

* `CourseServiceTests` — Create/Read/Update/Delete with valid inputs; edge cases (null request, id ≤ 0,
  blank title, missing date, credits/capacity out of range, search > 100 chars, unknown department, duplicate code,
  0 rows affected); **SqlException scenarios** (2627 unique key → 409, 547 foreign key → 400, timeout/deadlock propagate).
* `AuthServiceTests` — BCrypt hashing, login success/failure, duplicate email (also via SQL error 2627), invalid designation/DOB/password.
* `CoursesControllerTests` — HTTP results and the `[Authorize]` role attributes.
* `RoleAccessApiTests` — the real HTTP pipeline with JWTs: Student gets **403** on POST/PUT/DELETE, Teacher gets 201/200/204, anonymous gets 401.
* `ExceptionMiddlewareTests` — status-code mapping, 503 for database errors, no internal details leaked.

### Frontend — Jasmine + Karma (50 specs)

```powershell
cd client-tests
npm.cmd install      # first time only
npm.cmd test         # runs in headless Chrome
```

HTTP calls are mocked with **`$httpBackend`**.

* Services: `authService`, `courseService`, `sessionService`, `authInterceptor`, `apiErrors`
* Controllers: `CoursesController`, `LoginController`, `RegisterController`, `DashboardController`
* Successful API responses, error/failure responses (401, 403, 404, 409, 500, 503, network),
  and **role-based UI**: `courses.view.spec.js` renders the real `courses.html` template for a Teacher (Add/Edit/Delete present)
  and a Student (read-only notice, no buttons); `cp-require-role.directive.spec.js` tests the directive itself.

Regression testing: run both suites again after every change.

## 8. Deploy to local IIS

1. Enable IIS and install the **ASP.NET Core 9 Hosting Bundle**.
2. `dotnet publish src/CampusPortal.Api -c Release -o C:\inetpub\CampusPortalAdoNet` (or VS **Publish → Folder**).
   The AngularJS files in `wwwroot` are published with the API.
3. IIS Manager → **Add Website** → that folder, a free port, App Pool **No Managed Code**.
4. Give the app-pool identity access to the database (or use a SQL login in the connection string).

## 9. Git + GitHub

```powershell
git init
git add .
git commit -m "Campus Portal - ADO.NET Web API + AngularJS"
git branch -M main
git remote add origin https://github.com/<your-user>/campus-portal-adonet.git
git push -u origin main
```

## 10. Notes

* Change `Jwt:Key` (at least 32 characters) before deploying.
* The API enforces roles on every write; hidden buttons are only a usability feature.
* AngularJS 1.x reached end of life in 2022. It is used here because the assignment requires it.

## Screenshots

| | |
|---|---|
| ![Sign in](docs/screenshots/01-login.png) | ![Register](docs/screenshots/02-register.png) |
| ![Teacher courses](docs/screenshots/04-teacher-courses.png) | ![Edit course](docs/screenshots/05-teacher-edit-course.png) |
| ![Student read-only](docs/screenshots/06-student-courses-readonly.png) | ![Departments](docs/screenshots/07-departments.png) |
