// Karma runs the Jasmine specs in a real browser (Chrome, headless).
// Run:  npm.cmd install   (first time)   then   npm.cmd test
module.exports = function (config) {
  config.set({
    basePath: '..',                      // project root
    frameworks: ['jasmine'],
    files: [
      'client-tests/node_modules/angular/angular.js',
      'client-tests/node_modules/angular-route/angular-route.js',
      'client-tests/node_modules/angular-mocks/angular-mocks.js',

      // Application code (same files that index.html loads)
      'src/CampusPortal.Api/wwwroot/app/app.module.js',
      'src/CampusPortal.Api/wwwroot/app/app.config.js',
      'src/CampusPortal.Api/wwwroot/app/**/*.js',

      // View templates are served (not executed) so specs can render them
      { pattern: 'src/CampusPortal.Api/wwwroot/app/views/**/*.html', included: false, served: true, watched: true },

      'client-tests/specs/helpers.js',
      'client-tests/specs/**/*.spec.js'
    ],
    reporters: ['spec'],
    specReporter: { suppressSkipped: true, showSpecTiming: false },
    browsers: ['ChromeHeadless'],
    customLaunchers: {
      // Used on build servers / containers where Chrome cannot use its sandbox
      ChromeHeadlessNoSandbox: { base: 'ChromeHeadless', flags: ['--no-sandbox'] }
    },
    singleRun: true,
    browserNoActivityTimeout: 60000
  });
};
