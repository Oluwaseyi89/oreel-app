/**
 * Client-side shapes for the catalog, picks and orders.
 * They mirror the oreel-api data model (Plan.md §3.3) closely enough that the mock
 * data source can be swapped for real endpoints without touching the UI.
 */

/** Top-level business lines. Each brings its own vocabulary (see Department). */
export type DepartmentSlug = 'fashion' | 'hair' | 'beauty' | 'fragrance';

export type CategorySlug =
  // fashion
  | 'dresses'
  | 'tops'
  | 'outerwear'
  | 'skirts'
  | 'trousers'
  | 'bags'
  | 'shoes'
  // hair
  | 'wigs'
  | 'extensions'
  | 'haircare'
  // beauty
  | 'makeup'
  | 'skincare'
  // fragrance
  | 'perfume'
  | 'body-mists';

export type Silhouette =
  | 'dress'
  | 'top'
  | 'jacket'
  | 'skirt'
  | 'trousers'
  | 'bag'
  | 'heel'
  | 'wig'
  | 'bundle'
  | 'lipstick'
  | 'palette'
  | 'jar'
  | 'serum'
  | 'perfume';

/**
 * A business line and the copy that differs across it. Screens read these labels
 * instead of branching on the department, so adding a line is a data change only.
 */
export interface Department {
  slug: DepartmentSlug;
  label: string;
  tagline: string;
  silhouette: Silhouette;
  tone: string;
  /** Label for the colour axis: "Colour", "Shade". */
  colorLabel: string;
  /** Label for the size axis: "Size", "Length", "Volume". */
  sizeLabel: string;
  /** Accordion heading for product details: "Details & care", "Ingredients & use". */
  detailsLabel: string;
  returnsNote: string;
}

export interface Category {
  slug: CategorySlug;
  department: DepartmentSlug;
  label: string;
  silhouette: Silhouette;
  tone: string;
}

export interface ProductColor {
  name: string;
  hex: string;
}

export type ProductBadge = 'New' | 'Sale' | 'Limited';

export interface Product {
  id: string;
  name: string;
  brand: string;
  category: CategorySlug;
  silhouette: Silhouette;
  /** Canonical base price in USD minor units (cents), converted at display time. */
  priceCents: number;
  compareAtCents?: number;
  /** Colours, or shades for cosmetics and hair. */
  colors: ProductColor[];
  /** Sizes, lengths (hair) or volumes (fragrance). */
  sizes: string[];
  /** Per-size price overrides, e.g. 100 ml vs 30 ml. Sizes not listed cost priceCents. */
  sizePriceCents?: Partial<Record<string, number>>;
  badge?: ProductBadge;
  description: string;
  details: string[];
  rating: number;
  reviewCount: number;
}

/** A user-curated board of products — the social "picks" unit. */
export interface Pick {
  id: string;
  title: string;
  curator: string;
  curatorHandle: string;
  productIds: string[];
  saves: number;
  mood: string;
}

/** Mirrors the backend order state machine (Plan.md §3.6). */
export type OrderStatus =
  | 'Pending'
  | 'PaymentProcessing'
  | 'Paid'
  | 'Fulfilling'
  | 'Shipped'
  | 'Delivered'
  | 'Cancelled'
  | 'Refunded';

export type PaymentMethod = 'card' | 'crypto';

export interface OrderLine {
  productId: string;
  colorIndex: number;
  size: string;
  qty: number;
  unitPriceCents: number;
}

export interface Order {
  id: string;
  placedAt: string;
  status: OrderStatus;
  payment: PaymentMethod;
  lines: OrderLine[];
}
