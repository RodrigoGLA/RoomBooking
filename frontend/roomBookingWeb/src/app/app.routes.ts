import { Routes } from '@angular/router';
import { Login } from './pages/login/login';
import { Dashboard } from './pages/dashboard/dashboard';
import { Chatbox } from './pages/chatbox/chatbox';
import { MyBookings } from './pages/my-bookings/my-bookings';
import { authGuard } from './core/auth/auth.guard';

export const routes: Routes = [
  { path: '', component: Login, pathMatch: 'full' },
  {
    path: 'dashboard',
    component: Dashboard,
    canActivate: [authGuard],
    children: [
      { path: '', redirectTo: 'chat', pathMatch: 'full' },
      { path: 'chat', component: Chatbox },
      { path: 'bookings', component: MyBookings },
    ],
  },
  { path: '**', redirectTo: '' },
];
