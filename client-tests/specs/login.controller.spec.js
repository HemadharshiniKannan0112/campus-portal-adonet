describe('LoginController', function () {
  var $controller, $httpBackend, $location, $rootScope;

  beforeEach(module('campusPortal', 'testOverrides'));
  beforeEach(inject(function (_$controller_, _$httpBackend_, _$location_, _$rootScope_) {
    $controller = _$controller_; $httpBackend = _$httpBackend_; $location = _$location_; $rootScope = _$rootScope_;
  }));

  function create() { return $controller('LoginController'); }

  it('asks for both fields before calling the API', function () {
    var vm = create();
    vm.submit();
    expect(vm.error).toBe('Please enter your email and password.');
  });

  it('on success goes to the dashboard', function () {
    $httpBackend.expectPOST('/api/auth/login').respond(200, {
      token: 't', expiresAt: new Date(Date.now() + 60000).toISOString(),
      user: { fullName: 'Arjun Kumar', designation: 'Student' }
    });
    var vm = create();
    vm.email = ' student@campus.edu ';
    vm.password = 'Student@123';

    vm.submit();
    $httpBackend.flush();

    expect($location.path()).toBe('/dashboard');
    expect(vm.error).toBe('');
  });

  it('on failure shows the API message and re-enables the button', function () {
    $httpBackend.expectPOST('/api/auth/login').respond(401, { detail: 'Invalid email or password.' });
    var vm = create();
    vm.email = 'student@campus.edu';
    vm.password = 'wrong';

    vm.submit();
    expect(vm.busy).toBeTrue();
    $httpBackend.flush();

    expect(vm.error).toBe('Invalid email or password.');
    expect(vm.busy).toBeFalse();
  });

  it('shows the signed-out message after logout', function () {
    $location.url('/login?loggedOut=1');
    $rootScope.$digest();
    expect(create().loggedOut).toBeTrue();
  });
});
