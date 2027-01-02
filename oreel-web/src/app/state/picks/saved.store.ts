import { HttpClient } from '@angular/common/http';
import { isPlatformBrowser } from '@angular/common';
import { Injectable, PLATFORM_ID, WritableSignal, computed, effect, inject, signal, untracked } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ProductSummaryDto } from '../../core/api/api.models';
import { AuthService } from '../../core/auth/auth.service';
import { PickRepository } from '../../core/data/repositories';
import { apiPath } from '../../core/api/api-paths';

export type SaveOutcome = 'saved' | 'removed' | 'sign-in-required';

const toggleIn = (list: string[], id: string): string[] =>
  list.includes(id) ? list.filter((x) => x !== id) : [id, ...list];

/**
 * Hearted products (wishlist) and saved Picks, stored on oreel-api against the shopper's account.
 * Toggles are optimistic and roll back if the server refuses.
 */
@Injectable({ providedIn: 'root' })
export class SavedStore {
  private readonly http = inject(HttpClient);
  private readonly auth = inject(AuthService);
  private readonly picks = inject(PickRepository);
  private readonly products = signal<string[]>([]);
  private readonly savedPicks = signal<string[]>([]);

  readonly productIds = this.products.asReadonly();
  readonly pickIds = this.savedPicks.asReadonly();
  readonly productCount = computed(() => this.products().length);

  constructor() {
    if (!isPlatformBrowser(inject(PLATFORM_ID))) return;
    const userId = computed(() => this.auth.user()?.id ?? null);
    effect(() => {
      const id = userId();
      untracked(() => (id ? void this.load() : this.clear()));
    });
  }

  isProductSaved(id: string): boolean {
    return this.products().includes(id);
  }

  isPickSaved(id: string): boolean {
    return this.savedPicks().includes(id);
  }

  toggleProduct(slug: string): Promise<SaveOutcome> {
    return this.toggle(this.products, slug, apiPath(`me/wishlist/${slug}`));
  }

  togglePick(slug: string): Promise<SaveOutcome> {
    return this.toggle(this.savedPicks, slug, apiPath(`picks/${slug}/save`));
  }

  private async toggle(list: WritableSignal<string[]>, slug: string, url: string): Promise<SaveOutcome> {
    if (!this.auth.isSignedIn()) return 'sign-in-required';
    const saving = !list().includes(slug);
    list.update((items) => toggleIn(items, slug));
    try {
      await firstValueFrom(saving ? this.http.put(url, null) : this.http.delete(url));
      return saving ? 'saved' : 'removed';
    } catch (error) {
      list.update((items) => toggleIn(items, slug));
      throw error;
    }
  }

  private async load(): Promise<void> {
    try {
      const [wishlist] = await Promise.all([
        firstValueFrom(this.http.get<ProductSummaryDto[]>(apiPath('me/wishlist'))),
        this.picks.load(),
      ]);
      this.products.set(wishlist.map((p) => p.slug));
      this.savedPicks.set(this.picks.all().filter((p) => p.savedByMe).map((p) => p.id));
    } catch {
      /* keep what we have; the next toggle reports any real problem */
    }
  }

  private clear(): void {
    this.products.set([]);
    this.savedPicks.set([]);
  }
}
