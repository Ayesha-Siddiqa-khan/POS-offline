# PRD — Online Super Store POS (Next.js Web App)

## 1) Overview

### Product Name
Super Store POS Web

### One-line Description
A browser-based, online POS for super stores that supports barcode-driven checkout, centralized catalog and inventory, role-based operations, receipts, and reporting—built with Next.js.

### Problem Statement
Stores need a POS that works across multiple registers with a shared real-time inventory and sales system, supports fast scanning and checkout, enforces cashier/manager permissions, and provides reliable reporting—while remaining secure for web threats.

### Goals (V1)
- Fast **web-based checkout** optimized for barcode scanning.
- Centralized **catalog + pricing + tax rules**.
- Multi-register support with **role-based access control**.
- Reliable **sales recording** + **receipts** + **refunds/voids**.
- **Inventory tracking** per branch with low-stock alerts.
- Local and downloadable **reports** (CSV/PDF optional).
- Strong **security baseline** (OWASP) and **accessibility baseline** (WCAG 2.2 AA).

### Non-Goals (V1)
- Deep warehouse bin/location inventory.
- Advanced loyalty/CRM (optional later).
- Complex promotions engine (keep discounts simple).
- Offline-first POS (may add later with PWA).

---

## 2) Target Users & Roles

### Target Users
- Cashiers (daily sales)
- Managers (approvals, adjustments, reporting)
- Admin/Owner (store setup, users, pricing)

### Roles & Permissions (V1)
- **Cashier**
  - Create sales, add/remove items, adjust quantity, take payment, print/email receipt.
- **Manager**
  - All cashier actions plus refunds/voids, price override approvals, inventory adjustments, report export.
- **Admin/Owner**
  - Manage branches/registers, users/roles, tax rules, product catalog import/export, system settings.

---

## 3) Platform & Deployment

### Platform
- Web app (desktop-first for registers), responsive for tablets.

### Target Devices
- Chrome/Edge on Windows (register PCs), optional iPad/tablets.
- Supports **hardware barcode scanners** via keyboard wedge input.

### Availability / Uptime
- Goal: 99.5%+ monthly for production (depends on hosting).

---

## 4) Assumptions (V1 Defaults)

- Initial rollout targets small-to-mid retail operations.
- Always-online at registers (internet required); optional “degraded mode” later.
- Card payments are either:
  - **Recorded manually** in V1 (no gateway), OR
  - Integrated with a provider in V2 (Stripe Terminal, etc.).
- Common HID/keyboard-wedge scanners work out-of-the-box.
- Printing supported via browser print dialog and receipt page; hardware printer SDK support later.
- WCAG 2.2 AA is a baseline target for core flows.

---

## 5) Store Setup & Scale

### Branches & Registers
- Multiple branches.
- Multiple registers per branch.
- Register identity tracked via login + optional register/device label.

### Inventory Scope
- Inventory tracked per branch.
- Optional “stock transfers” later.

---

## 6) Core Screens (V1)

1. Login
2. POS / New Sale (scan/search + cart)
3. Checkout / Payment
4. Receipt (print/email)
5. Sales History (search + refund/void)
6. Products (browse/edit/import)
7. Inventory (stock on hand, adjustments)
8. Reports (daily sales, low stock, exports)
9. Admin Settings (branches, users, tax, store info)

---

## 7) Primary User Journeys (Top 6)

1. Cashier: Scan items → Cart → Checkout → Receipt print
2. Cashier: Search item → Add → Adjust quantity → Checkout
3. Manager: Refund/void a sale with authorization + audit trail
4. Manager: Inventory adjustment (damage/shrink/recount)
5. Admin: Create branch/register + add users + set tax rules
6. Admin/Manager: Run daily sales report → export CSV

---

## 8) Functional Requirements (V1)

### 8.1 Authentication & Sessions
- Email+password login (or username+PIN optional).
- Role-based access enforced on API and UI.
- Session management via secure cookies (recommended) or tokens.

### 8.2 Product Catalog & Pricing
- Products:
  - SKU/internal ID
  - Name, category
  - Price, cost (optional)
  - Barcodes: support multiple barcodes per SKU
  - Tax category (optional)
- Search:
  - barcode exact match
  - name partial match
  - SKU match
- Import/export:
  - CSV import for catalog (admin)
  - CSV export for backup

### 8.3 POS Cart & Scanning
- Barcode input field always focusable; scanner triggers “Enter”.
- Cart supports:
  - quantity edit
  - remove line
  - line notes (optional)
- Totals:
  - subtotal, discount, tax, total
- Rounding policy defined and consistent.

### 8.4 Checkout & Payments
- Payment types:
  - Cash
  - Card (manual record in V1)
  - Split payments optional (V1.1)
