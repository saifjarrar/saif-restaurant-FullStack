import { bootstrapApplication } from '@angular/platform-browser';
import { appConfig } from './app/app.config';
import { App } from './app/app';

async function start() {
  if (new URLSearchParams(location.search).get('demo') === '1') {
    const { startDemo } = await import('./app/demo/demo');
    return startDemo();
  }
  return bootstrapApplication(App, appConfig);
}

start().catch((error) => console.error(error));
