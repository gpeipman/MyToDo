import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import type { Subtask } from './core/models';
import { ApiError } from './core/api-client';
import { EditorService } from './core/editor-service';
import { TaskService, compareLists } from './core/task-service';
import { fromLocalInputs } from './ui-utils';

@Component({
  selector: 'app-task-editor',
  imports: [],
  templateUrl: './task-editor.html',
  styleUrl: './task-editor.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskEditor {
  protected readonly task = inject(TaskService);
  protected readonly editor = inject(EditorService);

  protected readonly taskItem = this.editor.item;
  protected readonly title = this.editor.title;
  protected readonly notes = this.editor.notes;
  protected readonly dueDate = this.editor.dueDate;
  protected readonly reminderDate = this.editor.reminderDate;
  protected readonly reminderTime = this.editor.reminderTime;
  protected readonly important = this.editor.important;
  protected readonly myDay = this.editor.myDay;
  protected readonly listId = this.editor.listId;
  protected readonly newStep = this.editor.newStep;
  protected readonly saving = this.editor.saving;
  protected readonly saveError = this.editor.saveError;

  protected readonly lists = computed(() => [...this.task.lists()].filter((l) => !l.deletedAtUtc).sort(compareLists));
  protected readonly steps = computed(() => [...this.task.subtasks()].filter((s) => s.taskId === this.taskItem()?.id && !s.deletedAtUtc).sort((a,b)=>a.position-b.position));
  protected readonly stepProgress = computed(() => { const steps = this.steps(); return { done: steps.filter(s=>s.isCompleted).length, total: steps.length }; });

  protected close(): void { this.editor.close(); }

  /** Saves the edited task with one direct PUT /api/tasks/{id} request. */
  protected async save(): Promise<void> {
    const item = this.taskItem();
    if (!item || this.saving()) return;
    this.saveError.set('');
    this.saving.set(true);
    const target = this.listId() || item.listId;
    try {
      await this.task.saveTask(item.id, {
        title: this.title().trim() || item.title,
        notes: this.notes(),
        dueAtUtc: fromLocalInputs(this.dueDate()),
        reminderAtUtc: this.reminderDate() ? fromLocalInputs(this.reminderDate(), this.reminderTime() || '09:00') : null,
        isImportant: this.important(),
        myDay: this.myDay(),
        listId: target,
      } as any);
      this.close();
    } catch (err) {
      this.saveError.set(err instanceof ApiError ? err.message : 'Could not save the task.');
    } finally {
      this.saving.set(false);
    }
  }

  protected async deleteTask(): Promise<void> {
    const item = this.taskItem();
    if (!item || !window.confirm('Delete this task?')) return;
    await this.task.deleteTask(item.id);
    this.close();
  }
  protected onTitle(event: Event): void { this.title.set(this.inputValue(event)); }
  protected onNotes(event: Event): void { this.notes.set(event.target instanceof HTMLTextAreaElement ? event.target.value : ''); }
  protected onDue(event: Event): void { this.dueDate.set(this.inputValue(event)); }
  protected clearDue(): void { this.dueDate.set(''); }
  protected onReminderDate(event: Event): void { this.reminderDate.set(this.inputValue(event)); }
  protected onReminderTime(event: Event): void { this.reminderTime.set(this.inputValue(event)); }
  protected clearReminder(): void { this.reminderDate.set(''); this.reminderTime.set(''); }
  protected onList(event: Event): void { if (event.target instanceof HTMLSelectElement) this.listId.set(event.target.value); }
  protected toggleImportant(): void { this.important.update(v => !v); }
  protected onMyDay(event: Event): void { this.myDay.set(event.target instanceof HTMLInputElement ? event.target.checked : false); }
  protected onNewStep(event: Event): void { this.newStep.set(this.inputValue(event)); }
  protected onStepSubmit(event: Event): void { event.preventDefault(); void this.addStep(); }
  protected async addStep(): Promise<void> {
    const title = this.newStep().trim();
    const id = this.taskItem()?.id;
    if (!title || !id) return;
    this.saveError.set('');
    try {
      await this.task.addSubtask(id, title);
      this.newStep.set('');
    } catch (err) {
      this.saveError.set(err instanceof ApiError ? err.message : 'Could not add the step.');
    }
  }
  protected async toggleStep(step: Subtask): Promise<void> { await this.task.updateSubtask(step.id, { isCompleted: !step.isCompleted } as never); }
  protected async onStepTitle(step: Subtask, event: Event): Promise<void> { const title = this.inputValue(event).trim(); if (!title || title === step.title) return; await this.task.updateSubtask(step.id, { title } as never); }
  protected async deleteStep(id: string): Promise<void> { await this.task.deleteSubtask(id); }
  private inputValue(event: Event): string { return event.target instanceof HTMLInputElement || event.target instanceof HTMLTextAreaElement || event.target instanceof HTMLSelectElement ? event.target.value : ''; }
}
