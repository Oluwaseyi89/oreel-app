import { OrderStatus } from '../../core/models/catalog.models';

export type StatusTone = 'progress' | 'done' | 'muted';

export interface StatusPresentation {
  /** Plain-language label shown to shoppers instead of the raw enum (Plan.md §7.4). */
  label: string;
  tone: StatusTone;
  /** Position on the visible tracker, or -1 if the order left the happy path. */
  step: number;
}

/** Tracker steps shown to shoppers. */
export const ORDER_STEPS = ['Placed', 'Paid', 'Preparing', 'On its way', 'Delivered'] as const;

/**
 * Presentation for every state of the backend order state machine. A new state
 * is added here only — components read this map instead of branching on status.
 */
export const ORDER_STATUS: Record<OrderStatus, StatusPresentation> = {
  Pending: { label: 'Awaiting payment', tone: 'progress', step: 0 },
  PaymentProcessing: { label: 'Confirming payment', tone: 'progress', step: 0 },
  Paid: { label: 'Payment received', tone: 'progress', step: 1 },
  Fulfilling: { label: 'Being prepared', tone: 'progress', step: 2 },
  Shipped: { label: 'On its way', tone: 'progress', step: 3 },
  Delivered: { label: 'Delivered', tone: 'done', step: 4 },
  Cancelled: { label: 'Cancelled', tone: 'muted', step: -1 },
  Refunded: { label: 'Refunded', tone: 'muted', step: -1 },
};
