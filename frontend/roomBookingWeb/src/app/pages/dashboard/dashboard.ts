import { Component, inject } from '@angular/core';
import { Router, RouterOutlet } from '@angular/router';

import { AuthService } from '../../core/auth/auth.service';
import { NavItem } from '../../components/nav-item/nav-item';

@Component({
  selector: 'app-dashboard',
  imports: [RouterOutlet, NavItem],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.scss',
})
export class Dashboard {
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly userName = this.authService.currentUserName;

  protected logout(): void {
    this.authService.logout();
    this.router.navigateByUrl('/');
  }
}
