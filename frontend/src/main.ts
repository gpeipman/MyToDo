import { bootstrapApplication } from '@angular/platform-browser';
import { appConfig } from './app/app.config';
import { App } from './app/app';
import { loadAppSettings } from './app/app-settings';
import { clearLegacyOfflineArtifacts } from './app/boot-cleanup';

export const APP_BUILD = '2026-12-23-api-only';

void (async () => {
  await clearLegacyOfflineArtifacts();
  await loadAppSettings();
  console.info(`MyToDo build ${APP_BUILD}`);
  bootstrapApplication(App, appConfig).catch((err) => console.error(err));
})();
