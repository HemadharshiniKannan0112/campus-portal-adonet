describe('RegisterController', function () {
  var $controller, $httpBackend, $location, toastService;

  beforeEach(module('campusPortal', 'testOverrides'));
  beforeEach(inject(function (_$controller_, _$httpBackend_, _$location_, _toastService_) {
    $controller = _$controller_; $httpBackend = _$httpBackend_; $location = _$location_; toastService = _toastService_;
  }));

  function fill(vm) {
    vm.form = { fullName: 'Anita Desai', dateOfBirth: new Date(2004, 4, 20), designation: 'Teacher',
                email: 'anita@campus.edu', password: 'Secret123', confirmPassword: 'Secret123' };
  }

  it('validates every field (edge cases)', function () {
    var vm = $controller('RegisterController');
    var future = new Date(); future.setFullYear(future.getFullYear() + 1);
    var errors = vm.validate({ fullName: ' A ', dateOfBirth: future, designation: 'Admin',
                               email: 'not-an-email', password: 'short', confirmPassword: 'other' });

    expect(Object.keys(errors).sort())
      .toEqual(['confirmPassword', 'dateOfBirth', 'designation', 'email', 'fullName', 'password']);
  });

  it('does not call the API when the form is invalid', function () {
    var vm = $controller('RegisterController');
    vm.submit();
    expect(vm.errors.fullName).toBeDefined();
    $httpBackend.verifyNoOutstandingRequest();
  });

  it('on success sends DOB as yyyy-MM-dd, shows a welcome toast and opens the dashboard', function () {
    $httpBackend.expectPOST('/api/auth/register', function (body) {
      var data = JSON.parse(body);
      return data.dateOfBirth === '2004-05-20' && data.designation === 'Teacher' && data.confirmPassword === undefined;
    }).respond(201, { token: 't', user: { fullName: 'Anita Desai', designation: 'Teacher' } });
    var vm = $controller('RegisterController');
    fill(vm);

    vm.submit();
    $httpBackend.flush();

    expect($location.path()).toBe('/dashboard');
    expect(toastService.toasts[0].message).toContain('Welcome, Anita');
  });

  it('on a duplicate email shows the API error', function () {
    $httpBackend.expectPOST('/api/auth/register').respond(409, { detail: 'An account with this email already exists.' });
    var vm = $controller('RegisterController');
    fill(vm);

    vm.submit();
    $httpBackend.flush();

    expect(vm.error).toBe('An account with this email already exists.');
    expect(vm.busy).toBeFalse();
  });
});
