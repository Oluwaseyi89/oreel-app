import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { Silhouette } from '../../../core/models/catalog.models';

/**
 * Generated still-life "photography" for a product: a silhouette (garment, wig,
 * lipstick, bottle…) in the product's colour, lit on a soft studio sweep that follows the active theme.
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
  wig: {
    // Outer hair with the face cut out (rendered with evenodd fill).
    body: 'M100 26 C52 26 34 64 36 110 C38 150 24 196 30 238 Q50 230 66 238 Q84 228 100 238 Q116 228 134 238 Q150 230 170 238 C176 196 162 150 164 110 C166 64 148 26 100 26 Z M100 70 C80 70 70 90 70 116 C70 146 84 168 100 168 C116 168 130 146 130 116 C130 90 120 70 100 70 Z',
    detail: 'M100 28 Q94 46 96 70 M56 120 Q46 160 56 200 Q60 220 54 234 M144 120 Q154 160 144 200 Q140 220 146 234',
  },
  bundle: {
    body: 'M48 34 L74 34 C84 84 56 126 74 172 C84 200 70 220 76 238 L50 238 C46 210 62 190 52 160 C40 120 64 84 48 34 Z M87 34 L113 34 C123 84 95 126 113 172 C123 200 109 220 115 238 L89 238 C85 210 101 190 91 160 C79 120 103 84 87 34 Z M126 34 L152 34 C162 84 134 126 152 172 C162 200 148 220 154 238 L128 238 C124 210 140 190 130 160 C118 120 142 84 126 34 Z',
    detail: 'M44 34 L156 34 M44 42 L156 42',
  },
  lipstick: {
    body: 'M76 142 L124 142 L124 238 L76 238 Z M81 112 L119 112 L119 142 L81 142 Z M86 112 L86 62 Q86 46 102 38 L114 50 L114 112 Z',
    detail: 'M76 166 L124 166 M81 112 L119 112',
  },
  palette: {
    body: 'M30 128 L170 128 Q180 128 180 138 L180 222 Q180 232 170 232 L30 232 Q20 232 20 222 L20 138 Q20 128 30 128 Z M30 60 L170 60 Q180 60 180 70 L180 124 L20 124 L20 70 Q20 60 30 60 Z',
    detail: 'M48 166 a14 14 0 1 0 0.1 0 M84 166 a14 14 0 1 0 0.1 0 M120 166 a14 14 0 1 0 0.1 0 M156 166 a14 14 0 1 0 0.1 0 M48 204 a14 14 0 1 0 0.1 0 M84 204 a14 14 0 1 0 0.1 0 M120 204 a14 14 0 1 0 0.1 0 M156 204 a14 14 0 1 0 0.1 0 M40 76 L160 76 L160 112 L40 112 Z',
  },
  jar: {
    body: 'M44 118 L156 118 Q160 118 160 122 L160 150 L40 150 L40 122 Q40 118 44 118 Z M46 154 L154 154 L150 226 Q150 238 138 238 L62 238 Q50 238 50 226 Z',
    detail: 'M40 134 L160 134 M66 182 L134 182 L134 210 L66 210 Z',
  },
  serum: {
    body: 'M64 132 Q64 116 80 116 L120 116 Q136 116 136 132 L136 226 Q136 238 124 238 L76 238 Q64 238 64 226 Z M82 94 L118 94 L118 116 L82 116 Z M89 94 L89 58 Q89 34 100 34 Q111 34 111 58 L111 94 Z',
    detail: 'M78 160 L122 160 L122 204 L78 204 Z',
  },
  perfume: {
    body: 'M46 124 Q46 102 68 102 L132 102 Q154 102 154 124 L154 222 Q154 238 138 238 L62 238 Q46 238 46 222 Z M88 82 L112 82 L112 102 L88 102 Z M74 34 L126 34 L126 82 L74 82 Z',
    detail: 'M70 148 L130 148 L130 196 L70 196 Z M74 58 L126 58',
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
        <path [attr.d]="shape().body" [attr.fill]="color()" fill-rule="evenodd" />
        <path [attr.d]="shape().body" [attr.fill]="'url(#' + ids().shade + ')'" fill-rule="evenodd" />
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
