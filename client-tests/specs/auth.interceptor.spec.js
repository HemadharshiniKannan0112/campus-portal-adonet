describe('authInterceptor (JWT sent via HTTP interceptor)', function () {
  var $http, $httpBackend, $location;

  beforeEach(module('campusPortal', 'testOverrides'));
  beforeEach(inject(function (_$http_, _$httpBackend_, _$location_) {
    $http = _$http_; $httpBackend = _$httpBackend_; $location = _$location_;
  }));
  afterEach(function () {
    $httpBackend.verifyNoOutstandingExpectation();
    $httpBackend.verifyNoOutstandingRequest();
  });

  it('adds the Bearer token to API calls', function () {
    testHelpers.signIn('Teacher');
    $httpBackend.expectGET('/api/courses', function (headers) {
      return headers.Authorization === 'Bearer fake-jwt-Teacher';
    }).respond(200, []);

    $http.get('/api/courses');
    $httpBackend.flush();
  });

  it('does not add a header when nobody is signed in', function () {
    $httpBackend.expectGET('/api/courses', function (headers) {
      return headers.Authorization === undefined;
    }).respond(401);

    $http.get('/api/courses').catch(angular.noop);
    $httpBackend.flush();
  });

  it('on 401 clears the session and goes back to the sign-in page', function () {
    testHelpers.signIn('Student');
    $httpBackend.whenGET('/api/dashboard/stats').respond(401);

    var rejected = false;
    $http.get('/api/dashboard/stats').catch(function (r) { rejected = r.status === 401; });
    $httpBackend.flush();

    expect(rejected).toBeTrue();
    expect(localStorage.getItem('campusPortalAdoNet.token')).toBeNull();
    expect($location.path()).toBe('/login');
    expect($location.search().expired).toBe('1');
  });

  it('a wrong password on /api/auth/login does not trigger the redirect', function () {
    $httpBackend.whenPOST('/api/auth/login').respond(401, { detail: 'Invalid email or password.' });
    $location.path('/login');

    $http.post('/api/auth/login', {}).catch(angular.noop);
    $httpBackend.flush();

    expect($location.search().expired).toBeUndefined();
  });
});
