import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CURRENCIES, CurrencyCode, CurrencyService } from '../../../core/services/currency.service';
import { ThemePreference, ThemeService } from '../../../core/services/theme.service';
import { ToastService } from '../../../core/services/toast.service';
import { CartStore } from '../../../state/cart/cart.store';
import { SavedStore } from '../../../state/picks/saved.store';
import { Icon, IconName } from '../../../shared/components/icon/icon';

interface MenuItem {
  label: string;
  icon: IconName;
  path?: string;
}

@Component({
  selector: 'app-account-settings',
  imports: [RouterLink, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './account-settings.html',
  styleUrl: './account-settings.scss',
})
export class AccountSettings {
  protected readonly theme = inject(ThemeService);
  protected readonly currency = inject(CurrencyService);
  protected readonly saved = inject(SavedStore);
  protected readonly cart = inject(CartStore);
  private readonly toast = inject(ToastService);

  protected readonly currencies = CURRENCIES;
  protected readonly themeOptions: { key: ThemePreference; label: string; icon: IconName }[] = [
    { key: 'light', label: 'Pearl', icon: 'sun' },
    { key: 'dark', label: 'Chocolate', icon: 'moon' },
    { key: 'system', label: 'Auto', icon: 'monitor' },
  ];

  protected readonly menu: MenuItem[] = [
    { label: 'Orders & returns', icon: 'package', path: '/orders' },
    { label: 'Wishlist', icon: 'heart', path: '/wishlist' },
    { label: 'Addresses', icon: 'pin' },
    { label: 'Payment methods', icon: 'card' },
    { label: 'Notifications', icon: 'bell' },
  ];

  protected setCurrency(code: string): void {
    this.currency.set(code as CurrencyCode);
    this.toast.show(`Prices now shown in ${code}`);
  }

  protected comingSoon(label: string): void {
    this.toast.show(`${label} is coming soon`);
  }
}
