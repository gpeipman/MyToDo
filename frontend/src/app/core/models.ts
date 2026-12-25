export interface BaseEntity {
  id: string;
  userId: string;
  createdAtUtc: string;
  updatedAtUtc: string;
  deletedAtUtc: string | null;
}

export interface TaskList extends BaseEntity {
  name: string;
  isDefault: boolean;
}

export interface TaskItem extends BaseEntity {
  listId: string;
  title: string;
  notes: string;
  dueAtUtc: string | null;
  reminderAtUtc: string | null;
  isImportant: boolean;
  isCompleted: boolean;
  completedAtUtc: string | null;
  myDay: boolean;
  position: number;
}

export interface Subtask extends BaseEntity {
  taskId: string;
  title: string;
  isCompleted: boolean;
  position: number;
}

export interface Session {
  userId: string;
  email: string;
  displayName: string;
  accessToken: string | null;
  expiresAtUtc: string | null;
}

export interface AuthResponse {
  accessToken: string;
  expiresAtUtc: string;
  profile: { id: string; email: string; displayName: string };
}

export function isExpired(expiresAtUtc: string | null | undefined, nowMs = Date.now()): boolean {
  if (!expiresAtUtc) return true;
  const ms = Date.parse(expiresAtUtc);
  if (Number.isNaN(ms)) return true;
  return ms <= nowMs + 5000;
}
