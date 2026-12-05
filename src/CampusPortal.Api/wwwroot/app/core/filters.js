/** Display filters: cpDate ("11 Jan 2027") and initials ("Dr. Meera Raman" -> "MR"). */
(function () {
  'use strict';

  var MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

  angular.module('campusPortal')
    .filter('cpDate', function () {
      return function (value) {
        if (!value) return '—';
        var parts = String(value).slice(0, 10).split('-').map(Number);
        if (parts.length !== 3 || !parts[0] || !parts[1] || !parts[2]) return String(value);
        var day = parts[2] < 10 ? '0' + parts[2] : String(parts[2]);
        return day + ' ' + MONTHS[parts[1] - 1] + ' ' + parts[0];
      };
    })
    .filter('initials', function () {
      return function (name) {
        return String(name || '')
          .replace(/^(dr|prof|mr|ms|mrs)\.?\s+/i, '')
          .split(/\s+/)
          .filter(Boolean)
          .slice(0, 2)
          .map(function (p) { return p.charAt(0).toUpperCase(); })
          .join('');
      };
    });
})();
