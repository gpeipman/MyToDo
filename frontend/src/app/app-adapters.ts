import type { WritableSignal } from '@angular/core';

/** Small helpers that keep template signals strict-safe. */
export type ViewValue = 'my-day' | 'important' | 'planned' | 'all' | 'completed' | { listId: string };
export type SortValue = 'my-order' | 'due-date' | 'alphabetical' | 'created' | 'importance';

const VIEWS = ['my-day', 'important', 'planned', 'all', 'completed'] as const;
const SORTS = ['my-order', 'due-date', 'alphabetical', 'created', 'importance'] as const;

export function setSignalValue<T>(source: WritableSignal<T>, value: unknown): void {
  source.set(value as T);
}

export function viewOf(value: unknown): ViewValue {
  if (value && typeof value === 'object' && 'listId' in value) {
    const id = (value as Record<string, unknown>)['listId'];
    if (typeof id === 'string' && id) return { listId: id };
  }
  if (typeof value === 'string' && (VIEWS as readonly string[]).includes(value)) {
    return value as ViewValue;
  }
  return 'all';
}

export function sortOf(value: unknown): SortValue {
  if (typeof value === 'string' && (SORTS as readonly string[]).includes(value)) {
    return value as SortValue;
  }
  return 'my-order';
}

export function themeOf(value: unknown): 'light' | 'dark' {
  return value === 'dark' ? 'dark' : 'light';
}
