// Configuration of @jsverse/transloco-keys-manager (npm run i18n:check / i18n:extract).
module.exports = {
  rootTranslationsPath: 'src/i18n/',
  langs: ['pl'],
  keysManager: {
    input: ['src/app'],
    output: 'src/i18n',
    sort: true,
  },
};
