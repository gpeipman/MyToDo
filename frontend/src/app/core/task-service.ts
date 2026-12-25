import { signal } from '@angular/core';
import { ApiClient, ApiError } from './api-client';
import type { Subtask, TaskItem, TaskList } from './models';

export interface CreateTaskInput {
  listId: string;
  title: string;
  notes?: string;
  dueAtUtc?: string | null;
  reminderAtUtc?: string | null;
  isImportant?: boolean;
  myDay?: boolean;
  position?: number;

}

function normalizeTask(raw: any): TaskItem {
  return {
    id: raw.id, userId: raw.userId ?? '', listId: raw.listId ?? '', title: raw.title ?? '', notes: raw.notes ?? '',
    dueAtUtc: raw.dueAtUtc ?? null, reminderAtUtc: raw.reminderAtUtc ?? null,
    isImportant: !!raw.isImportant, isCompleted: !!raw.isCompleted, completedAtUtc: raw.completedAtUtc ?? null,
    myDay: !!raw.myDay, position: Number(raw.position ?? 0),
    createdAtUtc: raw.createdAtUtc ?? new Date().toISOString(),
    updatedAtUtc: raw.updatedAtUtc ?? new Date().toISOString(), deletedAtUtc: raw.deletedAtUtc ?? null,
  };
}
function normalizeList(raw: any): TaskList {
  return {
    id: raw.id, userId: raw.userId ?? '', name: raw.name ?? '', isDefault: !!raw.isDefault,
    createdAtUtc: raw.createdAtUtc ?? new Date().toISOString(),
    updatedAtUtc: raw.updatedAtUtc ?? new Date().toISOString(), deletedAtUtc: raw.deletedAtUtc ?? null,
  };
}
function normalizeSubtask(raw: any): Subtask {
  return {
    id: raw.id, userId: raw.userId ?? '', taskId: raw.taskId ?? '', title: raw.title ?? '', isCompleted: !!raw.isCompleted,
    position: Number(raw.position ?? 0),
    createdAtUtc: raw.createdAtUtc ?? new Date().toISOString(), updatedAtUtc: raw.updatedAtUtc ?? new Date().toISOString(), deletedAtUtc: raw.deletedAtUtc ?? null,
  };
}

/** Lists are shown alphabetically by name everywhere in the UI. */
export function compareLists(a: TaskList, b: TaskList): number {
  return a.name.localeCompare(b.name);
}

export class TaskService {
  readonly lists = signal<TaskList[]>([]);
  readonly tasks = signal<TaskItem[]>([]);
  readonly subtasks = signal<Subtask[]>([]);
  readonly error = signal<string | null>(null);
  readonly loading = signal(false);
  private activeUserId: string | null = null;

  constructor(private readonly api: ApiClient) {}

  get userId(): string | null { return this.activeUserId; }
  setActiveUser(userId: string): void { this.activeUserId = userId; }

  async load(userId: string): Promise<void> { this.activeUserId = userId; await this.refresh(); }

  async refresh(): Promise<void> {
    this.requireUserId();
    this.loading.set(true); this.error.set(null);
    try {
      const [lists, tasks] = await Promise.all([this.api.getLists(), this.api.getTasks()]);
      this.lists.set((lists as any[]).map(normalizeList).filter(l => !l.deletedAtUtc).sort(compareLists));
      this.tasks.set((tasks as any[]).map(normalizeTask).filter(t => !t.deletedAtUtc));
      const taskIds = new Set(this.tasks().map(t => t.id));
      this.subtasks.set(this.subtasks().filter(s => taskIds.has(s.taskId) && !s.deletedAtUtc));
    } catch (err) { this.error.set(this.message(err)); throw err; }
    finally { this.loading.set(false); }
  }

  async createList(name: string): Promise<TaskList> {
    const list = normalizeList(await this.api.createList({ name: name.trim() }));
    this.lists.update(items => [...items, list].sort(compareLists));
    return list;
  }
  async renameList(id: string, name: string): Promise<TaskList> {
    const list = normalizeList(await this.api.updateList(id, { name: name.trim() }));
    this.lists.update(items => items.map(i => i.id === id ? list : i));
    return list;
  }
  async deleteList(id: string): Promise<void> {
    await this.api.deleteList(id);
    await this.refresh();
  }
  async setDefaultList(id: string): Promise<void> {
    const list = this.requireList(id);
    await this.api.updateList(id, { name: list.name, isDefault: true });
    await this.refresh();
  }

  async createTask(input: CreateTaskInput): Promise<TaskItem> {
    this.requireUserId();
    const task = normalizeTask(await this.api.createTask({
      listId: input.listId, title: input.title.trim(), notes: input.notes ?? '',
      dueAtUtc: input.dueAtUtc ?? null, reminderAtUtc: input.reminderAtUtc ?? null,
      isImportant: input.isImportant ?? false, isCompleted: false, completedAtUtc: null,
      myDay: input.myDay ?? false, position: input.position ?? this.nextTaskPosition(input.listId),
    
    }));
    this.tasks.update(items => [...items, task]);
    return task;
  }

