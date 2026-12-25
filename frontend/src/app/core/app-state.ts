import { signal } from '@angular/core';
import type { SortValue, ViewValue } from '../app-adapters';

/** UI state shared across the shell components. */
export class AppState {
  readonly activeUserId = signal<string | null>(null);
  readonly view = signal<ViewValue>('all');
  readonly search = signal('');
  readonly sort = signal<SortValue>('my-order');
  readonly theme = signal<'light' | 'dark'>('light');
}
