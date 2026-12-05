describe('apiErrors', function () {
  var apiErrors;

  beforeEach(module('campusPortal', 'testOverrides'));
  beforeEach(inject(function (_apiErrors_) { apiErrors = _apiErrors_; }));

  it('uses the ProblemDetails detail from the API', function () {
    expect(apiErrors.message({ status: 409, data: { title: 'Conflict', detail: "A course with code 'CSE101' already exists." } }))
      .toBe("A course with code 'CSE101' already exists.");
  });

  it('joins ASP.NET model validation errors', function () {
    var msg = apiErrors.message({ status: 400, data: { title: 'One or more validation errors occurred.',
      errors: { Title: ['Title is required.'], Credits: ['Credits must be between 1 and 10.'] } } });
    expect(msg).toBe('Title is required. Credits must be between 1 and 10.');
  });

  it('explains a network failure', function () {
    expect(apiErrors.message({ status: -1, data: null })).toContain('Cannot reach the server');
  });

  it('falls back to a status-based message', function () {
    expect(apiErrors.message({ status: 403, data: '' })).toBe('You do not have permission to perform this action.');
    expect(apiErrors.message({ status: 500, data: null }, 'Could not save.')).toBe('Could not save.');
  });
});
