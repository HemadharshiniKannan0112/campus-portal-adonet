describe('authService ($http calls mocked with $httpBackend)', function () {
  var authService, sessionService, $httpBackend;

  beforeEach(module('campusPortal', 'testOverrides'));
  beforeEach(inject(function (_authService_, _sessionService_, _$httpBackend_) {
    authService = _authService_; sessionService = _sessionService_; $httpBackend = _$httpBackend_;
  }));
  afterEach(function () {
    $httpBackend.verifyNoOutstandingExpectation();
    $httpBackend.verifyNoOutstandingRequest();
  });

  it('login success: stores the JWT and returns the user', function () {
    $httpBackend.expectPOST('/api/auth/login', { email: 'teacher@campus.edu', password: 'Teacher@123' })
      .respond(200, { token: 'jwt-123', expiresAt: new Date(Date.now() + 3600000).toISOString(),
                      user: { fullName: 'Dr. Meera Raman', designation: 'Teacher' } });

    var user;
    authService.login('teacher@campus.edu', 'Teacher@123').then(function (u) { user = u; });
    $httpBackend.flush();

    expect(user.fullName).toBe('Dr. Meera Raman');
    expect(sessionService.getToken()).toBe('jwt-123');
    expect(sessionService.isTeacher()).toBeTrue();
  });

  it('login failure: rejects with the 401 response and stores nothing', function () {
    $httpBackend.expectPOST('/api/auth/login').respond(401, { detail: 'Invalid email or password.' });

    var error;
    authService.login('teacher@campus.edu', 'wrong').catch(function (r) { error = r; });
    $httpBackend.flush();

    expect(error.status).toBe(401);
    expect(error.data.detail).toBe('Invalid email or password.');
    expect(sessionService.getToken()).toBeNull();
  });

  it('register posts Name, DOB, Designation, Email and Password', function () {
    var payload = { fullName: 'Anita Desai', dateOfBirth: '2004-05-20', designation: 'Student',
                    email: 'anita@campus.edu', password: 'Secret123' };
    $httpBackend.expectPOST('/api/auth/register', payload)
      .respond(201, { token: 'jwt-new', user: { fullName: 'Anita Desai', designation: 'Student' } });

    authService.register(payload);
    $httpBackend.flush();

    expect(sessionService.isStudent()).toBeTrue();
  });

  it('logout clears the session', function () {
    testHelpers.signIn('Teacher');
    authService.logout();
    expect(sessionService.isAuthenticated()).toBeFalse();
  });
});
