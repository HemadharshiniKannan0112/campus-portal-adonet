/** toastService - short-lived notifications shown in the bottom-right corner. */
(function () {
  'use strict';

  angular.module('campusPortal').factory('toastService', toastService);

  toastService.$inject = ['$timeout'];
  function toastService($timeout) {
    var nextId = 1;
    var toasts = [];

    return {
      toasts: toasts,
      notify: notify
    };

    function notify(message, type) {
      var toast = { id: nextId++, message: message, type: type || 'success' };
      toasts.push(toast);
      $timeout(function () {
        var i = toasts.indexOf(toast);
        if (i >= 0) toasts.splice(i, 1);
      }, 4000);
      return toast;
    }
  }
})();
