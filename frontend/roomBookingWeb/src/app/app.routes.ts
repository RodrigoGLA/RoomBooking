import { Routes } from '@angular/router';
import { Login } from './pages/login/login';
import { Chatbox } from './pages/chatbox/chatbox';
import { authGuard } from './core/auth/auth.guard';

export const routes: Routes = [
  { path: '', component: Login, pathMatch: 'full' },
  { path: 'dashboard', component: Chatbox, canActivate: [authGuard] },
  { path: '**', redirectTo: '' },
];
