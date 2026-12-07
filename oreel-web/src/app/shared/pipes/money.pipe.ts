import { Pipe, PipeTransform, inject } from '@angular/core';
import { CurrencyService } from '../../core/services/currency.service';

/**
 * Formats canonical USD cents in the shopper's selected currency.
 * Impure so it re-renders when the currency signal changes.
 */
@Pipe({ name: 'money', pure: false })
export class MoneyPipe implements PipeTransform {
  private readonly currency = inject(CurrencyService);

  transform(usdCents: number | null | undefined): string {
    return usdCents == null ? '' : this.currency.format(usdCents);
  }
}