- Sale commit must be atomic:
  - sale header
  - sale lines
  - payment record
  - inventory deduction
  - audit log event

### 8.5 Receipts
- Receipt page optimized for 80mm print.
- Print via browser print dialog.
- Optional: email receipt (later if email service added).

### 8.6 Refunds / Voids Policy (V1 Defaults)
- **Void**: same-day (manager approval)
- **Refund**: within last 30 days (manager approval), referencing original sale if possible
- Must create an auditable negative transaction.

### 8.7 Inventory
- Stock on hand per branch.
- Inventory movements:
  - sale deduction
  - manager adjustment (reason required)
- Low stock thresholds per product.

### 8.8 Reports
- Daily sales:
  - total sales, transaction count
  - payment breakdown
  - refunds count/amount
- Inventory:
  - low stock list
  - adjustment history
- Export:
  - CSV required
  - PDF optional

### 8.9 Admin & Settings
- Manage branches + registers labels
- User management (create/disable/reset)
- Tax rules (simple single rate V1; multi-rate later)
- Store details for receipts

---

## 9) Non-Functional Requirements

### 9.1 Performance
- Barcode add-to-cart should feel instant (low latency UI).
- POS screen must handle large carts (50+ lines).
- Catalog search should remain fast (indexes/caching).

### 9.2 Reliability
- Prevent partial sale commits (transaction + idempotency key for checkout).
- Graceful error handling (network retries, user feedback).

### 9.3 Accessibility (WCAG 2.2 AA target)
- Keyboard-only operation for entire POS flow:
  - tab order
  - focus visible
  - no keyboard traps in modals
- Screen reader usable for critical flows:
  - proper labels
  - accessible error messages
  - live region for “item added”
- Color contrast meets WCAG AA.
- Touch targets and responsive UI for tablet use.

### 9.4 Security (Web Threat Model)
- OWASP Top 10 coverage:
  - auth/session security
  - RBAC enforcement server-side
  - input validation
  - CSRF protection if cookie sessions
  - rate limiting (login, critical endpoints)
  - audit logs for privileged actions
  - secure headers (CSP, HSTS, etc. where applicable)

---

## 10) Data Model (High Level)

### Core Entities
- Organization/Store
- Branch
- Register (optional)
- User (role)
- Product
- ProductBarcode
- InventoryStock (Branch x Product)
- InventoryMovement (immutable event)
- Sale
- SaleLine
- PaymentRecord
- Refund/Return (or modeled as negative Sale)
- Settings (tax/currency/receipt text)
- AuditLog (privileged actions + auth events)

---

## 11) Integrations (V1 vs Later)

### V1
- CSV import/export
- Basic printing (browser print)

### Later (V2+)
- Payment gateway (Stripe/Adyen/etc.)
- Email/SMS receipts
- Inventory supplier integrations
- Real-time multi-register sync enhancements (websockets)
- Offline/PWA mode with conflict resolution

---

## 12) Success Metrics (V1)

- Checkout completion rate ≥ 99.5%
- Median “scan → item in cart” time feels instant to cashier
- End-to-end POS flow operable via keyboard only
- Refund/void actions always recorded with manager identity + timestamp
- Reports export correctly for end-of-day close

---

## 13) Open Questions (to finalize before build)

1. Payment scope: manual record only in V1, or gateway integration required?
2. Must the system support real-time stock updates across registers (websockets) in V1?
3. Tax complexity: single rate or category-based taxes?
4. Discount policy: cashier discounts allowed or manager approval required?
5. Receipt delivery: print only vs email receipts in V1?
6. Multi-currency or single currency?
7. Hosting preference: Vercel vs AWS vs on-prem?

---

## 14) Key Risks & Mitigations

- **Risk:** Unauthorized refunds/discount abuse  
  - **Mitigation:** strict RBAC server-side + audit logs + manager approval workflows
- **Risk:** Partial sale commit / double charge  
  - **Mitigation:** DB transactions + idempotency keys + clear checkout state machine
- **Risk:** Slow performance on large catalogs  
  - **Mitigation:** indexed search + server-side pagination + caching
- **Risk:** Web security misconfigurations  
  - **Mitigation:** secure headers, CSRF protection, rate limiting, dependency scanning
- **Risk:** Accessibility regressions  
  - **Mitigation:** a11y component patterns + keyboard test checklist + CI guardrails

---

## 15) V1 MVP Scope Summary
- Auth + roles (cashier/manager/admin)
- Catalog + barcode mapping + search
- POS cart + checkout + receipts (print)
- Sales history + refund/void (manager)
- Inventory per branch + adjustments + low stock
- Reports (daily sales) + CSV export
- Accessibility baseline (keyboard + screen reader) for core flows
- Security baseline (OWASP-aligned) + audit logging
