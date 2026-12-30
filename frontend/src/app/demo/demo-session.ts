import { Injectable, signal } from '@angular/core';

@Injectable()
export class DemoSession {
  readonly isAdmin = signal(true);
  isLoggedIn() {
    return true;
  }
}
