import { signal } from '@angular/core';
import type { TaskItem } from './models';
import { toDateInput, toTimeInput } from '../ui-utils';

/** Draft state of the task editor. Opening a task populates it directly; no reactive loops. */
export class EditorService {
  readonly item = signal<TaskItem | null>(null);
  readonly title = signal('');
  readonly notes = signal('');
  readonly dueDate = signal('');
  readonly reminderDate = signal('');
  readonly reminderTime = signal('');
  readonly important = signal(false);
  readonly myDay = signal(false);
  readonly listId = signal('');
  readonly newStep = signal('');
  readonly saving = signal(false);
  readonly saveError = signal('');

  open(task: TaskItem): void {
    this.item.set(task);
    this.title.set(task.title);
    this.notes.set(task.notes ?? '');
    this.dueDate.set(toDateInput(task.dueAtUtc));
    this.reminderDate.set(toDateInput(task.reminderAtUtc));
    this.reminderTime.set(toTimeInput(task.reminderAtUtc));
    this.important.set(!!task.isImportant);
    this.myDay.set(!!task.myDay);
    this.listId.set(task.listId);
    this.newStep.set('');
    this.saveError.set('');
    this.saving.set(false);
  }

  close(): void {
    this.item.set(null);
    this.saveError.set('');
    this.saving.set(false);
  }
}
