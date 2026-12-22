import { Component, ChangeDetectionStrategy } from '@angular/core';

@Component({
  selector: 'app-navigation',
  templateUrl: 'navigation.component.html',
  styles: `
    .app-nav {
      background: #0f172a;
      padding: 0.75rem 0;
    }

    .navbar-brand {
      color: #fff;
      font-size: 1.15rem;
    }

    .brand-mark {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      width: 30px;
      height: 30px;
      border-radius: 8px;
      background: #0f766e;
      color: #fff;
      font-size: 0.9rem;
    }

    .nav-link {
      color: #cbd5e1;
      font-size: 0.95rem;
    }

    .nav-link:hover,
    .nav-link.active {
      color: #fff;
    }
  `,
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false,
})
export class NavigationComponent {}
