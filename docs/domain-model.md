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

**Ubiquitous language:** Coupon, Coupon Code, Promotion, Redemption, Evaluation, Usage Limit, Validity Period, Minimum Order Amount.

### Value objects

| Value object | Rules |
|---|---|
| `CouponCode` | 3 to 50 letters, digits, `-` or `_`. Stored in upper case, so codes are case-insensitive. |
| `DiscountValue` | A percentage (more than 0, at most 100) or a fixed amount in one currency. The discount is rounded to cents and never exceeds the subtotal. A percentage works for any currency; a fixed amount only for its own. |
| `ValidityPeriod` | Starts at a UTC time (inclusive) and optionally ends (exclusive). |

### Aggregates

**Coupon**
- `CouponCode` (unique), description, `DiscountValue`, `ValidityPeriod`
- `MinimumOrderAmount`, `MaxRedemptions`, `MaxRedemptionsPerCustomer` (all optional), `IsActive`
- `RedemptionCount`, protected by optimistic concurrency
- `Redeem` checks every rule again and creates the redemption
- `ReleaseRedemption` gives a use back: the redemption becomes `Released`, the counter goes down, and the use no longer counts towards either limit. Releasing twice has no effect.

**CouponRedemption**
- `CouponId`, `OrderId` (unique), `CustomerId`, discount amount, `Status` (`Redeemed`, `Released`)

Redemptions are a separate aggregate on purpose. A popular coupon can be redeemed thousands of times, and loading every redemption to apply one coupon would make the aggregate too large. The coupon keeps a counter to protect the global limit; the per-customer limit is checked with a query.

**Promotion**
- An automatic discount, for example 5% off orders of at least 100 EUR: name, `DiscountValue`, `ValidityPeriod`, optional `MinimumOrderAmount`, `IsActive`.

**OrderCancellation**
- Records that an order was cancelled, and which redemption was released because of it.
- At most one per order. A late `OrderPlaced` for a cancelled order is ignored.

**DiscountEvaluation**
- The discount decided for one order: the outcome (`Applied` or `CouponRejected`), the amount, the coupon or promotion that won, or the rejection reason.
- At most one per order, so a redelivered `OrderPlaced` is ignored.
- Raises the domain events that are published as `DiscountAppliedV1` and `CouponRejectedV1`.

### Coupon rules

A coupon is rejected, with the reason sent to Ordering, when:

| Rule | Reason |
|---|---|
| No coupon has the code | `Coupon 'X' does not exist.` |
| It was deactivated | `Coupon 'X' is not active.` |
| Its period has not started or has ended | `... is not valid yet.` / `... has expired.` |
| Its fixed amount or minimum is in another currency | `... cannot be used for USD orders.` |
| The subtotal is below its minimum | `... requires a minimum order amount of 50.00 EUR.` |
| `MaxRedemptions` is reached | `... has reached its redemption limit.` |
| The customer reached `MaxRedemptionsPerCustomer` | `... has already been used the maximum number of times by this customer.` |

### Domain service: DiscountCalculator

Takes the order snapshot (customer, subtotal, coupon code), the coupon for that code and the active promotions, and returns one decision:

1. A coupon that was entered but cannot be used rejects the order, even if a promotion would apply.
2. Otherwise the largest single discount wins. Coupons and promotions do not stack.
3. On a tie a promotion wins, so a limited coupon is not spent. A coupon that loses is not redeemed.
4. When nothing applies, the discount is zero.

### Events

| Consumes | Publishes |
|---|---|
| `OrderPlacedV1`: evaluate and redeem | `DiscountAppliedV1` (amount may be zero) |
| `OrderCancelledV1`: release the redemption, record the cancellation | `CouponRejectedV1` (with a reason) |

## Accounting

**Ubiquitous language:** Invoice, Invoice Number, Credit Note, Journal Entry, Ledger Account, Debit, Credit, Posting, Reversal.

Financial records are never changed or deleted. A mistake or a cancellation is corrected with a new record that reverses the original.

### Aggregates

**Invoice**
- `InvoiceNumber` (value object, sequential without gaps per year, for example `INV-2026-000123`)
- At most one invoice per order
- `OrderId`, `CustomerId` and a snapshot of the lines and amounts
- Status: `Issued`, `Cancelled` (only through a credit note)
- `Cancel` issues the credit note. An invoice can be cancelled once.

**CreditNote**
- `CreditNoteNumber` (sequential without gaps per year, for example `CN-2026-000001`)
- References the invoice it cancels and copies its amounts. At most one per invoice; partial refunds are out of scope.
- Created only by `Invoice.Cancel`, so a credit note cannot exist without a cancelled invoice.

**OrderCancellation**
- Records that an order was cancelled, and the credit note issued for it, if the order had been invoiced.
- At most one per order. A late `OrderConfirmed` for a cancelled order issues no invoice: an order that was never invoiced needs no credit note.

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

When the order is cancelled, a credit note is issued and the same entry is posted with debits and credits swapped:

```
Dr  4000 Sales Revenue         1000
    Cr  1100 Accounts Receivable      900
    Cr  4100 Sales Discounts          100
```

Together the two entries leave every account where it was.

### Events

| Consumes | Effect |
|---|---|
| `OrderConfirmedV1` | Issues the invoice and posts its journal entry |
| `OrderCancelledV1` | Issues a credit note and posts the reversing entry, or only records the cancellation if there is no invoice |

Accounting records `InvoiceIssued` as a domain event. It is not published yet because no other service needs it.

The invoice recalculates its totals from the lines. If they do not match the total reported by Ordering, the message is rejected instead of posting a wrong amount.

Messages can arrive out of order. `OrderCancelled` may reach Accounting before `OrderConfirmed`; the cancellation record makes sure such an order is never invoiced.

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
