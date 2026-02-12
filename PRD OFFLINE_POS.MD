# PRD — Offline Super Store POS ( .NET MAUI / C# / XAML )

## 1) Overview

### Product Name
Offline Super Store POS

### One-line Description
An offline-first point-of-sale app for small-to-mid retail stores that supports barcode scanning, fast checkout, inventory tracking, and local reporting—built in .NET MAUI for Android/iOS/Windows.

### Problem Statement
Super stores need a reliable POS that keeps working without internet, supports rapid item entry via barcode, enforces cashier/manager permissions, and produces accurate daily reports and inventory updates.

### Goals (V1)
- Fast, reliable **offline checkout** with barcode scanning.
- Accurate **totals** (tax/discount) with consistent rounding.
- Simple **inventory tracking** per branch.
- Local **reports** (daily sales + low stock) with export.
- Strong **accessibility baseline** (screen reader + keyboard usability).
- Basic **security controls** suitable for offline retail operations.

### Non-Goals (V1)
- Cloud sync / multi-device reconciliation (sync-ready design only).
- Card gateway integration (record payment type only).
- Complex warehouse bin/location inventory.
- Full hardware vendor SDK integrations beyond common HID/ESC-POS.

---

## 2) Target Users & Roles

### Target Users
- Cashiers (frontline sales)
- Managers (approvals, adjustments, reports)

### Roles & Permissions (V1)
- **Cashier**
  - Create sales, add/remove items, apply allowed discounts, take payment, print/view receipt.
- **Manager**
  - All cashier actions plus:
  - Approve refunds/voids (policy below)
  - Inventory adjustments
  - View/export reports
  - Manage catalog pricing (if enabled in V1 settings)

> **Assumption (V1)**: Only **Cashier** and **Manager** roles exist.

---

## 3) Platform & Deployment

### Supported Platforms (V1)
- **Android** (priority)
- **Windows** (priority)
- **iOS** (supported; verification may be “best effort” early, then hardened)

### Offline Requirements
- Must function fully without internet: catalog browse/search, cart, checkout, receipts, inventory adjustments, reports.
- All data stored locally via **SQLite**.
- Data model should be **sync-ready** later (stable IDs, immutable sale records, event-style inventory movements).

---

## 4) Assumptions (V1)

- Initial rollout targets small-to-mid retail operations with limited branches/registers.
- V1 is offline-only; future sync is out of scope but data model should be sync-ready.
- SQLite is mandatory local persistence.
- Roles are cashier and manager only in initial release.
- Card payment is recorded manually (no direct gateway integration in v1).
- Common HID scanners and ESC/POS printers are acceptable for first hardware support set.
- Reports are generated locally with optional CSV/PDF export.
- Accessibility baseline includes TalkBack (Android), VoiceOver (iOS), and Narrator (Windows).

---

## 5) Store Setup & Scale (V1 Defaults)

### Branches & Registers
- Support multiple branches in data model.
- Each device/register is assigned to a branch.
- **Default capacity target**: up to ~3 branches, up to ~10 registers per branch (not a hard DB limit).

### Inventory Scope
- Stock tracked **per branch** only (no bins/sub-location in V1).

---

## 6) Core Screens (V1)

1. **Login / Unlock**
2. **POS / New Sale**
   - Barcode entry + search
   - Cart list + quantities
   - Totals (subtotal, discount, tax, total)
3. **Checkout / Payment**
   - Payment type selection (Cash / Card Manual / Split optional)
   - Confirm sale
4. **Receipt**
   - View receipt (print/export optional)
5. **Products**
   - Browse/search products
   - Basic add/edit (manager only if enabled)
6. **Inventory**
   - Stock on hand (per branch)
   - Adjustments (manager)
   - Low stock view
7. **Reports**
   - Daily sales summary
   - Export CSV/PDF (optional)
8. **Settings**
   - Tax rate(s), currency, receipt header/footer, store info
   - Device/register assignment

---

## 7) Primary User Journeys (Top 5)

1. **Cashier: Scan → Cart → Checkout → Receipt**
2. **Cashier: Search product → Add to cart → Adjust quantity → Checkout**
3. **Manager: Refund a sale (within policy)**
4. **Manager: Inventory adjustment (damage/shrink/recount)**
5. **Manager: End-of-day report → export/share/print**

---

## 8) Functional Requirements (V1)

### 8.1 Product Catalog & Pricing
- Products have:
  - SKU/internal ID
  - Name
  - Price
  - Category (optional)
  - Barcode(s): allow **multiple barcodes per product**
  - Optional variant support: simple 1–2 attribute variants OR treat variants as separate SKUs.
- Search:
  - By barcode
  - By name (partial match)
  - By SKU (optional)

### 8.2 POS Cart
- Add item by:
  - Barcode scan (HID keyboard wedge)
  - Manual barcode entry
  - Search and tap
- Cart supports:
  - Quantity increment/decrement
  - Remove item
  - Per-line discount (optional) or cart-level discount (manager approval optional)
- Totals:
  - Subtotal
  - Discount(s)
  - Tax
  - Grand total
- Rounding:
  - Must be consistent and deterministic; define rounding policy in Settings.

### 8.3 Checkout & Payments
- Payment modes:
  - **Cash**
  - **Card (manual record only)** — store only payment method and optionally last4 (no PAN/CVV)
- On confirm:
  - Persist sale atomically (transaction)
  - Decrement inventory (if enabled)
  - Generate receipt data

### 8.4 Receipts
- Receipt view with:
  - Store header
  - Date/time
  - Sale ID
  - Line items + totals
  - Payment summary
- Printing:
  - V1 supports a **print stub** (render receipt view; ESC/POS integration can be basic/optional).
