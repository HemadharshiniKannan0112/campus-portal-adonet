/**
 * CoursesController - the course catalogue.
 * Everyone can search and read. Only Teachers can add, edit and delete (vm.canManage).
 */
(function () {
  'use strict';

  angular.module('campusPortal').controller('CoursesController', CoursesController);

  CoursesController.$inject = ['$timeout', '$filter', 'sessionService', 'courseService',
    'departmentService', 'toastService', 'apiErrors'];
  function CoursesController($timeout, $filter, sessionService, courseService,
                             departmentService, toastService, apiErrors) {
    var vm = this;
    var searchTimer = null;

    vm.canManage = sessionService.isTeacher();
    vm.courses = [];
    vm.departments = [];
    vm.filters = { search: '', departmentId: '' };
    vm.loading = true;
    vm.error = '';

    // Create / edit form state (Teachers only)
    vm.editing = null;      // null = closed, {} = new course, course = edit
    vm.form = null;
    vm.formErrors = {};
    vm.formError = '';
    vm.saving = false;

    // Delete confirmation state (Teachers only)
    vm.deleting = null;
    vm.busyDelete = false;

    vm.load = load;
    vm.onFiltersChanged = onFiltersChanged;
    vm.openCreate = openCreate;
    vm.openEdit = openEdit;
    vm.closeForm = closeForm;
    vm.validateCourse = validateCourse;
    vm.save = save;
    vm.askDelete = askDelete;
    vm.cancelDelete = cancelDelete;
    vm.confirmDelete = confirmDelete;
    vm.countLabel = function () {
      return vm.courses.length + ' course' + (vm.courses.length === 1 ? '' : 's');
    };

    departmentService.getAll()
      .then(function (list) { vm.departments = list; })
      .catch(function () { vm.departments = []; });

    vm.ready = load();

    function load() {
      vm.loading = true;
      vm.error = '';
      return courseService.getAll(vm.filters)
        .then(function (list) { vm.courses = list; })
        .catch(function (response) {
          vm.courses = [];
          vm.error = apiErrors.message(response, 'Could not load courses.');
        })
        .finally(function () { vm.loading = false; });
    }

    /** Debounced reload while the user types in the search box. */
    function onFiltersChanged() {
      if (searchTimer) $timeout.cancel(searchTimer);
      searchTimer = $timeout(load, 250);
    }

    function openCreate() {
      if (!vm.canManage) return;
      vm.editing = {};
      vm.form = { courseCode: '', title: '', description: '', credits: 3, capacity: 60,
                  instructorName: '', startDate: null, departmentId: '' };
      vm.formErrors = {};
      vm.formError = '';
    }

    function openEdit(course) {
      if (!vm.canManage) return;
      vm.editing = course;
      vm.form = {
        courseCode: course.courseCode,
        title: course.title,
        description: course.description || '',
        credits: course.credits,
        capacity: course.capacity,
        instructorName: course.instructorName,
        startDate: toDate(course.startDate),   // <input type="date"> needs a Date object
        departmentId: String(course.departmentId)
      };
      vm.formErrors = {};
      vm.formError = '';
    }

    function closeForm() {
      if (vm.saving) return;
      vm.editing = null;
      vm.form = null;
    }

    function validateCourse(f) {
      var e = {};
      var code = (f.courseCode || '').trim();
      if (!code) e.courseCode = 'Course code is required.';
      else if (!/^[A-Za-z0-9-]{3,20}$/.test(code)) e.courseCode = 'Use 3–20 letters, digits or hyphens.';
      if (!f.title || f.title.trim().length < 3) e.title = 'Title must be at least 3 characters.';
      if (!f.instructorName || !f.instructorName.trim()) e.instructorName = 'Instructor name is required.';
      var credits = Number(f.credits);
      if (!isInteger(credits) || credits < 1 || credits > 10) e.credits = 'Credits must be 1–10.';
      var capacity = Number(f.capacity);
      if (!isInteger(capacity) || capacity < 1 || capacity > 500) e.capacity = 'Capacity must be 1–500.';
      if (!f.startDate) e.startDate = 'Start date is required.';
      if (!f.departmentId) e.departmentId = 'Select a department.';
      return e;
    }

    function save() {
      if (!vm.canManage || !vm.form) return;
      vm.formErrors = validateCourse(vm.form);
      if (Object.keys(vm.formErrors).length) return;

      var payload = {
        courseCode: vm.form.courseCode.trim(),
        title: vm.form.title.trim(),
        description: vm.form.description ? vm.form.description.trim() : null,
        credits: Number(vm.form.credits),
        capacity: Number(vm.form.capacity),
        instructorName: vm.form.instructorName.trim(),
        startDate: $filter('date')(vm.form.startDate, 'yyyy-MM-dd'),
        departmentId: Number(vm.form.departmentId)
      };
      var isEdit = !!(vm.editing && vm.editing.courseId);
      var request = isEdit ? courseService.update(vm.editing.courseId, payload) : courseService.create(payload);

      vm.saving = true;
      vm.formError = '';
      return request
        .then(function () {
          toastService.notify('Course ' + payload.courseCode.toUpperCase() + (isEdit ? ' updated.' : ' created.'));
          vm.saving = false;
          closeForm();
          return load();
        })
        .catch(function (response) {
          vm.formError = apiErrors.message(response, 'Could not save the course.');
          vm.saving = false;
        });
    }

    function askDelete(course) {
      if (!vm.canManage) return;
      vm.deleting = course;
    }

    function cancelDelete() {
      if (!vm.busyDelete) vm.deleting = null;
    }

    function confirmDelete() {
      if (!vm.canManage || !vm.deleting) return;
      var course = vm.deleting;
      vm.busyDelete = true;
      return courseService.remove(course.courseId)
        .then(function () {
          toastService.notify('Course ' + course.courseCode + ' deleted.');
          vm.deleting = null;
          return load();
        })
        .catch(function (response) {
          toastService.notify(apiErrors.message(response, 'Could not delete the course.'), 'error');
        })
        .finally(function () { vm.busyDelete = false; });
    }

    function toDate(value) {
      if (!value) return null;
      var p = String(value).slice(0, 10).split('-').map(Number);
      return new Date(p[0], p[1] - 1, p[2]);
    }

    function isInteger(n) {
      return typeof n === 'number' && isFinite(n) && Math.floor(n) === n;
    }
  }
})();
