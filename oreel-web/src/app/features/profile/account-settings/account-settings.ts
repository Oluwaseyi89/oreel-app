import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { apiErrorMessage } from '../../../core/api/api-error';
import { AuthService } from '../../../core/auth/auth.service';
import { CURRENCIES, CurrencyCode, CurrencyService } from '../../../core/services/currency.service';
import { ThemePreference, ThemeService } from '../../../core/services/theme.service';
import { ToastService } from '../../../core/services/toast.service';
import { CartStore } from '../../../state/cart/cart.store';
import { SavedStore } from '../../../state/picks/saved.store';
import { Icon, IconName } from '../../../shared/components/icon/icon';
import { InitialsPipe } from '../../../shared/pipes/initials.pipe';

interface MenuItem {
  label: string;
  icon: IconName;
  path?: string;
}

@Component({
  selector: 'app-account-settings',
  imports: [RouterLink, Icon, InitialsPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './account-settings.html',
  styleUrl: './account-settings.scss',
})
export class AccountSettings {
  protected readonly theme = inject(ThemeService);
  protected readonly currency = inject(CurrencyService);
  protected readonly saved = inject(SavedStore);
  protected readonly cart = inject(CartStore);
  protected readonly auth = inject(AuthService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  protected readonly firstName = computed(() => this.auth.user()?.displayName.split(' ')[0] ?? '');
  protected readonly signingOut = signal(false);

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

  protected async setCurrency(code: string): Promise<void> {
    this.currency.set(code as CurrencyCode);
    this.toast.show(`Prices now shown in ${code}`);
    if (!this.auth.isSignedIn()) return;
    try {
      await this.auth.updateProfile({ preferredCurrency: code });
    } catch (error) {
      this.toast.show(apiErrorMessage(error, "We couldn't save your currency preference."));
    }
  }

  protected async signOut(): Promise<void> {
    this.signingOut.set(true);
    await this.auth.logout();
    this.signingOut.set(false);
    this.toast.show('Signed out');
    await this.router.navigateByUrl('/');
  }

  protected comingSoon(label: string): void {
    this.toast.show(`${label} is coming soon`);
  }
}
