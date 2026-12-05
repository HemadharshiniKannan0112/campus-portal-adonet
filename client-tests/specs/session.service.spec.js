describe('sessionService', function () {
  var sessionService;

  beforeEach(module('campusPortal', 'testOverrides'));
  beforeEach(inject(function (_sessionService_) { sessionService = _sessionService_; }));

  it('stores the token and user returned by the API', function () {
    sessionService.save({ token: 'abc', expiresAt: new Date(Date.now() + 60000).toISOString(),
                          user: { fullName: 'Arjun Kumar', designation: 'Student' } });

    expect(sessionService.getToken()).toBe('abc');
    expect(sessionService.getUser().fullName).toBe('Arjun Kumar');
    expect(sessionService.isAuthenticated()).toBeTrue();
  });

  it('treats an expired token as signed out', function () {
    sessionService.save({ token: 'abc', expiresAt: new Date(Date.now() - 1000).toISOString(),
                          user: { designation: 'Teacher' } });

    expect(sessionService.isAuthenticated()).toBeFalse();
    expect(sessionService.isTeacher()).toBeFalse();
  });

  it('reports roles: Teacher has full access, Student is read only', function () {
    testHelpers.signIn('Teacher');
    expect(sessionService.isTeacher()).toBeTrue();
    expect(sessionService.hasRole('Student')).toBeFalse();
    expect(sessionService.hasRole('Student, Teacher')).toBeTrue();

    testHelpers.signIn('Student');
    expect(sessionService.isTeacher()).toBeFalse();
    expect(sessionService.isStudent()).toBeTrue();
  });

  it('clear() removes everything', function () {
    testHelpers.signIn('Teacher');
    sessionService.clear();
    expect(sessionService.getToken()).toBeNull();
    expect(sessionService.isAuthenticated()).toBeFalse();
  });

  it('ignores a corrupted user entry instead of crashing', function () {
    localStorage.setItem('campusPortalAdoNet.token', 'abc');
    localStorage.setItem('campusPortalAdoNet.user', '{not json');
    expect(sessionService.getUser()).toBeNull();
    expect(sessionService.isAuthenticated()).toBeFalse();
  });
});
