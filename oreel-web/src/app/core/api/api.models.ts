/**
 * Wire shapes of oreel-api responses and requests. Only the api/ and data/ layers see these;
 * the UI works with the view models in models/catalog.models.ts.
 */

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface ProblemDetails {
  title?: string;
  detail?: string;
  status?: number;
  code?: string;
}

// Catalog

export interface ColorDto {
  name: string;
  hex: string;
}

export interface VariantDto {
  id: string;
  sku: string;
  color: string;
  size: string;
  priceCents: number;
  compareAtCents: number | null;
  inStock: boolean;
}

export interface ProductDto {
  id: string;
  slug: string;
  name: string;
  brand: string;
  department: string;
  category: string;
  silhouette: string;
  priceCents: number;
  compareAtCents: number | null;
  colors: ColorDto[];
  sizes: string[];
  variants: VariantDto[];
  badge: string | null;
  description: string;
  details: string[];
  rating: number;
  reviewCount: number;
  isHazmat: boolean;
  inStock: boolean;
}

export interface CategoryDto {
  slug: string;
  label: string;
  silhouette: string;
  tone: string;
}

export interface DepartmentDto {
  slug: string;
  label: string;
  tagline: string;
  silhouette: string;
  tone: string;
  colorLabel: string;
  sizeLabel: string;
  detailsLabel: string;
  returnsNote: string;
  returnWindowDays: number;
  categories: CategoryDto[];
}

export interface ProductSummaryDto {
  productId: string;
  slug: string;
  name: string;
  brand: string;
  fromPriceCents: number;
  silhouette: string;
  tone: string;
}

// Social

export interface PickDto {
  id: string;
  slug: string;
  title: string;
  curator: string;
  curatorHandle: string;
  mood: string;
  saves: number;
  savedByMe: boolean;
  products: ProductSummaryDto[];
}

// Identity

export interface UserProfileDto {
  id: string;
  email: string;
  displayName: string;
  handle: string;
  preferredCurrency: string;
  roles: string[];
}

/** The session lives in HttpOnly cookies; the body only describes who signed in. */
export interface SessionResponse {
  user: UserProfileDto;
  accessTokenExpiresAt: string;
}

// Bag

export interface CartLineDto {
  variantId: string;
  productId: string;
  productSlug: string;
  productName: string;
  brand: string;
  color: string;
  size: string;
  quantity: number;
  unitPriceCents: number;
  compareAtCents: number | null;
  lineTotalCents: number;
  inStock: boolean;
  isHazmat: boolean;
  department: string;
  silhouette: string;
  tone: string;
}

export interface CartDto {
  id: string;
  lines: CartLineDto[];
  itemCount: number;
  subtotalCents: number;
  shippingCents: number;
  totalCents: number;
  freeShippingThresholdCents: number;
  freeShippingRemainingCents: number;
}

// Orders & checkout

export interface ShippingAddress {
  fullName: string;
  phone: string;
  line1: string;
  line2?: string | null;
  city: string;
  region?: string | null;
  postalCode?: string | null;
  /** ISO 3166-1 alpha-2, e.g. NG. */
  country: string;
}

export interface OrderLineDto {
  variantId: string;
  productId: string;
  productSlug: string;
  productName: string;
  brand: string;
  sku: string;
  color: string;
  size: string;
  quantity: number;
  unitPriceCents: number;
  lineTotalCents: number;
  department: string;
  silhouette: string;
  tone: string;
  returnableUntil: string | null;
}

export interface OrderDto {
  id: string;
  number: string;
  placedAt: string;
  status: string;
  payment: string;
  currency: string;
  fxRate: number;
  subtotalCents: number;
  shippingCents: number;
  totalCents: number;
  chargeTotalMinor: number;
  shippingAddress: ShippingAddress;
  lines: OrderLineDto[];
  carrier: string | null;
  trackingNumber: string | null;
  canCancel: boolean;
}

export interface CheckoutRequest {
  cartId: string;
  shippingAddress: ShippingAddress;
  currency: string;
  paymentMethod: 'card' | 'crypto';
}

export interface PaymentSession {
  paymentId: string;
  provider: string;
  reference: string;
  redirectUrl: string | null;
}

export interface CheckoutResult {
  order: OrderDto;
  payment: PaymentSession;
}

export interface FxRateDto {
  currency: string;
  ratePerUsd: number;
  updatedAt: string;
}
