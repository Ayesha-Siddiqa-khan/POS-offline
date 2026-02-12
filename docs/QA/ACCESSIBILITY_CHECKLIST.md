# Accessibility Manual Checklist (V1)

Purpose: verify core POS workflows are usable with TalkBack (Android), VoiceOver (iOS), and Narrator (Windows), plus keyboard-only and touch interactions.

## Scope
- Login
- POS cart and scan flow
- Checkout
- Inventory lookup/adjustment
- Reports
- Settings

## Test Setup
- Use a build from current `main` branch.
- Enable screen reader:
  - Android: TalkBack
  - iOS: VoiceOver
  - Windows: Narrator
- For Windows, test with keyboard only (no mouse) for one full pass.
- Ensure text scaling is enabled:
  - Android/iOS large text
  - Windows text scale >= 125%

## Pass/Fail Rules
- Pass: requirement works on all in-scope screens for the platform.
- Fail: any blocker or ambiguous control without clear accessible name.
- Record result per platform with screen name and repro steps.

## Core Checklist
### 1) Accessible naming
- Every button announces a meaningful name.
- Status labels announce understandable context (not generic text only).
- Inputs announce purpose (username, PIN, barcode/SKU, etc.).
- Icon-only controls (if any are introduced) have `SemanticProperties.Description` and hint where needed.

### 2) Focus order and navigation
- Screen reader swipe/next order follows visual flow.
- Keyboard `Tab` order on Windows follows form flow and primary actions.
- No focus traps in dialogs/alerts.
- After action completion/error, focus remains on a logical next control.

### 3) Touch target size
- Primary and high-frequency actions are at least 44x44 logical size.
- Small action controls (e.g., quantity +/-) are still reliably tappable.

### 4) Text scaling and reflow
- Large text does not clip actionable labels.
- Layout remains scrollable and readable in portrait and landscape where applicable.
- Totals and status content stay visible/understandable.

### 5) Contrast and non-color signaling
- Error/success messaging is readable in default theme.
- State is not conveyed by color alone (status text explains meaning).

### 6) Error handling and announcements
- Invalid input messages are specific and actionable.
- Authentication, manager approval, and sale-action failures are understandable.
- Scanner/printing failures surface clear user-facing feedback.

## Workflow Checks
### Login
- Enter invalid credentials and confirm error is announced.
- Sign in with valid credentials and confirm focus lands on initial POS input.

### POS
- Add item via barcode/SKU input and confirm status update is announced.
- Use quantity `+/-` and remove line; confirm change messaging is clear.
- Use camera scan button and confirm “not supported” message is announced when camera scan is unavailable.

### Checkout
- Toggle payment methods and confirm manual card reference requirement is understandable.
- Complete sale and validate success status includes sale reference.

### Inventory
- Lookup product, apply valid/invalid adjustments, and confirm status output clarity.
- Verify manager-only behavior produces clear authorization feedback.

### Reports
- Refresh and export CSV.
- Execute manager sale actions (void/refund) with valid and invalid sale IDs.
- Validate low-stock and summary values are readable with screen reader.

### Settings
- Save currency/tax settings with valid and invalid values.
- Trigger local backup and verify status announcement.

## Defect Logging Template
- Platform:
- Screen:
- Control/Flow:
- Expected:
- Actual:
- Severity:
- Repro steps:
- Screenshot/video:

## Exit Criteria (V1)
- No blocker-level accessibility defects in core sale flow: Login -> POS -> Checkout.
- No blocker-level defects in manager workflows: Inventory adjustment, Reports void/refund/export, Settings save/backup.
- All medium/high defects have fixes or documented release exceptions.