- Export:
  - Optional PDF/CSV receipt export if included.

### 8.5 Refunds / Voids Policy (V1 Defaults)
- **Void**: same-day only (before day close), manager approval required.
- **Refund**: allowed up to **30 days**, manager approval required, must reference original sale if possible.
- Refund should generate a negative sale record (audit-friendly).

### 8.6 Inventory
- Track stock per branch:
  - StockOnHand per product
- Inventory movements:
  - Sale deduction
  - Manager adjustments (reason required: damage/shrink/recount/other)
- Low stock:
  - Threshold per product (optional) + low stock report.

### 8.7 Reports
- Daily sales summary:
  - Total sales amount
  - Count of transactions
  - Breakdown by payment type
  - Top items (optional)
- Inventory report:
  - Low stock list
  - Adjustment history (manager view)
- Output formats:
  - On-screen viewing required
  - **CSV export required**
  - PDF export optional (offline-generated)

### 8.8 Settings & Configuration
- Tax rate(s) (simple single rate V1 default)
- Currency formatting
- Receipt header/footer text
- Branch/register assignment
- Optional: store branding info

---

## 9) Non-Functional Requirements

### 9.1 Offline Reliability & Data Integrity
- SQLite required.
- Checkout commit must be **atomic** (transaction).
- App must handle:
  - app kill/power loss during sale commit without corrupting DB
  - retry logic or safe failure messaging

### 9.2 Performance
- Target: “scan-to-add” feels instant.
- Large catalog support: indexing + efficient search.
- Cart updates must remain smooth with 50+ items.

### 9.3 Accessibility (WCAG-minded + platform best practices)
Baseline support across:
- **TalkBack (Android)**
- **VoiceOver (iOS)**
- **Narrator (Windows)**

Requirements:
- All interactive controls have accessible names:
  - Use `SemanticProperties.Description` and `SemanticProperties.Hint` (or `AutomationProperties.Name/HelpText` when needed).
- Icon-only actions must be labeled (e.g., “Remove item”, “Search”, “Back”).
- Keyboard navigation:
  - Logical focus order (`TabIndex`, `IsTabStop`)
  - Visible focus indicator (Windows)
  - No keyboard traps in dialogs/popups
- Touch targets:
  - Primary actions meet ~44x44 minimum
- Large text:
  - No clipped/overlapping text with font scaling
  - UI reflows / scrolls appropriately
- Color/contrast:
  - Do not rely on color alone for status
  - Maintain readable contrast in light/dark

### 9.4 Security (offline threat model)
- Protect against:
  - cashier bypassing manager-only actions
  - tampering with totals/sales history
  - unauthorized DB extraction (best effort V1)
- Logging:
  - Do not log sensitive data (PINs, customer PII, secrets)
  - Log privileged actions (refunds/voids/adjustments) for audit

---

## 10) Data & Storage Requirements (SQLite)

### Core Entities (V1)
- Branch
- Register/Device (optional)
- User (Cashier/Manager) + credential representation (no plaintext)
- Product
- ProductBarcode (many-to-one)
- InventoryStock (Product x Branch)
- InventoryMovement (immutable event)
- Sale (header)
- SaleLine (items)
- PaymentRecord (type, amount, optional metadata)
- Settings (tax, currency, receipt text)
- AuditLog (privileged actions)

### Data Retention
- Store all sales locally until manually cleared/exported (policy configurable later).

---

## 11) Hardware Requirements (V1)

### Barcode Scanners
- Support **HID / keyboard wedge** scanners (USB/Bluetooth) by focusing an input and handling “enter” termination.

### Receipt Printers
- Accept **ESC/POS** compatible printers as initial set.
- V1 may provide:
  - Receipt rendering view
  - Optional basic ESC/POS output layer (kept modular for later).

---

## 12) Success Metrics (V1)

- Checkout success rate: **≥ 99%** in normal use (no crashes during checkout).
- Speed:
  - Add item by scan: typically **< 300ms perceived**
  - Checkout commit: **< 5s** for large carts (50 items)
- Accessibility:
  - Core sale flow usable end-to-end with TalkBack/Narrator (and VoiceOver baseline).
- Inventory accuracy:
  - Stock decreases correctly for completed sales; adjustments tracked with reasons.

---

## 13) Open Questions (to finalize before build)

1. Exact supported platforms for launch: Android-only or Android + Windows?
2. Tax model: single rate vs multiple tax categories?
3. Discount policy: cashier allowed discounts without approval or manager-only?
4. Refund requirements: must reference original sale always, or allow “no receipt” refunds?
5. Receipt printing: required in V1 or optional?
6. Customer profiles/loyalty: required now or later?
7. Backup/export: do you need full DB backup export in V1?

---

## 14) Risks & Mitigations

- **Risk:** SQLite corruption or partial writes during checkout  
  - **Mitigation:** strict transactions + error handling + recovery messaging
- **Risk:** Insider misuse of refunds/discounts  
  - **Mitigation:** role checks enforced in services + audit logs
- **Risk:** Accessibility regressions with custom UI templates  
  - **Mitigation:** reusable accessible components + checklist + guardrails
- **Risk:** Printer variability  
  - **Mitigation:** modular printing layer; start with receipt view + optional ESC/POS

---

## 15) Release Scope Summary (V1 MVP)
- Login (cashier/manager)
- Product catalog + barcode support
- Cart + totals + checkout + receipt view
- Inventory per branch + adjustments + low stock
- Reports: daily sales + CSV export
- Accessibility baseline: TalkBack/VoiceOver/Narrator support for core flows
- Security baseline: role enforcement + audit logging + safe local data handling
