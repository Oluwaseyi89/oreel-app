import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { apiErrorMessage } from '../../../core/api/api-error';
import { ToastService } from '../../../core/services/toast.service';
import { CheckoutService } from '../../../state/cart/checkout.service';
import { Icon } from '../../../shared/components/icon/icon';

/**
 * Stand-in for a payment provider's hosted page while oreel-api runs its sandbox provider
 * (development only). Approving or declining settles the payment exactly as a signed webhook would.
 */
@Component({
  selector: 'app-sandbox-payment',
  imports: [Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="container">
      <p class="eyebrow">Sandbox payment</p>
      <h1 class="display">Test checkout</h1>
      <p class="muted">No real money moves. Choose how this payment should end.</p>

      <dl>
        @if (order) {
          <div><dt>Order</dt><dd>{{ order }}</dd></div>
        }
        <div><dt>Reference</dt><dd>{{ reference }}</dd></div>
      </dl>

      <div class="actions">
        <button type="button" class="btn btn-primary btn-block" [disabled]="busy()" (click)="settle(true)">
          <app-icon name="shield" [size]="18" /> Approve payment
        </button>
        <button type="button" class="btn btn-ghost btn-block" [disabled]="busy()" (click)="settle(false)">Decline payment</button>
      </div>
    </section>
  `,
  styles: `
    :host {
      display: block;
      padding-block: var(--space-6);
    }
    .container {
      max-width: 460px;
    }
    h1 {
      margin-block: var(--space-2);
      font-size: clamp(2rem, 8vw, 3rem);
    }
    dl {
      display: grid;
      gap: var(--space-2);
      margin-block: var(--space-5);
      padding: var(--space-4);
      border-radius: var(--radius-lg);
      background: var(--surface);

      div {
        display: flex;
        justify-content: space-between;
        gap: var(--space-3);
      }
      dt {
        color: var(--text-muted);
      }
      dd {
        font-weight: 700;
        word-break: break-all;
      }
    }
    .actions {
      display: grid;
      gap: var(--space-2);
    }
  `,
})
export class SandboxPayment {
  private readonly checkout = inject(CheckoutService);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly route = inject(ActivatedRoute).snapshot;

  protected readonly reference = this.route.paramMap.get('reference') ?? '';
  protected readonly order = this.route.queryParamMap.get('order');
  protected readonly busy = signal(false);

  protected async settle(approve: boolean): Promise<void> {
    this.busy.set(true);
    try {
      await this.checkout.completeSandboxPayment(this.reference, approve);
      this.toast.show(approve ? 'Payment approved' : 'Payment declined');
      await this.router.navigate(['/orders'], { queryParams: this.order ? { placed: this.order } : {} });
    } catch (error) {
      this.toast.show(apiErrorMessage(error));
    } finally {
      this.busy.set(false);
    }
  }
}
