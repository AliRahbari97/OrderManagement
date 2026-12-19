# Domain Model

## Context map

```
          OrderPlacedV1 / OrderCancelledV1
   +----------+ ------------------------> +----------+
   | Ordering |                           | Discount |
   +----------+ <------------------------ +----------+
        |      DiscountAppliedV1 / CouponRejectedV1
        |
        |  OrderConfirmedV1 / OrderCancelledV1
        v
   +------------+
   | Accounting |
   +------------+
```

- Contexts reference each other only by identifier (`OrderId`, `CustomerId`). No entity class is shared between services.
- Integration events are the published language between contexts. Domain events stay inside the service that raised them.
- Accounting translates order events into its own concepts. It has no `Order` class.

## Ordering

**Ubiquitous language:** Order, Order Item, Shipping Address, Subtotal, Discount, Total, Place, Confirm, Reject, Cancel.

### Aggregate: Order

| Element | Type |
|---|---|
| `Order` | Aggregate root |
| `OrderItem` | Entity |
| `Address` | Value object |
| `Money` | Value object (shared building block) |
| `AppliedDiscount` | Value object: amount, coupon code, description |

### Lifecycle

```
 Draft --Place(coupon?)--> Placed --ApplyDiscount--> Confirmed
   |                         |
   |                         +--RejectCoupon--> Rejected
   |                         |
   +---------Cancel----------+------Cancel (also from Confirmed)--> Cancelled
```

### Invariants

- Items can only be added or removed while the order is a draft.
- Adding a product that is already in the order increases its quantity. The unit price must match the existing line.
- An order uses a single currency, fixed when the order is created.
- An order cannot be placed without items.
- The discount cannot exceed the subtotal. `Total = Subtotal - Discount`.
- A discount can only be applied to a placed order. Applying it confirms the order.
- A rejected order cannot be cancelled.
- Cancelling a cancelled order has no effect.
- A discount result or coupon rejection that arrives after the order was cancelled is ignored. Receiving the same discount result twice has no effect.

### Events

| Publishes | Consumes |
|---|---|
| `OrderPlacedV1` (lines, subtotal, coupon code) | `DiscountAppliedV1` |
| `OrderConfirmedV1` (lines, subtotal, discount, total) | `CouponRejectedV1` |
| `OrderRejectedV1` (reason) | |
| `OrderCancelledV1` (whether the order was confirmed) | |

## Discount

**Ubiquitous language:** Coupon, Coupon Code, Promotion, Redemption, Usage Limit, Validity Period, Minimum Order Amount.

### Aggregates

**Coupon**
- `CouponCode` (value object, unique, upper case)
- `DiscountValue` (value object: a percentage or a fixed amount)
- `ValidityPeriod` (value object)
- `MaxRedemptions`, `MaxRedemptionsPerCustomer`, `MinimumOrderAmount`, `IsActive`
- `RedemptionCount`, protected by optimistic concurrency

**CouponRedemption**
- `CouponId`, `OrderId`, `CustomerId`, `Status` (`Redeemed`, `Released`)

Redemptions are a separate aggregate on purpose. A popular coupon can be redeemed thousands of times, and loading every redemption to apply one coupon would make the aggregate too large. The coupon keeps a counter to protect the global limit; the per-customer limit is checked with a query.

**Promotion**
- An automatic discount, for example 10% off orders above a minimum subtotal.

### Domain service: DiscountCalculator

Takes the order snapshot (customer, subtotal, coupon code) and the active promotions, and returns the best single discount.

### Events

| Consumes | Publishes |
|---|---|
| `OrderPlacedV1`: evaluate and redeem | `DiscountAppliedV1` (amount may be zero) |
| `OrderCancelledV1`: release the redemption | `CouponRejectedV1` (with a reason) |

## Accounting

**Ubiquitous language:** Invoice, Invoice Number, Credit Note, Journal Entry, Ledger Account, Debit, Credit, Posting, Reversal.

Financial records are never changed or deleted. A mistake or a cancellation is corrected with a new record that reverses the original.

### Aggregates

**Invoice**
- `InvoiceNumber` (value object, sequential without gaps per year, for example `INV-2026-000123`)
- At most one invoice per order
- `OrderId`, `CustomerId` and a snapshot of the lines and amounts
- Status: `Issued`, `Cancelled` (only through a credit note)

**CreditNote**
- References the invoice it cancels. Partial refunds are out of scope.

**JournalEntry**
- At least two lines. Each line is either a debit or a credit, with a positive amount.
- The sum of debits equals the sum of credits.
- Immutable. A reversal is a new entry with debits and credits swapped.

### Chart of accounts

| Account | Name |
|---|---|
| 1100 | Accounts Receivable |
| 4000 | Sales Revenue |
| 4100 | Sales Discounts (contra-revenue) |

### Posting example

Order confirmed with subtotal 1000, discount 100 and total 900:

```
Dr  1100 Accounts Receivable    900
Dr  4100 Sales Discounts        100
    Cr  4000 Sales Revenue           1000
                               -----  -----
                                1000   1000
```

When the order is cancelled, a credit note is issued and the same entry is posted with debits and credits swapped.

### Events

| Consumes | Effect |
|---|---|
| `OrderConfirmedV1` | Issues the invoice and posts its journal entry |
| `OrderCancelledV1` (phase 5) | Issues a credit note and posts the reversing entry |

Accounting records `InvoiceIssued` as a domain event. It is not published yet because no other service needs it.

The invoice recalculates its totals from the lines. If they do not match the total reported by Ordering, the message is rejected instead of posting a wrong amount.

Messages can arrive out of order. `OrderCancelled` may reach Accounting before `OrderConfirmed`, so Accounting must handle a cancellation for an order it has not invoiced yet.

## Business rules

| # | Situation | Rule |
|---|---|---|
| 1 | The coupon is rejected | The order is rejected. The customer creates a new order. |
| 2 | The Discount service is unavailable | The order stays placed. The message waits in a durable queue and is processed when the service is back. |
| 3 | No coupon is given | Automatic promotions still apply, for example a percentage off above a minimum subtotal. |
| 4 | Scope of a discount | Discounts apply to the order subtotal, not to individual lines. |
| 5 | Coupon and promotion both apply | They do not stack. The best single discount wins. |
| 6 | A confirmed order is cancelled | Allowed. Discount releases the redemption and Accounting reverses the invoice. |

## Out of scope

Customer, Catalog and pricing, Payment, Shipping, Inventory and Tax.
