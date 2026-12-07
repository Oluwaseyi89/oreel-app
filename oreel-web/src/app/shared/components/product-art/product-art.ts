import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { Silhouette } from '../../../core/models/catalog.models';

/**
 * Generated still-life "photography" for a product: a garment silhouette in the
 * product's colour, lit on a soft studio sweep that follows the active theme.
 * Stands in for real product imagery until the media pipeline exists.
 */
const SHAPES: Record<Silhouette, { body: string; detail?: string }> = {
  dress: {
    body: 'M82 40 L90 28 Q100 40 110 28 L118 40 L124 92 Q150 160 168 236 Q100 250 32 236 Q50 160 76 92 Z',
    detail: 'M84 30 L80 12 M116 30 L120 12 M76 92 Q100 100 124 92',
  },
  top: {
    body: 'M72 44 Q100 60 128 44 L168 64 L184 168 L164 174 L150 104 L150 222 L50 222 L50 104 L36 174 L16 168 L32 64 Z',
    detail: 'M86 50 Q100 60 114 50 M50 210 L150 210',
  },
  jacket: {
    body: 'M70 42 L90 34 L100 58 L110 34 L130 42 L170 62 L186 182 L164 186 L150 112 L152 224 L48 224 L50 112 L36 186 L14 182 L30 62 Z',
    detail: 'M100 58 L100 224 M90 34 L80 96 L100 120 M110 34 L120 96 L100 120 M66 160 L86 160 M114 160 L134 160',
  },
  skirt: {
    body: 'M64 46 L136 46 L138 62 L166 232 Q100 246 34 232 L62 62 Z',
    detail: 'M62 62 L138 62 M80 62 L64 236 M100 62 L100 240 M120 62 L136 236',
  },
  trousers: {
    body: 'M58 34 L142 34 L144 52 L154 236 L114 236 L100 92 L86 236 L46 236 L56 52 Z',
    detail: 'M56 52 L144 52 M76 52 L72 236 M124 52 L128 236',
  },
  bag: {
    body: 'M42 112 L158 112 L168 226 Q100 236 32 226 Z',
    detail: 'M72 112 Q72 56 100 56 Q128 56 128 112 M42 140 L158 140 M92 140 L92 156 L108 156 L108 140',
  },
  heel: {
    body: 'M26 196 Q58 192 86 168 Q108 146 126 152 L170 176 Q182 192 166 204 L70 206 L62 232 L50 232 L46 204 Q30 206 26 196 Z',
    detail: 'M120 154 Q132 128 152 122 M86 168 Q124 176 166 194',
  },
};

@Component({
  selector: 'app-product-art',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <svg
      viewBox="0 0 200 260"
      preserveAspectRatio="xMidYMid meet"
      role="img"
      [attr.aria-label]="label()"
    >
      <defs>
        <linearGradient [attr.id]="ids().shade" x1="0" y1="0" x2="1" y2="1">
          <stop offset="0" stop-color="#fff" stop-opacity="0.32" />
          <stop offset="0.55" stop-color="#fff" stop-opacity="0" />
          <stop offset="1" stop-color="#000" stop-opacity="0.28" />
        </linearGradient>
      </defs>
      <ellipse cx="100" cy="244" rx="70" ry="7" class="floor" />
      <g [attr.transform]="tilt()">
        <path [attr.d]="shape().body" [attr.fill]="color()" />
        <path [attr.d]="shape().body" [attr.fill]="'url(#' + ids().shade + ')'" />
        @if (shape().detail; as d) {
          <path [attr.d]="d" fill="none" stroke="#000" stroke-opacity="0.18" stroke-width="1.5" stroke-linecap="round" />
        }
      </g>
    </svg>
  `,
  styles: `
    :host {
      display: block;
      width: 100%;
      height: 100%;
      background:
        radial-gradient(120% 70% at 50% 18%, color-mix(in srgb, var(--art-tint, var(--brand)) 16%, transparent), transparent 70%),
        linear-gradient(180deg, var(--surface) 0%, var(--surface-2) 100%);
    }
    svg {
      width: 100%;
      height: 100%;
      padding: 12% 14% 8%;
      filter: drop-shadow(0 18px 18px rgb(0 0 0 / 0.12));
    }
    .floor {
      fill: var(--text);
      opacity: 0.08;
    }
  `,
  host: { '[style.--art-tint]': 'color()' },
})
export class ProductArt {
  readonly silhouette = input.required<Silhouette>();
  readonly color = input.required<string>();
  readonly label = input('');
  /** Slight rotation for gallery variety, in degrees. */
  readonly angle = input(0);

  private static seq = 0;
  protected readonly ids = computed(() => ({ shade: `art-shade-${ProductArt.seq++}` }));
  protected readonly shape = computed(() => SHAPES[this.silhouette()]);
  protected readonly tilt = computed(() => (this.angle() ? `rotate(${this.angle()} 100 140)` : null));
}
