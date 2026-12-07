import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter, map } from 'rxjs';
import { CatalogService } from '../../../core/services/catalog.service';
import { ThemeService } from '../../../core/services/theme.service';
import { ToastService } from '../../../core/services/toast.service';
import { CartStore } from '../../../state/cart/cart.store';
import { SavedStore } from '../../../state/picks/saved.store';
import { BottomTabNav } from '../../../shared/components/bottom-tab-nav/bottom-tab-nav';
import { Icon } from '../../../shared/components/icon/icon';

/**
 * The app frame. Designed at the mobile breakpoint first (glass top bar + floating
 * bottom tab bar), then enhanced at desktop into an editorial header with inline
 * navigation, where the tab bar is retired.
 */
@Component({
  selector: 'app-mobile-shell',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, BottomTabNav, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './mobile-shell.html',
  styleUrl: './mobile-shell.scss',
})
export class MobileShell {
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  protected readonly theme = inject(ThemeService);
  protected readonly toasts = inject(ToastService);
  protected readonly cart = inject(CartStore);
  protected readonly saved = inject(SavedStore);

  /** Routes like product detail opt out of the tab bar to make room for a sticky CTA. */
  protected readonly immersive = toSignal(
    this.router.events.pipe(
      filter((e) => e instanceof NavigationEnd),
      map(() => {
        let r = this.route.snapshot;
        while (r.firstChild) r = r.firstChild;
        return !!r.data['immersive'];
      }),
    ),
    { initialValue: false },
  );

  private readonly catalog = inject(CatalogService);

  /** Desktop header: new-in, one link per department (from data), then Discover. */
  protected readonly desktopLinks = [
    { label: 'New in', path: '/shop', query: { sort: 'newest' } as Record<string, string> },
    ...this.catalog.departments().map((d) => ({ label: d.label, path: '/shop', query: { dept: d.slug } as Record<string, string> })),
    { label: 'Discover', path: '/discover', query: {} as Record<string, string> },
  ];
}
