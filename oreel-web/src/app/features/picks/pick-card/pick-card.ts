import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { Pick } from '../../../core/models/catalog.models';
import { CatalogService } from '../../../core/services/catalog.service';
import { ToastService } from '../../../core/services/toast.service';
import { SavedStore } from '../../../state/picks/saved.store';
import { Icon } from '../../../shared/components/icon/icon';
import { ProductArt } from '../../../shared/components/product-art/product-art';
import { InitialsPipe } from '../../../shared/pipes/initials.pipe';

/** A Pick board preview: product collage, title, curator and save action. */
@Component({
  selector: 'app-pick-card',
  imports: [RouterLink, DecimalPipe, InitialsPipe, Icon, ProductArt],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @let p = pick();
    <a class="card" [routerLink]="['/picks', p.id]">
      <div class="collage n{{ products().length }}">
        @for (prod of products(); track prod.id) {
          <app-product-art [silhouette]="prod.silhouette" [color]="prod.colors[0].hex" />
        }
        <span class="mood">{{ p.mood }}</span>
      </div>
      <div class="meta">
        <h3>{{ p.title }}</h3>
        <div class="row">
          <span class="avatar" aria-hidden="true">{{ p.curator | initials }}</span>
          <span class="handle">&#64;{{ p.curatorHandle }}</span>
          <button
            type="button"
            class="save"
            [class.is-saved]="isSaved()"
            [attr.aria-pressed]="isSaved()"
            [attr.aria-label]="isSaved() ? 'Unsave pick' : 'Save pick'"
            (click)="toggle($event)"
          >
            <app-icon name="heart" [size]="16" [filled]="isSaved()" />
            {{ saves() | number }}
          </button>
        </div>
      </div>
    </a>
  `,
  styleUrl: './pick-card.scss',
})
export class PickCard {
  private readonly catalog = inject(CatalogService);
  private readonly saved = inject(SavedStore);
  private readonly toast = inject(ToastService);

  readonly pick = input.required<Pick>();

  protected readonly products = computed(() => this.catalog.productsFor(this.pick().productIds).slice(0, 4));
  protected readonly isSaved = computed(() => this.saved.pickIds().includes(this.pick().id));
  protected readonly saves = computed(() => this.pick().saves + (this.isSaved() ? 1 : 0));

  protected toggle(event: Event): void {
    event.preventDefault();
    event.stopPropagation();
    this.toast.show(this.saved.togglePick(this.pick().id) ? 'Pick saved' : 'Pick removed');
  }
}
