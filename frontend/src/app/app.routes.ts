import { Routes } from '@angular/router';
import { AppShell } from './app-shell';
import { Auth } from './auth';
import { TaskList } from './task-list';
import { authGuard, guestGuard } from './auth.guard';

export const routes: Routes = [
  { path: 'login', component: Auth, canMatch: [guestGuard], data: { mode: 'login' } },
  { path: 'register', component: Auth, canMatch: [guestGuard], data: { mode: 'register' } },
  {
    path: '',
    component: AppShell,
    canMatch: [authGuard],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'tasks/all' },
      { path: 'tasks/:filter', component: TaskList },
      { path: 'lists/:listId', component: TaskList },
    ],
  },
  { path: '**', redirectTo: 'tasks/all' },
];
