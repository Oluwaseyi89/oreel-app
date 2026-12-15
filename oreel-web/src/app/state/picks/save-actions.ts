import { Injectable, inject } from '@angular/core';
import { Router } from '@angular/router';
import { apiErrorMessage } from '../../core/api/api-error';
import { ToastService } from '../../core/services/toast.service';
import { SaveOutcome, SavedStore } from './saved.store';

/** What the heart buttons do: toggle, confirm with a toast, or send a guest to sign in. */
@Injectable({ providedIn: 'root' })
export class SaveActions {
  private readonly saved = inject(SavedStore);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  toggleProduct(slug: string): Promise<void> {
    return this.run(() => this.saved.toggleProduct(slug), 'Saved to your wishlist', 'Removed from wishlist');
  }

  togglePick(slug: string): Promise<void> {
    return this.run(() => this.saved.togglePick(slug), 'Pick saved', 'Pick removed');
  }

  private async run(toggle: () => Promise<SaveOutcome>, savedMessage: string, removedMessage: string): Promise<void> {
    try {
      const outcome = await toggle();
      if (outcome === 'sign-in-required') {
        this.toast.show('Sign in to save your favourites');
        await this.router.navigate(['/sign-in'], { queryParams: { returnUrl: this.router.url } });
        return;
      }
      this.toast.show(outcome === 'saved' ? savedMessage : removedMessage);
    } catch (error) {
      this.toast.show(apiErrorMessage(error));
    }
  }
}
