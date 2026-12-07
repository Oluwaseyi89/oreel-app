import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { CartStore } from '../../../state/cart/cart.store';
import { Icon, IconName } from '../icon/icon';

interface Tab {
  label: string;
  path: string;
  icon: IconName;
  exact?: boolean;
}

/**
 * Mobile bottom tab navigation — the same information architecture the future
 * native app will use (Plan.md §2.2): Home / Discover / Cart / Orders / Profile.
 */
@Component({
  selector: 'app-bottom-tab-nav',
  imports: [RouterLink, RouterLinkActive, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <nav aria-label="Primary">
      @for (tab of tabs; track tab.path) {
        <a
          [routerLink]="tab.path"
          routerLinkActive="is-active"
          [routerLinkActiveOptions]="{ exact: !!tab.exact }"
          #rla="routerLinkActive"
          [attr.aria-current]="rla.isActive ? 'page' : null"
        >
          <span class="pill">
            <app-icon [name]="tab.icon" [size]="22" [filled]="rla.isActive && tab.icon === 'heart'" />
            @if (tab.path === '/cart' && cart.count() > 0) {
              <span class="count" aria-label="items in bag">{{ cart.count() }}</span>
            }
          </span>
          <span class="label">{{ tab.label }}</span>
        </a>
      }
    </nav>
  `,
  styleUrl: './bottom-tab-nav.scss',
})
export class BottomTabNav {
  protected readonly cart = inject(CartStore);

  protected readonly tabs: Tab[] = [
    { label: 'Home', path: '/', icon: 'home', exact: true },
    { label: 'Discover', path: '/discover', icon: 'compass' },
    { label: 'Bag', path: '/cart', icon: 'bag' },
    { label: 'Orders', path: '/orders', icon: 'package' },
    { label: 'Profile', path: '/profile', icon: 'user' },
  ];
}