  /** Explicit "Save" operation: sends one PUT /api/tasks/{id} and applies the server response. */
  async saveTask(id: string, patch: Parameters<TaskService['updateTask']>[1]): Promise<TaskItem> {
    return this.updateTask(id, patch);
  }

  async updateTask(id: string, patch: Partial<Pick<TaskItem, 'title' | 'notes' | 'dueAtUtc' | 'reminderAtUtc' | 'isImportant' | 'myDay' | 'position'  | 'listId' | 'isCompleted' | 'completedAtUtc'>>): Promise<TaskItem> {
    const current = this.requireTask(id);
    const merged = { ...current, ...patch, title: (patch.title !== undefined ? patch.title : current.title).trim() };
    const task = normalizeTask(await this.api.updateTask(id, {
      listId: merged.listId, title: merged.title, notes: merged.notes ?? '',
      dueAtUtc: merged.dueAtUtc ?? null, reminderAtUtc: merged.reminderAtUtc ?? null,
      isImportant: !!merged.isImportant, isCompleted: !!merged.isCompleted, completedAtUtc: merged.completedAtUtc ?? null,
      myDay: !!merged.myDay, position: merged.position ?? 0,
    }));
    this.tasks.update(items => items.map(i => i.id === id ? task : i));
    return task;
  }

  async setCompleted(id: string, completed: boolean): Promise<TaskItem> {
    const normalized = normalizeTask(completed ? await this.api.completeTask(id) : await this.api.reopenTask(id));
    this.tasks.update(items => items.map(i => i.id === id ? normalized : i));
    return normalized;
  }
  async deleteTask(id: string): Promise<void> {
    await this.api.deleteTask(id);
    this.tasks.update(items => items.filter(i => i.id !== id));
    this.subtasks.update(items => items.filter(s => s.taskId !== id));
  }
  async moveTask(id: string, listId: string): Promise<TaskItem> {
    const task = normalizeTask(await this.api.moveTask(id, listId));
    this.tasks.update(items => items.map(i => i.id === id ? task : i));
    return task;
  }
  async toggleMyDay(id: string): Promise<TaskItem> {
    const task = this.requireTask(id);
    return this.updateTask(id, { myDay: !task.myDay });
  }
  async reorderTasks(orderedIds: string[]): Promise<void> {
    for (let i = 0; i < orderedIds.length; i++) {
      const id = orderedIds[i];
      const task = this.tasks().find(t => t.id === id);
      if (!task || task.position === i) continue;
      const updated = normalizeTask(await this.api.updateTask(id, {
        listId: task.listId, title: task.title, notes: task.notes ?? '', dueAtUtc: task.dueAtUtc ?? null,
        reminderAtUtc: task.reminderAtUtc ?? null, isImportant: !!task.isImportant, isCompleted: !!task.isCompleted,
        completedAtUtc: task.completedAtUtc ?? null, myDay: !!task.myDay, position: i,
      }));
      this.tasks.update(items => items.map(it => it.id === id ? updated : it));
    }
  }

  async addSubtask(taskId: string, title: string): Promise<Subtask> {
    const created = normalizeSubtask(await this.api.addStep(taskId, { title: title.trim() }));
    this.subtasks.update(items => [...items, created]);
    return created;
  }
  async updateSubtask(id: string, patch: Partial<Pick<Subtask, 'title' | 'isCompleted' | 'position'>>): Promise<Subtask> {
    const current = this.subtasks().find(s => s.id === id);
    if (!current) throw new Error('Subtask not found');
    const next = { ...current, ...patch, title: (patch.title !== undefined ? patch.title : current.title).trim() };
    const updated = normalizeSubtask(await this.api.updateStep(next.taskId, id, { title: next.title, isCompleted: !!next.isCompleted, position: next.position ?? 0 }));
    this.subtasks.update(items => items.map(s => s.id === id ? updated : s));
    return updated;
  }
  async deleteSubtask(id: string): Promise<void> {
    const current = this.subtasks().find(s => s.id === id);
    if (!current) return;
    await this.api.deleteStep(current.taskId, id);
    this.subtasks.update(items => items.filter(s => s.id !== id));
  }

  private requireUserId(): string { if (!this.activeUserId) throw new Error('No active user loaded'); return this.activeUserId; }
  private requireList(id: string): TaskList { const v = this.lists().find(l => l.id === id); if (!v) throw new Error('List not found'); return v; }
  private requireTask(id: string): TaskItem { const v = this.tasks().find(t => t.id === id); if (!v) throw new Error('Task not found'); return v; }
  private nextTaskPosition(listId: string): number {
    const tasks = this.tasks().filter(t => t.listId === listId && !t.deletedAtUtc);
    return tasks.length === 0 ? 0 : Math.max(...tasks.map(t => t.position)) + 1;
  }
  private message(err: unknown): string {
    if (err instanceof ApiError) return err.message;
    if (err instanceof Error) return err.message;
    return 'Request failed.';
  }
}
